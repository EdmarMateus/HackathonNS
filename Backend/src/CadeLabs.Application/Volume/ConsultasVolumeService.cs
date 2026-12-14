using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Uploads;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Volume;

public interface IConsultasVolumeService
{
    Task<AcumuladoJanelaResponse> AcumuladoAsync(Guid localId, Guid? fonteId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    Task<MapaResponse> MapaAsync(Guid fonteId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    Task<IReadOnlyList<ClimatologiaResponse>> ClimatologiaAsync(Guid localId, Guid? fonteId, CancellationToken ct);
    /// <summary>Linhas CSV (cabeçalho incluído), sem observações de ficheiros Restritos e sem injecção de fórmulas.</summary>
    IAsyncEnumerable<string> ExportarCsvAsync(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    Task<int> AuditarExportacaoAsync(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
}

/// <summary>Soma de uma janela por fonte (função pura), com a melhor versão por período.</summary>
public static class JanelaCalculator
{
    public const string Metodo =
        "Soma dos períodos inteiramente dentro da janela (dias; pêntadas só se couberem inteiras), melhor versão por período " +
        "(Final, depois a mais recente). Completude = dias com valor ÷ dias da janela. Falta nunca vira zero.";

    public static (decimal? Mm, int DiasComDado, int DiasEsperados, decimal CompletudePct) Agregar(IEnumerable<ObservacaoLeve> linhas,
        IReadOnlyDictionary<Guid, EstadoVersao> estados, DateOnly inicio, DateOnly fim)
    {
        var dentro = linhas.Where(o => o.Inicio >= inicio && o.Fim <= fim).Select(RecalcularPentadasExecutor.Entidade);
        var melhores = AgregacaoPentadas.MelhorPorPeriodo(dentro, estados).Where(o => o.Milimetros is not null).ToList();
        var esperados = fim.DayNumber - inicio.DayNumber + 1;
        var dias = melhores.Sum(o => o.Fim.DayNumber - o.Inicio.DayNumber + 1);
        decimal? mm = melhores.Count == 0 ? null : Arredondamento.MmGuardado(melhores.Sum(o => o.Milimetros!.Value));
        return (mm, dias, esperados, Math.Round(100m * dias / esperados, 2, MidpointRounding.AwayFromZero));
    }
}

public class ConsultasVolumeService(IConsultasVolume consultas, IRepositorioVolume volume, IFonteDadosRepository fontes,
    ILocalObservacaoRepository locais, IAuditoriaService auditoria, IActorContext actor, OpcoesConsultas opcoes, IUnitOfWork unitOfWork)
    : IConsultasVolumeService
{
    private void Periodo(DateOnly inicio, DateOnly fim)
    {
        if (fim < inicio) throw new ValidacaoException("PERIODO_INVALIDO", "fim", "O fim tem de ser igual ou posterior ao início.");
        if (fim.DayNumber - inicio.DayNumber + 1 > opcoes.MaxDiasJanela)
            throw new ValidacaoException("PERIODO_LONGO_DEMAIS", "fim", $"No máximo {opcoes.MaxDiasJanela} dias por consulta.");
    }

    public async Task<AcumuladoJanelaResponse> AcumuladoAsync(Guid localId, Guid? fonteId, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        Periodo(inicio, fim);
        var linhas = await consultas.JanelaAsync(localId, fonteId, inicio, fim, ct);
        var fonteEscolhida = fonteId;
        if (fonteEscolhida is null)
        {
            var distintas = linhas.Select(l => l.FonteDadosId).Distinct().ToList();
            if (distintas.Count > 1)
                throw new ValidacaoException("FONTE_AMBIGUA", "fonteId", "Este local tem dados de mais de uma fonte nesta janela: indique fonteId.");
            fonteEscolhida = distintas.SingleOrDefault();
        }
        var codigo = fonteEscolhida is { } f && f != Guid.Empty ? (await fontes.GetByIdAsync(f, ct))?.Codigo ?? "?" : "sem dados";
        var estados = await volume.EstadosVersoesAsync(linhas.Select(l => l.VersaoId).Distinct().ToList(), ct);
        var (mm, dias, esperados, pct) = JanelaCalculator.Agregar(linhas.Where(l => l.FonteDadosId == fonteEscolhida), estados, inicio, fim);
        return new AcumuladoJanelaResponse(localId, codigo, inicio, fim, mm, dias, esperados, pct, dias == esperados, JanelaCalculator.Metodo);
    }

    public async Task<MapaResponse> MapaAsync(Guid fonteId, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        Periodo(inicio, fim);
        var fonte = await fontes.GetByIdAsync(fonteId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        var linhas = await consultas.MapaAsync(fonteId, inicio, fim, ct);
        var estados = await volume.EstadosVersoesAsync(linhas.Select(l => l.VersaoId).Distinct().ToList(), ct);
        var porLocal = linhas.GroupBy(l => l.LocalObservacaoId).ToDictionary(g => g.Key, g => g.ToList());
        var pontos = (await locais.ListAsync(ct)).Where(l => porLocal.ContainsKey(l.Id)).Select(l =>
        {
            var (mm, dias, esperados, pct) = JanelaCalculator.Agregar(porLocal[l.Id], estados, inicio, fim);
            return new PontoMapaResponse(l.Id, l.Codigo, l.Tipo, l.Latitude, l.Longitude, l.Provincia, l.Estado, mm, dias, esperados, pct);
        }).OrderBy(p => p.Codigo).ToList();
        return new MapaResponse(fonte.Codigo, inicio, fim, pontos, JanelaCalculator.Metodo);
    }

    public async Task<IReadOnlyList<ClimatologiaResponse>> ClimatologiaAsync(Guid localId, Guid? fonteId, CancellationToken ct)
    {
        var lista = await volume.ClimatologiaAsync(localId, fonteId, ct);
        var codigos = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id, f => f.Codigo);
        return lista.OrderBy(c => c.FonteDadosId).ThenBy(c => c.PentadaDoAno).Select(c => new ClimatologiaResponse(c.LocalObservacaoId,
            codigos.GetValueOrDefault(c.FonteDadosId, "?"), c.PentadaDoAno, c.AnoInicio, c.AnoFim, c.AnosComDado, c.MediaMm,
            JsonSerializer.Deserialize<Dictionary<string, decimal>>(c.PercentisJson) ?? [], c.Metodo, c.CalculadaEm)).ToList();
    }

    public async IAsyncEnumerable<string> ExportarCsvAsync(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        yield return CsvSeguro.Linha(["fonte", "versao", "localCodigo", "localTipo", "latitude", "longitude", "inicio", "fim",
            "granularidade", "milimetros", "qualidade", "hashOrigem"]);
        await foreach (var l in consultas.ExportarAsync(fonteId, localId, inicio, fim, ct))
            yield return CsvSeguro.Linha([l.FonteCodigo, l.Versao, l.LocalCodigo, l.LocalTipo, CsvSeguro.Numero(l.Latitude), CsvSeguro.Numero(l.Longitude),
                l.Inicio.ToString("yyyy-MM-dd"), l.Fim.ToString("yyyy-MM-dd"), l.Granularidade.ToString(), CsvSeguro.Numero(l.Milimetros),
                l.Qualidade.ToString(), l.HashOrigem]);
    }

    public async Task<int> AuditarExportacaoAsync(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "exportar observações");
        if (fim < inicio) throw new ValidacaoException("PERIODO_INVALIDO", "fim", "O fim tem de ser igual ou posterior ao início.");
        var restritas = await consultas.ContarRestritasAsync(fonteId, localId, inicio, fim, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.ExportarObservacoes, EntidadesAuditoria.Observacao, null,
            $"Exportação CSV de {inicio:yyyy-MM-dd} a {fim:yyyy-MM-dd} (fonte {fonteId?.ToString() ?? "todas"}, local {localId?.ToString() ?? "todos"}); " +
            $"{restritas} observações de ficheiros de uso restrito ficaram de fora.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return restritas;
    }
}
