using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Volume;

/// <summary>Importa o ficheiro em massa e, se gravou alguma coisa, pede o recálculo das pêntadas das fontes afectadas.</summary>
public class ImportarObservacoesExecutor(IImportadorObservacoesMassa importador, ITrabalhoService trabalhos, IAuditoriaService auditoria,
    IUnitOfWork unitOfWork) : IExecutorTrabalho
{
    public TipoTrabalho Tipo => TipoTrabalho.ImportarObservacoes;

    public async Task<object?> ExecutarAsync(TrabalhoSegundoPlano trabalho, IProgressoTrabalho progresso, CancellationToken ct)
    {
        var e = EntradaTrabalho.Ler<EntradaImportacao>(trabalho);
        var r = await importador.ImportarAsync(e.HashFicheiro, e.NomeFicheiro, progresso, ct);
        // Pipeline único (fecho dos dados, D2): importar → qualidade → pêntadas → climatologia (cada passo pede o seguinte).
        foreach (var fonte in r.FontesAfectadas)
            await trabalhos.EnfileirarAsync(TipoTrabalho.AvaliarQualidade, new EntradaRecalculo(fonte, null),
                $"qualidade:{fonte}:{e.HashFicheiro}", ct);
        await auditoria.RegistarSistemaAsync(AccoesAuditoria.ImportarObservacoesMassa, EntidadesAuditoria.FicheiroRecebido, null,
            $"Importação em massa de \"{e.NomeFicheiro}\" (sha256 {e.HashFicheiro}, trabalho {trabalho.Id}): " +
            string.Join("; ", r.Ficheiros.Select(f => $"{f.Ficheiro}: {f.Lidas} lidas, {f.Gravadas} gravadas, {f.JaExistentes} já existiam, " +
                $"{f.EmFalta} em falta, {f.LocaisCriados} locais novos, {f.TotalErros} erros ({f.Milissegundos} ms)")) + ".", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new
        {
            r.HashFicheiro,
            gravadas = r.Gravadas,
            r.Ficheiros,
            erros = r.Ficheiros.SelectMany(f => f.Erros.Select(x => $"{f.Ficheiro}: {x}")).Take(50).ToList(),
            r.Metodo
        };
    }
}

/// <summary>Recalcula AcumuladoPentada por (local, fonte). Idempotente: substitui as linhas do par.</summary>
public class RecalcularPentadasExecutor(IRepositorioVolume volume, ITrabalhoService trabalhos, IClock clock,
    IParametroActuarialRepository? parametros = null) : IExecutorTrabalho
{
    public TipoTrabalho Tipo => TipoTrabalho.RecalcularPentadas;

    public async Task<object?> ExecutarAsync(TrabalhoSegundoPlano trabalho, IProgressoTrabalho progresso, CancellationToken ct)
    {
        var e = EntradaTrabalho.Ler<EntradaRecalculo>(trabalho);
        var pares = await volume.ParesComObservacoesAsync(e.FonteDadosId, e.LocalObservacaoId, ct);
        var linhas = 0;
        // Fecho dos dados (D3): Rejeitadas nunca entram; Suspeitas só com QUALIDADE_PENTADAS_ACEITA_SUSPEITA = 1.
        var aceitaSuspeita = parametros is not null
                             && (await parametros.GetByCodigoAsync(Parametros.CodigosParametros.QualidadePentadasAceitaSuspeita, ct))?.Valor == 1m;
        for (var i = 0; i < pares.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var (local, fonte) = pares[i];
            var obs = EntramNasPentadas(await volume.ObservacoesAsync(local, fonte, ct), aceitaSuspeita);
            var estados = await volume.EstadosVersoesAsync(obs.Select(o => o.VersaoId).Distinct().ToList(), ct);
            var pentadas = AcumuladoPentadaCalculator.Calcular(local, fonte, obs.Select(Entidade), estados, clock.AgoraUtc);
            await volume.SubstituirAcumuladosAsync(local, fonte, pentadas, ct);
            linhas += pentadas.Count;
            await progresso.ReportarAsync((i + 1) * 100 / pares.Count, $"{i + 1} de {pares.Count} pares local × fonte; {linhas} pêntadas.", ct);
        }
        await trabalhos.EnfileirarAsync(TipoTrabalho.RecalcularClimatologia, new EntradaRecalculo(e.FonteDadosId, e.LocalObservacaoId),
            $"climatologia:{trabalho.Id}", ct);
        return new { pares = pares.Count, pentadas = linhas, metodo = AcumuladoPentadaCalculator.Metodo };
    }

    /// <summary>
    /// Observações que entram nas pêntadas (e por isso na normal): as Suspeito ficam de fora — a pêntada fica incompleta, nunca com
    /// zero. TODO(P1f): reintegrá-las só com decisão registada.
    /// </summary>
    public static IReadOnlyList<ObservacaoLeve> EntramNasPentadas(IEnumerable<ObservacaoLeve> obs, bool aceitaSuspeita = false) =>
        obs.Where(o => o.Qualidade != QualidadeObservacao.Suspeito
                       && o.EstadoQualidade != EstadoQualidadeObservacao.Rejeitada
                       && (aceitaSuspeita || o.EstadoQualidade != EstadoQualidadeObservacao.Suspeita)).ToList();

    public static ObservacaoPrecipitacao Entidade(ObservacaoLeve o) => new()
    {
        FonteDadosId = o.FonteDadosId, LocalObservacaoId = o.LocalObservacaoId, VersaoId = o.VersaoId, Inicio = o.Inicio, Fim = o.Fim,
        Granularidade = o.Granularidade, Milimetros = o.Milimetros, IngeridaEm = o.IngeridaEm
    };
}

/// <summary>Recalcula a climatologia por pêntada do ano a partir de AcumuladoPentada. Idempotente.</summary>
public class RecalcularClimatologiaExecutor(IRepositorioVolume volume, OpcoesClimatologia opcoes, IClock clock) : IExecutorTrabalho
{
    public TipoTrabalho Tipo => TipoTrabalho.RecalcularClimatologia;

    public async Task<object?> ExecutarAsync(TrabalhoSegundoPlano trabalho, IProgressoTrabalho progresso, CancellationToken ct)
    {
        if (opcoes.AnoFim < opcoes.AnoInicio || opcoes.Percentis.Any(p => p is < 0 or > 100))
            throw new ValidacaoException("CLIMATOLOGIA_MAL_CONFIGURADA", "Climatologia", "Janela ou percentis inválidos na configuração.");
        var e = EntradaTrabalho.Ler<EntradaRecalculo>(trabalho);
        var pares = await volume.ParesComAcumuladosAsync(e.FonteDadosId, e.LocalObservacaoId, ct);
        var comEstatisticas = 0;
        for (var i = 0; i < pares.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var (local, fonte) = pares[i];
            var pentadas = await volume.AcumuladosAsync(local, fonte, opcoes.AnoInicio, opcoes.AnoFim, ct);
            var clima = ClimatologiaCalculator.Calcular(local, fonte, pentadas, opcoes, clock.AgoraUtc);
            await volume.SubstituirClimatologiaAsync(local, fonte, opcoes.AnoInicio, opcoes.AnoFim, clima, ct);
            comEstatisticas += clima.Count(c => c.MediaMm is not null);
            await progresso.ReportarAsync((i + 1) * 100 / pares.Count, $"{i + 1} de {pares.Count} pares local × fonte.", ct);
        }
        return new { pares = pares.Count, pentadasComEstatisticas = comEstatisticas, metodo = ClimatologiaCalculator.Metodo(opcoes) };
    }
}

/// <summary>
/// Pipeline único (fecho dos dados, D2): depois de uma ingestão, aplica as regras de qualidade à fonte e/ou local e pede o recálculo
/// idempotente das pêntadas (que pede a climatologia). A cobertura é calculada na hora a partir destes derivados.
/// </summary>
public class AvaliarQualidadeExecutor(Services.IQualidadeDadosService qualidade, ITrabalhoService trabalhos) : IExecutorTrabalho
{
    public TipoTrabalho Tipo => TipoTrabalho.AvaliarQualidade;

    public async Task<object?> ExecutarAsync(TrabalhoSegundoPlano trabalho, IProgressoTrabalho progresso, CancellationToken ct)
    {
        var e = EntradaTrabalho.Ler<EntradaRecalculo>(trabalho);
        await progresso.ReportarAsync(10, "A aplicar as regras de qualidade.", ct);
        var r = await qualidade.AvaliarAsync(e.FonteDadosId, e.LocalObservacaoId, ct);
        await trabalhos.EnfileirarAsync(TipoTrabalho.RecalcularPentadas, new EntradaRecalculo(e.FonteDadosId, e.LocalObservacaoId),
            $"pentadas:{trabalho.Id}", ct);
        return r;
    }
}
