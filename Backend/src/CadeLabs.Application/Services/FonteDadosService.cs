using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

public class FonteDadosService(
    IFonteDadosRepository fontes,
    IAtribuicaoFonteRepository atribuicoes,
    ILocalObservacaoRepository locais,
    IObservacaoPrecipitacaoRepository observacoes,
    IVersaoConjuntoDadosRepository versoes,
    IMargemErroFonteRepository margens,
    IParametroActuarialRepository parametros,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    OpcoesObservacoes opcoes,
    IUnitOfWork unitOfWork) : IFonteDadosService
{
    public const int MaxMotivo = 500;

    /// <summary>Papéis que decidem ou confirmam: para lá chegar a partir de sombra (ou desactivada) passa-se pelo gate.</summary>
    private static readonly PapelFonte[] PapeisComGate = [PapelFonte.Principal, PapelFonte.Contingencia, PapelFonte.Confirmacao];
    private static readonly PapelFonte[] PapeisSemDecisao = [PapelFonte.Sombra, PapelFonte.Desactivada];

    public async Task<IReadOnlyList<FonteResponse>> ListAsync(CancellationToken ct) =>
        (await fontes.ListAsync(ct)).Select(ToResponse).ToList();

    public async Task<FonteResponse> AlterarEstadoAsync(Guid id, AlterarEstadoFonteRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "alterar o estado de uma fonte de dados");
        if (request.Activa is null && request.Estado is null && request.Papel is null)
            throw new ValidacaoException("SEM_ALTERACOES", "activa", "Indique pelo menos um de: activa, estado, papel.");
        var motivo = Motivo(request.Motivo);
        if (request.Estado is { } e && !Enum.IsDefined(e))
            throw new ValidacaoException("ESTADO_INVALIDO", "estado", "Estado desconhecido.");
        if (request.Papel is { } p && !Enum.IsDefined(p))
            throw new ValidacaoException("PAPEL_INVALIDO", "papel", "Papel desconhecido.");

        var fonte = await fontes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        var antes = Resumo(fonte);
        fonte.Activa = request.Activa ?? fonte.Activa;
        fonte.Estado = request.Estado ?? fonte.Estado;
        fonte.Papel = request.Papel ?? fonte.Papel;
        var depois = Resumo(fonte);
        if (antes == depois)
            return ToResponse(fonte);

        await auditoria.RegistarAsync(AccoesAuditoria.AlterarEstadoFonte, EntidadesAuditoria.FonteDados, fonte.Id,
            $"Antes: {antes}. Depois: {depois}. Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(fonte);
    }

    public async Task<IReadOnlyList<AtribuicaoFonteResponse>> ListAtribuicoesAsync(RegiaoClimatica? regiao, Provincia? provincia, CancellationToken ct)
    {
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        var todas = await atribuicoes.ListAsync(ct);
        var efectivas = ResolucaoFontes.Efectivas(todas, porFonte);

        return todas
            .Where(a => regiao is null || a.RegiaoClimatica == regiao)
            .Where(a => provincia is null || a.Provincia == provincia)
            .OrderBy(a => a.RegiaoClimatica).ThenBy(a => a.Provincia).ThenBy(a => a.Papel).ThenBy(a => a.Prioridade)
            .Select(a => ToResponse(a, porFonte[a.FonteDadosId], efectivas.Contains(a.Id)))
            .ToList();
    }

    public async Task<AtribuicaoFonteResponse> AlterarPapelAtribuicaoAsync(Guid id, AlterarPapelAtribuicaoRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "mudar o papel de uma fonte");
        if (request.Papel is null)
            throw new ValidacaoException("CAMPO_OBRIGATORIO", "papel", "Indique o novo papel.");
        if (!Enum.IsDefined(request.Papel.Value))
            throw new ValidacaoException("PAPEL_INVALIDO", "papel", "Papel desconhecido.");
        var motivo = Motivo(request.Motivo);

        var atribuicao = await atribuicoes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Atribuição de fonte não encontrada.");
        var novo = request.Papel.Value;
        var fonte = await fontes.GetByIdAsync(atribuicao.FonteDadosId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        if (atribuicao.Papel == novo)
            return await RespostaAsync(atribuicao, fonte, ct);
        if (await atribuicoes.ExistsAsync(atribuicao.Provincia, atribuicao.FonteDadosId, novo, ct))
            throw new ValidacaoException("ATRIBUICAO_DUPLICADA", "papel",
                $"{fonte.Codigo} já tem o papel {novo.GetDescription().ToLowerInvariant()} em {atribuicao.Provincia.GetDescription()}.");

        var antes = $"{fonte.Codigo} em {atribuicao.Provincia.GetDescription()} ({atribuicao.RegiaoClimatica.GetDescription()}): " +
                    $"{atribuicao.Papel.GetDescription()}, prioridade {atribuicao.Prioridade}";

        // Gate de homologação: sair de sombra para decidir ou confirmar exige uma margem gravada que cumpra os parâmetros.
        var gate = "";
        if (PapeisSemDecisao.Contains(atribuicao.Papel) && PapeisComGate.Contains(novo))
        {
            var resultado = await AvaliarGateAsync(fonte, atribuicao, request.MargemErroFonteId, ct);
            atribuicao.MargemErroFonteId = resultado.MargemErroFonteId;
            gate = $" {resultado.Texto}";
            if (fonte.Estado is EstadoFonte.Quarentena or EstadoFonte.Sombra)
            {
                gate += $" Fonte {fonte.Codigo}: {fonte.Estado.GetDescription()} → Provisória (até a NOSSA homologar).";
                fonte.Estado = EstadoFonte.Provisoria;
            }
        }
        atribuicao.Papel = novo;
        await auditoria.RegistarAsync(AccoesAuditoria.AlterarPapelAtribuicao, EntidadesAuditoria.AtribuicaoFonte, atribuicao.Id,
            $"Antes: {antes}. Depois: {novo.GetDescription()}, prioridade {atribuicao.Prioridade}. Motivo: {motivo}{gate}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await RespostaAsync(atribuicao, fonte, ct);
    }

    private async Task<ResultadoGate> AvaliarGateAsync(FonteDados fonte, AtribuicaoFonte atribuicao, Guid? margemId, CancellationToken ct)
    {
        MargemErroFonte? margem;
        if (margemId is { } mid)
        {
            margem = await margens.GetByIdAsync(mid, ct) ?? throw new NotFoundException("Margem de erro não encontrada.");
            if (margem.FonteDadosId != fonte.Id)
                throw new ValidacaoException("MARGEM_DE_OUTRA_FONTE", "margemErroFonteId", "A margem indicada é de outra fonte.");
            if (margem.Regiao != atribuicao.RegiaoClimatica)
                throw new ValidacaoException("MARGEM_DE_OUTRA_REGIAO", "margemErroFonteId",
                    $"A margem é de {margem.Regiao.GetDescription()}; a atribuição é em {atribuicao.RegiaoClimatica.GetDescription()}.");
        }
        else
            margem = await margens.GetUltimaAsync(fonte.Id, atribuicao.RegiaoClimatica, ct)
                     ?? throw new ValidacaoException("MARGEM_EM_FALTA", "margemErroFonteId",
                         $"{fonte.Codigo} não tem margem de erro gravada em {atribuicao.RegiaoClimatica.GetDescription()}. " +
                         "Calcule-a com POST /api/v1/fontes/{id}/margens antes de a tirar de sombra.");

        var criterios = await LeitorParametros.ObterAsync(parametros, CodigosParametros.Gate, clock.Hoje, ct);
        var resultado = GateHomologacaoCalculator.Avaliar(margem, criterios);
        if (!resultado.Aprovado)
            throw new ValidacaoException("GATE_NAO_CUMPRIDO", resultado.Texto,
                resultado.Criterios.Where(c => !c.Cumpre).ToDictionary(c => c.Codigo, c => new[] { $"GATE_NAO_CUMPRIDO: {c.Texto}" }));
        return resultado;
    }

    public async Task<FonteResponse> CriarAsync(CriarFonteRequest r, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "criar uma fonte de dados");
        var codigo = r.Codigo?.Trim().ToUpperInvariant() ?? "";
        var erros = new Dictionary<string, string[]>();
        if (!System.Text.RegularExpressions.Regex.IsMatch(codigo, "^[A-Z0-9][A-Z0-9_-]{1,39}$"))
            erros["codigo"] = ["CODIGO_INVALIDO: 2 a 40 caracteres, letras, números, - e _ (ex.: INAMET-EVENTO)."];
        if (string.IsNullOrWhiteSpace(r.Nome) || r.Nome.Trim().Length > 150)
            erros["nome"] = ["CAMPO_OBRIGATORIO: nome entre 1 e 150 caracteres."];
        if (r.Tipo is null || !Enum.IsDefined(r.Tipo.Value))
            erros["tipo"] = ["CAMPO_OBRIGATORIO: Estacao, Grelha ou Reanalise."];
        if (r.ResolucaoTemporal is { } g && !Enum.IsDefined(g))
            erros["resolucaoTemporal"] = ["GRANULARIDADE_INVALIDA: Diaria, Pentada ou Decada."];
        if (erros.Count > 0) throw new ValidacaoException("FONTE_INVALIDA", "A fonte tem erros.", erros);
        if (await fontes.GetByCodigoAsync(codigo, ct) is not null)
            throw new ValidacaoException("FONTE_DUPLICADA", "codigo", $"Já existe uma fonte com o código {codigo}.");

        var fonte = new FonteDados
        {
            Codigo = codigo,
            Nome = r.Nome!.Trim(),
            Tipo = r.Tipo!.Value,
            Papel = PapelFonte.Sombra,
            Estado = EstadoFonte.Quarentena,
            Activa = true,
            ResolucaoTemporal = r.ResolucaoTemporal ?? Granularidade.Diaria,
            Licenca = r.Licenca?.Trim(),
            Justificacao = r.Justificacao?.Trim() ?? "Fonte nova: em quarentena até o primeiro lote ser validado e aceite (fica em sombra).",
            TipoAdapter = opcoes.AdaptadorImportacao
        };
        await fontes.AddAsync(fonte, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.CriarFonte, EntidadesAuditoria.FonteDados, fonte.Id,
            $"Antes: não existia. Depois: {fonte.Codigo} ({fonte.Nome}), {fonte.Tipo.GetDescription()}, {Resumo(fonte)}, " +
            $"resolução {fonte.ResolucaoTemporal.GetDescription().ToLowerInvariant()}, licença {fonte.Licenca ?? "por indicar"}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(fonte);
    }

    public async Task<MargemErroFonteResponse> CalcularMargemAsync(Guid fonteId, Guid contraFonteId, RegiaoClimatica regiao, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "calcular a margem de erro de uma fonte");
        var (a, b, resumo, locaisRegiao) = await CompararInternoAsync(fonteId, contraFonteId, regiao, inicio, fim, ct);
        var referencia = b.Tipo == TipoFonteDados.Estacao ? ReferenciaMargem.EstacaoINAMET : ReferenciaMargem.EntreFontes;
        var margem = new MargemErroFonte
        {
            FonteDadosId = a.Id,
            ReferenciaFonteDadosId = b.Id,
            Regiao = regiao,
            Granularidade = Granularidade.Pentada,
            ViesMedioMm = resumo.ViesMedio,
            EamMm = resumo.EamMm,
            RmseMm = resumo.RmseMm,
            Correlacao = resumo.Correlacao is { } r ? (decimal)r : null,
            N = resumo.PentadasComparadas,
            Referencia = referencia,
            PeriodoReferenciaInicio = inicio,
            PeriodoReferenciaFim = fim,
            Estado = EstadoMargem.Proposta,
            CompletudePct = resumo.CompletudePct,
            NumeroPentadas = resumo.Pentadas,
            Metodo = $"{a.Codigo} − {b.Codigo} por pêntada em {locaisRegiao} locais de {regiao.GetDescription()}, {inicio:yyyy-MM-dd} a {fim:yyyy-MM-dd}. " +
                     "Viés = média(A−B); EAM = média|A−B|; RMSE = √média(A−B)²; r de Pearson (≥ 3 pares); completude = pares ÷ (locais × pêntadas). " +
                     "Dias somados por pêntada só com todos os dias; versão Final antes da mais recente; mm originais (sem calibração).",
            CalculadoPor = actor.Nome
        };
        await margens.AddAsync(margem, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.CalcularMargemFonte, EntidadesAuditoria.MargemErroFonte, margem.Id,
            $"Margem de {a.Codigo} contra {b.Codigo} ({referencia.GetDescription()}) em {regiao.GetDescription()}: viés {Num(margem.ViesMedioMm)} mm, " +
            $"EAM {Num(margem.EamMm)} mm, RMSE {Num(margem.RmseMm)} mm, r {Num(margem.Correlacao)}, N {margem.N}, completude {Num(margem.CompletudePct)}%. Estado: proposta.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(margem, a, b);
    }

    public async Task<IReadOnlyList<MargemErroFonteResponse>> ListMargensAsync(Guid fonteId, CancellationToken ct)
    {
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        if (!porFonte.TryGetValue(fonteId, out var fonte)) throw new NotFoundException("Fonte de dados não encontrada.");
        return (await margens.ListByFonteAsync(fonteId, ct))
            .Select(m => ToResponse(m, fonte, m.ReferenciaFonteDadosId is { } rid ? porFonte.GetValueOrDefault(rid) : null)).ToList();
    }

    private static string Num(decimal? v) => v is { } x ? x.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) : "sem valor";

    public static MargemErroFonteResponse ToResponse(MargemErroFonte m, FonteDados fonte, FonteDados? referencia) =>
        new(m.Id, m.FonteDadosId, fonte.Codigo, m.ReferenciaFonteDadosId, referencia?.Codigo, m.Regiao, m.Granularidade, m.ViesMedioMm, m.EamMm,
            m.RmseMm, m.Correlacao, m.N, m.Referencia, m.PeriodoReferenciaInicio, m.PeriodoReferenciaFim, m.Estado, m.CompletudePct,
            m.NumeroPentadas, m.Metodo, m.CalculadoPor, m.CreatedAt,
            m.Referencia == ReferenciaMargem.EntreFontes
                ? "Discordância entre fontes estimadas (não é erro face ao solo)."
                : "Erro face às estações (referência medida no solo).");

    private async Task<(FonteDados A, FonteDados B, ResumoComparacao Resumo, int Locais)> CompararInternoAsync(Guid fonteId, Guid contraFonteId,
        RegiaoClimatica regiao, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        var r = await CompararAsync(fonteId, contraFonteId, regiao, inicio, fim, ct);
        var a = (await fontes.GetByIdAsync(fonteId, ct))!;
        var b = (await fontes.GetByIdAsync(contraFonteId, ct))!;
        var s = r.Resumo;
        return (a, b, new ResumoComparacao(s.Pentadas, s.PentadasComparadas, s.PentadasEmFalta, s.ViesMedio, s.Correlacao, s.EamMm, s.RmseMm, s.CompletudePct),
            r.Locais.Count);
    }

    public async Task<ComparacaoFontesResponse> CompararAsync(Guid fonteId, Guid contraFonteId, RegiaoClimatica regiao, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        if (!Enum.IsDefined(regiao))
            throw new ValidacaoException("REGIAO_INVALIDA", "regiao", "Região desconhecida.");
        if (fim < inicio)
            throw new ValidacaoException("PERIODO_INVALIDO", "fim", "O fim tem de ser igual ou posterior ao início.");
        if (PeriodoObservacao.Dias(inicio, fim) > opcoes.MaxDiasComparacao)
            throw new ValidacaoException("PERIODO_LONGO_DEMAIS", "fim", $"No máximo {opcoes.MaxDiasComparacao} dias por comparação.");
        if (fonteId == contraFonteId)
            throw new ValidacaoException("MESMA_FONTE", "contra", "Escolha outra fonte para comparar.");
        var a = await fontes.GetByIdAsync(fonteId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        var b = await fontes.GetByIdAsync(contraFonteId, ct) ?? throw new NotFoundException("Fonte de comparação não encontrada.");

        var locaisRegiao = (await locais.ListByRegiaoAsync(regiao, ct)).OrderBy(l => l.Codigo).ToList();
        var pentadas = AgregacaoPentadas.Pentadas(inicio, fim);
        var lista = locaisRegiao.Count == 0 ? []
            : await observacoes.ListAsync([a.Id, b.Id], locaisRegiao.Select(l => l.Id).ToList(), inicio, fim, ct);
        var estados = (await versoes.ListByIdsAsync(lista.Select(o => o.VersaoId).Distinct().ToList(), ct)).ToDictionary(v => v.Id, v => v.Estado);

        IReadOnlyDictionary<string, IReadOnlyDictionary<DateOnly, ValorPentada>> Valores(Guid fonte) =>
            locaisRegiao.ToDictionary(l => l.Codigo, l => AgregacaoPentadas.Agregar(
                lista.Where(o => o.FonteDadosId == fonte && o.LocalObservacaoId == l.Id), estados, pentadas, usarCalibrados: false));

        var (linhas, resumo) = ComparacaoFontesCalculator.Comparar(locaisRegiao.Select(l => l.Codigo).ToList(), pentadas, Valores(a.Id), Valores(b.Id));
        var explicacao = resumo.PentadasComparadas == 0
            ? $"Sem pêntadas com valores de {a.Codigo} e {b.Codigo} em {regiao.GetDescription()} entre {inicio.ToData()} e {fim.ToData()}."
            : $"{a.Codigo} comparada com {b.Codigo} em {regiao.GetDescription()}: {resumo.PentadasComparadas} pêntadas com as duas fontes, " +
              $"{resumo.PentadasEmFalta} com pelo menos uma em falta. Viés médio ({a.Codigo} − {b.Codigo}): {resumo.ViesMedio!.Value.ToMm()}. " +
              (resumo.Correlacao is { } r ? $"Correlação: {r:0.0000}." : $"Correlação: não calculada (menos de {ComparacaoFontesCalculator.MinimoParesCorrelacao} pares ou valores constantes).");

        return new ComparacaoFontesResponse(a.Codigo, b.Codigo, regiao, inicio, fim, locaisRegiao.Select(l => l.Codigo).ToList(),
            linhas.Select(l => new LinhaComparacaoResponse(l.LocalCodigo, l.Inicio, l.Fim, l.MilimetrosA, l.MilimetrosB, l.Diferenca)).ToList(),
            new ResumoComparacaoResponse(resumo.Pentadas, resumo.PentadasComparadas, resumo.PentadasEmFalta, resumo.ViesMedio, resumo.Correlacao,
                resumo.EamMm, resumo.RmseMm, resumo.CompletudePct),
            ComparacaoFontesCalculator.Metodo, explicacao);
    }

    private async Task<AtribuicaoFonteResponse> RespostaAsync(AtribuicaoFonte atribuicao, FonteDados fonte, CancellationToken ct)
    {
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        var todas = (await atribuicoes.ListAsync(ct)).Select(x => x.Id == atribuicao.Id ? atribuicao : x).ToList();
        return ToResponse(atribuicao, fonte, ResolucaoFontes.Efectivas(todas, porFonte).Contains(atribuicao.Id));
    }

    private static string Motivo(string? texto)
    {
        var motivo = texto?.Trim();
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo da alteração (fica na auditoria).");
        if (motivo.Length > MaxMotivo)
            throw new ValidacaoException("MOTIVO_LONGO_DEMAIS", "motivo", $"O motivo tem no máximo {MaxMotivo} caracteres.");
        return motivo;
    }

    private static AtribuicaoFonteResponse ToResponse(AtribuicaoFonte a, FonteDados f, bool efectiva)
    {
        var papel = a.Papel.GetDescription().ToLowerInvariant();
        var nota = a.Papel switch
        {
            PapelFonte.Sombra => $"{f.Nome} está em sombra: é ingerida e comparada, mas não entra nas decisões.",
            PapelFonte.Desactivada => $"{f.Nome} está desactivada nesta província.",
            _ when efectiva => $"{f.Nome} serve de {papel} nesta província.",
            _ when !f.Activa => $"{f.Nome} está inactiva.",
            _ when !ResolucaoFontes.Elegivel(f, a.Papel) => $"{f.Nome} está em {f.Estado.GetDescription().ToLowerInvariant()}: ainda não pode servir de {papel}.",
            _ => "Em reserva: há outra fonte com prioridade mais alta."
        };
        if (!a.RegiaoValidada) nota += " Região da província a validar com o INAMET.";
        return new AtribuicaoFonteResponse(a.Id, a.RegiaoClimatica, a.RegiaoClimatica.GetDescription(), a.Provincia,
            a.Provincia.GetDescription(), f.Id, f.Codigo, f.Nome, a.Papel, a.Prioridade, efectiva, a.RegiaoValidada, nota);
    }

    private static string Resumo(FonteDados f) =>
        $"{f.Papel.GetDescription()} · {f.Estado.GetDescription()} · {(f.Activa ? "activa" : "inactiva")}";

    private static FonteResponse ToResponse(FonteDados f) =>
        new(f.Id, f.Codigo, f.Nome, f.Tipo, f.Papel, f.Estado, f.Activa, f.ResolucaoTemporal, f.Licenca, f.CustoNota, f.Justificacao,
            f.TipoAdapter, f.ConfigJson, $"{f.Nome} · {Resumo(f)}");
}
