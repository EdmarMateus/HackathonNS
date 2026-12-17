using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IQualidadeDadosService
{
    /// <summary>Aplica as regras QUALIDADE_* (só muda o estado, nunca o valor) e devolve as contagens.</summary>
    Task<AvaliacaoQualidadeResponse> AvaliarAsync(Guid? fonteId, Guid? localId, CancellationToken ct);
    Task<QualidadeResumoResponse> ResumoAsync(CancellationToken ct);
    Task<IReadOnlyList<SaudeFonteResponse>> SaudeFontesAsync(CancellationToken ct);
    /// <summary>Saúde de uma fonte num local (nulo sem dados desse par).</summary>
    Task<SaudeLocalResponse?> SaudeLocalAsync(Guid fonteId, Guid localId, CancellationToken ct);
    Task<IReadOnlyList<ConflitoObservacaoResponse>> ConflitosAsync(EstadoConflitoObservacao? estado, CancellationToken ct);
    Task<ConflitoObservacaoResponse> ResolverConflitoAsync(Guid id, ResolverConflitoRequest request, CancellationToken ct);
    Task<LacunasEstacaoResponse> LacunasAsync(Guid localId, DateOnly? inicio, DateOnly? fim, CancellationToken ct);
}

/// <summary>
/// Qualidade dos dados (fecho dos dados, D3 e D6). As regras estão no <see cref="QualidadeDadosCalculator"/> (puro). Os valores
/// originais nunca mudam: só o estado. Uma decisão do Gestor (motivo começado por "GESTOR") nunca é desfeita pela avaliação automática.
/// </summary>
public class QualidadeDadosService(
    IDadosQualidadeRepository repo,
    IFonteDadosRepository fontes,
    ILocalObservacaoRepository locais,
    IObservacaoPrecipitacaoRepository observacoes,
    IVersaoConjuntoDadosRepository versoes,
    IParametroActuarialRepository parametros,
    ITrabalhoService trabalhos,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    OpcoesQualidade opcoes,
    IUnitOfWork unitOfWork) : IQualidadeDadosService
{
    public const string PrefixoGestor = "GESTOR";
    public const string ConflitoInvalido = "CONFLITO_INVALIDO";
    public const string ConflitoJaResolvido = "CONFLITO_JA_RESOLVIDO";
    public const int MaxDiasLacunas = 3660;

    public async Task<AvaliacaoQualidadeResponse> AvaliarAsync(Guid? fonteId, Guid? localId, CancellationToken ct)
    {
        var hoje = clock.Hoje;
        var p = await LeitorParametros.ObterAsync(parametros,
            [CodigosParametros.QualidadeMaxDiarioMm, CodigosParametros.QualidadeZerosSeguidosMax, CodigosParametros.QualidadeRepetidosMax], hoje, ct);
        var lista = await repo.ObservacoesParaQualidadeLeituraAsync(fonteId, localId, null, ct);
        var porLocal = (await locais.ListAsync(ct)).ToDictionary(l => l.Id);
        int validas = 0, suspeitas = 0, rejeitadas = 0, alteradas = 0;
        var mudadas = new List<ObservacaoPrecipitacao>();
        foreach (var par in lista.GroupBy(o => (o.FonteDadosId, o.LocalObservacaoId)))
        {
            var regiao = porLocal.GetValueOrDefault(par.Key.LocalObservacaoId)?.Regiao?.ToString();
            var regras = new RegrasQualidade(p[CodigosParametros.QualidadeMaxDiarioMm].Valor, (int)p[CodigosParametros.QualidadeZerosSeguidosMax].Valor,
                (int)p[CodigosParametros.QualidadeRepetidosMax].Valor, opcoes.MesesChuvosos(regiao), hoje);
            var porId = par.ToDictionary(o => o.Id);
            foreach (var a in QualidadeDadosCalculator.Avaliar(par.Select(o => new ObservacaoQualidade(o.Id, o.Inicio, o.Milimetros)), regras))
            {
                var o = porId[a.Id];
                if (o.MotivoQualidade?.StartsWith(PrefixoGestor, StringComparison.Ordinal) == true) { Contar(o.EstadoQualidade); continue; }
                if (o.EstadoQualidade != a.Estado || o.MotivoQualidade != a.Motivo)
                {
                    o.EstadoQualidade = a.Estado;
                    o.MotivoQualidade = a.Motivo;
                    mudadas.Add(o);
                    alteradas++;
                }
                Contar(a.Estado);
            }
        }
        void Contar(EstadoQualidadeObservacao e)
        {
            if (e == EstadoQualidadeObservacao.Valida) validas++;
            else if (e == EstadoQualidadeObservacao.Suspeita) suspeitas++;
            else rejeitadas++;
        }

        await repo.GravarQualidadeAsync(mudadas, ct);
        var alertas = await AlertasFontesCriticasAsync(ct);
        if (alteradas > 0 || alertas.Count > 0)
            await auditoria.RegistarAsync(AccoesAuditoria.AvaliarQualidade, EntidadesAuditoria.Observacao, null,
                $"Regras de qualidade ({(fonteId is null ? "todas as fontes" : $"fonte {fonteId}")}{(localId is null ? "" : $", local {localId}")}). " +
                $"Antes: estados anteriores. Depois: {validas} válidas, {suspeitas} suspeitas, {rejeitadas} rejeitadas ({alteradas} mudaram). " +
                "Valores originais não alterados." + (alertas.Count > 0 ? $" Alertas: {string.Join(" ", alertas)}" : ""), ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new AvaliacaoQualidadeResponse(lista.Count, validas, suspeitas, rejeitadas, alteradas, alertas);
    }

    /// <summary>Fontes que decidem (Principal ou Contingência, activas) e estão Críticas: alerta ao Gestor (auditado, uma vez por dia).</summary>
    private async Task<IReadOnlyList<string>> AlertasFontesCriticasAsync(CancellationToken ct)
    {
        var alertas = new List<string>();
        foreach (var f in (await SaudeFontesAsync(ct)).Where(f => f.Activa && f.Papel is PapelFonte.Principal or PapelFonte.Contingencia
                                                                   && f.Estado == SaudeDados.Critica))
        {
            var texto = $"FONTE_CRITICA: {f.Codigo} ({string.Join(" ", f.Motivos)}) Eventos que dependam só dela ficam Suspensos.";
            alertas.Add(texto);
        }
        if (alertas.Count > 0)
            await auditoria.RegistarAsync(AccoesAuditoria.AlertaDadosGestor, EntidadesAuditoria.Observacao, null,
                $"Alerta ao Gestor ({clock.Hoje:yyyy-MM-dd}): {string.Join(" ", alertas)}", ct);
        return alertas;
    }

    private async Task<(LimiaresSaude L, int Janela)> LimiaresAsync(CancellationToken ct)
    {
        var p = await LeitorParametros.ObterAsync(parametros,
            [CodigosParametros.QualidadeCompletudeDegradadaPct, CodigosParametros.DadosCompletudeMinPct, CodigosParametros.FrescuraDegradadaDias,
             CodigosParametros.DadosAtrasoMaxDias, CodigosParametros.FrescuraJanelaDias], clock.Hoje, ct);
        return (new LimiaresSaude(p[CodigosParametros.QualidadeCompletudeDegradadaPct].Valor, p[CodigosParametros.DadosCompletudeMinPct].Valor,
            (int)p[CodigosParametros.FrescuraDegradadaDias].Valor, (int)p[CodigosParametros.DadosAtrasoMaxDias].Valor),
            (int)p[CodigosParametros.FrescuraJanelaDias].Valor);
    }

    public async Task<IReadOnlyList<SaudeFonteResponse>> SaudeFontesAsync(CancellationToken ct)
    {
        var (l, janela) = await LimiaresAsync(ct);
        var hoje = clock.Hoje;
        var series = await repo.ResumoSeriesAsync(hoje.AddDays(-(janela - 1)), ct);
        var r = new List<SaudeFonteResponse>();
        foreach (var f in await fontes.ListAsync(ct))
        {
            var s = series.Where(x => x.FonteDadosId == f.Id).ToList();
            var ultima = s.Max(x => x.UltimaData);
            // Completude da fonte: todos os seus locais juntos (uma estação parada não torna a fonte toda crítica).
            var calc = s.Count == 0
                ? QualidadeDadosCalculator.Saude(0, janela, null, hoje, l)
                : QualidadeDadosCalculator.Saude(s.Sum(x => x.ComValor), janela * s.Count, ultima, hoje, l);
            r.Add(new SaudeFonteResponse(f.Id, f.Codigo, f.Nome, f.Papel, f.Activa, calc.Estado, calc.Estado.GetDescription(), calc.CompletudePct,
                calc.DiasSemDados, s.Max(x => x.UltimaIngestao), s.Count, calc.Motivos));
        }
        return r;
    }

    public async Task<SaudeLocalResponse?> SaudeLocalAsync(Guid fonteId, Guid localId, CancellationToken ct)
    {
        var codigo = (await fontes.GetByIdAsync(fonteId, ct))?.Codigo;
        return (await SaudeLocaisAsync(ct)).FirstOrDefault(s => s.LocalObservacaoId == localId && s.FonteCodigo == codigo);
    }

    private async Task<IReadOnlyList<SaudeLocalResponse>> SaudeLocaisAsync(CancellationToken ct)
    {
        var (l, janela) = await LimiaresAsync(ct);
        var hoje = clock.Hoje;
        var series = await repo.ResumoSeriesAsync(hoje.AddDays(-(janela - 1)), ct);
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        var porLocal = (await locais.ListAsync(ct)).ToDictionary(x => x.Id);
        return series.Select(s =>
        {
            var c = QualidadeDadosCalculator.Saude(s.ComValor, janela, s.UltimaData, hoje, l);
            var local = porLocal.GetValueOrDefault(s.LocalObservacaoId);
            return new SaudeLocalResponse(s.LocalObservacaoId, local?.Codigo ?? s.LocalObservacaoId.ToString(),
                porFonte.GetValueOrDefault(s.FonteDadosId)?.Codigo ?? "?", local?.Virtual ?? false, c.Estado, c.Estado.GetDescription(),
                c.CompletudePct, c.DiasSemDados, s.Suspeitas, s.Rejeitadas, c.Motivos);
        }).ToList();
    }

    public async Task<QualidadeResumoResponse> ResumoAsync(CancellationToken ct)
    {
        var (_, janela) = await LimiaresAsync(ct);
        var fontesSaude = await SaudeFontesAsync(ct);
        var locaisSaude = await SaudeLocaisAsync(ct);
        var totais = await repo.TotaisPorEstadoAsync(ct);
        var pendentes = await repo.ContarConflitosAsync(EstadoConflitoObservacao.Pendente, ct);
        var alertas = fontesSaude.Where(f => f.Activa && f.Papel is PapelFonte.Principal or PapelFonte.Contingencia && f.Estado == SaudeDados.Critica)
            .Select(f => $"FONTE_CRITICA: {f.Codigo} — {string.Join(" ", f.Motivos)}").ToList();
        if (pendentes > 0) alertas.Add($"CONFLITOS_PENDENTES: {pendentes} conflitos entre pacotes à espera do Gestor (GET /qualidade/conflitos).");
        return new QualidadeResumoResponse(totais.ToDictionary(t => t.Key.ToString(), t => t.Value), pendentes, fontesSaude,
            locaisSaude.Count(s => s.Estado == SaudeDados.Critica), locaisSaude.Count(s => s.Estado == SaudeDados.Degradada),
            locaisSaude.Where(s => s.Estado is SaudeDados.Critica or SaudeDados.Degradada || s.Rejeitadas > 0 || s.Suspeitas > 0)
                .OrderByDescending(s => s.Estado).ThenBy(s => s.Codigo).Take(50).ToList(),
            alertas, janela, clock.AgoraUtc);
    }

    public async Task<IReadOnlyList<ConflitoObservacaoResponse>> ConflitosAsync(EstadoConflitoObservacao? estado, CancellationToken ct)
    {
        var lista = await repo.ListConflitosAsync(estado, opcoes.LimiteConflitos, ct);
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        var porLocal = (await locais.ListAsync(ct)).ToDictionary(x => x.Id);
        return lista.Select(c => ToResponse(c, porFonte.GetValueOrDefault(c.FonteDadosId)?.Codigo, porLocal.GetValueOrDefault(c.LocalObservacaoId)?.Codigo)).ToList();
    }

    private static ConflitoObservacaoResponse ToResponse(ConflitoObservacao c, string? fonte, string? local) =>
        new(c.Id, fonte ?? "?", local ?? "?", c.Inicio, c.Fim, c.MilimetrosGravado, c.MilimetrosNovo, c.VersaoNova, c.HashOrigemNovo, c.LinhaOrigemNovo,
            c.Estado, c.Estado.GetDescription(), c.MotivoResolucao, c.ResolvidoPor, c.ResolvidoEm, c.CreatedAt);

    public async Task<ConflitoObservacaoResponse> ResolverConflitoAsync(Guid id, ResolverConflitoRequest request, CancellationToken ct)
    {
        var c = await repo.GetConflitoAsync(id, ct) ?? throw new NotFoundException("Conflito não encontrado.");
        var escolha = request.Escolha?.Trim().ToLowerInvariant();
        var motivo = request.Motivo?.Trim() ?? "";
        if (escolha is not ("gravado" or "novo" or "rejeitar"))
            throw new ValidacaoException(ConflitoInvalido, "escolha", "Indique \"gravado\", \"novo\" ou \"rejeitar\".");
        if (motivo.Length is < 3 or > 500)
            throw new ValidacaoException(ConflitoInvalido, "motivo", "Indique o motivo (3 a 500 caracteres).");
        if (c.Estado != EstadoConflitoObservacao.Pendente)
            throw new ConflitoException(ConflitoJaResolvido, $"Este conflito já foi resolvido ({c.Estado.GetDescription()}).");
        var gravada = await repo.GetObservacaoAsync(c.ObservacaoId, ct) ?? throw new NotFoundException("Observação do conflito não encontrada.");

        var antes = $"gravado {Mm(c.MilimetrosGravado)}, novo {Mm(c.MilimetrosNovo)}";
        switch (escolha)
        {
            case "gravado":
                c.Estado = EstadoConflitoObservacao.FicouGravado;
                break;
            case "novo":
                // O valor gravado nunca muda: passa a Rejeitado e o novo entra numa versão própria da resolução (rastreável).
                gravada.EstadoQualidade = EstadoQualidadeObservacao.Rejeitada;
                gravada.MotivoQualidade = $"{PrefixoGestor}: substituído pelo valor do conflito {c.Id} ({motivo}).";
                var nomeVersao = $"{c.VersaoNova}-resolucao-{c.Id.ToString("N")[..8]}";
                var versao = await versoes.GetAsync(c.FonteDadosId, nomeVersao, ct);
                if (versao is null)
                {
                    versao = new VersaoConjuntoDados { FonteDadosId = c.FonteDadosId, Versao = nomeVersao, Estado = EstadoVersao.Preliminar };
                    await versoes.AddAsync(versao, ct);
                }
                await observacoes.AddAsync(new ObservacaoPrecipitacao
                {
                    FonteDadosId = c.FonteDadosId, VersaoId = versao.Id, LocalObservacaoId = c.LocalObservacaoId, Inicio = c.Inicio, Fim = c.Fim,
                    Granularidade = gravada.Granularidade, Milimetros = c.MilimetrosNovo,
                    Qualidade = c.MilimetrosNovo is null ? QualidadeObservacao.EmFalta : gravada.Qualidade,
                    IngeridaEm = clock.AgoraUtc, HashOrigem = c.HashOrigemNovo, HashBruto = gravada.HashBruto, LinhaOrigem = c.LinhaOrigemNovo,
                    LoteImportacaoId = c.LoteImportacaoId, MotivoQualidade = $"{PrefixoGestor}: valor escolhido no conflito {c.Id}.",
                    OrigemDados = gravada.OrigemDados
                }, ct);
                c.Estado = EstadoConflitoObservacao.FicouNovo;
                break;
            default:
                gravada.EstadoQualidade = EstadoQualidadeObservacao.Rejeitada;
                gravada.MotivoQualidade = $"{PrefixoGestor}: rejeitado no conflito {c.Id} ({motivo}).";
                c.Estado = EstadoConflitoObservacao.Rejeitado;
                break;
        }
        c.MotivoResolucao = motivo;
        c.ResolvidoPor = actor.Nome;
        c.ResolvidoEm = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.ResolverConflitoObservacao, EntidadesAuditoria.Observacao, c.ObservacaoId,
            $"Conflito {c.Id} ({c.Inicio:yyyy-MM-dd}). Antes: pendente, {antes}. Depois: {c.Estado.GetDescription()}. Motivo: {motivo}. " +
            "Valores originais guardados.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        if (c.Estado != EstadoConflitoObservacao.FicouGravado)
            await trabalhos.EnfileirarAsync(TipoTrabalho.RecalcularPentadas, new EntradaRecalculo(c.FonteDadosId, c.LocalObservacaoId),
                $"conflito:{c.Id:N}", ct);
        var f = await fontes.GetByIdAsync(c.FonteDadosId, ct);
        var l = await locais.GetByIdAsync(c.LocalObservacaoId, ct);
        return ToResponse(c, f?.Codigo, l?.Codigo);
    }

    public async Task<LacunasEstacaoResponse> LacunasAsync(Guid localId, DateOnly? inicio, DateOnly? fim, CancellationToken ct)
    {
        var local = await locais.GetByIdAsync(localId, ct) ?? throw new NotFoundException("Estação não encontrada.");
        var todas = await repo.ObservacoesParaQualidadeAsync(null, localId, null, ct);
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        // A fonte da estação: a de tipo Estacao com mais observações neste local (grelhas e reanálises só comparam).
        var fonteId = todas.Where(o => porFonte.GetValueOrDefault(o.FonteDadosId)?.Tipo == TipoFonteDados.Estacao)
            .GroupBy(o => o.FonteDadosId).OrderByDescending(g => g.Count()).Select(g => (Guid?)g.Key).FirstOrDefault();
        var serie = todas.Where(o => o.FonteDadosId == fonteId).ToList();
        var fimR = fim ?? (serie.Count > 0 ? serie.Max(o => o.Inicio) : clock.Hoje);
        var iniR = inicio ?? (serie.Count > 0 ? serie.Min(o => o.Inicio) : fimR.AddDays(-364));
        if (fimR < iniR) throw new ValidacaoException("PERIODO_INVALIDO", "fim", "O fim tem de ser igual ou posterior ao início.");
        if (fimR.DayNumber - iniR.DayNumber + 1 > MaxDiasLacunas)
            throw new ValidacaoException("PERIODO_LONGO_DEMAIS", "fim", $"No máximo {MaxDiasLacunas} dias por consulta.");

        var validos = serie.Where(o => o.Milimetros is not null && o.EstadoQualidade == EstadoQualidadeObservacao.Valida)
            .Select(o => o.Inicio).ToHashSet();
        var lacunas = new List<(DateOnly I, DateOnly F)>();
        DateOnly? aberta = null;
        for (var d = iniR; d <= fimR; d = d.AddDays(1))
        {
            if (!validos.Contains(d)) aberta ??= d;
            else if (aberta is { } a) { lacunas.Add((a, d.AddDays(-1))); aberta = null; }
        }
        if (aberta is { } ab) lacunas.Add((ab, fimR));

        // CHIRPS na célula mais próxima: só informação (nunca preenche a série usada nos cálculos).
        var chirps = await fontes.GetByCodigoAsync(opcoes.FonteReferenciaLacunas, ct);
        LocalObservacao? celula = null;
        IReadOnlyList<ObservacaoPrecipitacao> chirpsObs = [];
        if (chirps is not null && lacunas.Count > 0)
        {
            celula = (await locais.ListAsync(ct)).Where(x => x.Tipo == TipoLocalObservacao.Celula)
                .OrderBy(x => Math.Pow(x.Latitude - local.Latitude, 2) + Math.Pow(x.Longitude - local.Longitude, 2)).FirstOrDefault();
            if (celula is not null)
                chirpsObs = (await repo.ObservacoesParaQualidadeAsync(chirps.Id, celula.Id, iniR, ct)).Where(o => o.Inicio <= fimR).ToList();
        }
        var r = lacunas.Select(x =>
        {
            var noPeriodo = chirpsObs.Where(o => o.Inicio >= x.I && o.Inicio <= x.F && o.Milimetros is not null).ToList();
            return new LacunaResponse(x.I, x.F, x.F.DayNumber - x.I.DayNumber + 1, noPeriodo.Count == 0 ? null : noPeriodo.Sum(o => o.Milimetros!.Value), noPeriodo.Count);
        }).ToList();
        return new LacunasEstacaoResponse(local.Id, local.Codigo, fonteId is { } fid ? porFonte[fid].Codigo : null, iniR, fimR, r.Sum(x => x.Dias), r,
            celula?.Codigo,
            "O valor CHIRPS é só informação: a lacuna continua em falta na série usada nos cálculos (o preenchimento está desligado).");
    }

    private static string Mm(decimal? v) => v is { } x ? x.ToMm() : "em falta";
}
