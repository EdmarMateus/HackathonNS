using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IDadosEstadoService
{
    Task<DadosEstadoResponse> EstadoAsync(CancellationToken ct);
}

/// <summary>
/// Estado dos dados por fonte (fecho dos dados, D2): última ingestão, frescura, saúde (qualidade e completude), cobertura e estado
/// da calibração. Só leitura: junta o que o pipeline único já calculou.
/// </summary>
public class DadosEstadoService(
    IFonteDadosRepository fontes,
    IQualidadeDadosService qualidade,
    IDadosQualidadeRepository repo,
    IParametroActuarialRepository parametros,
    IClock clock,
    IConsultasPaineis? consultas = null,
    Configuracao.OpcoesPaineis? opcoes = null) : IDadosEstadoService
{
    public const int JanelaQualidadeDias = 30;

    public static readonly IReadOnlyList<string> Pipeline =
    [
        "1. receber (séries do INAMET no arranque, adaptadores das fontes externas, leituras do dia)",
        "2. normalizar para observacao_v1 (unidade mm, códigos de falta, valor bruto e linha de origem guardados)",
        "3. validar o contrato e as regras de ingestão (versão, período, duplicados; conflitos entre pacotes em quarentena)",
        "4. aceitar e gravar (imutável; correcções em versão nova)",
        "5. qualidade: Valida, Suspeita ou Rejeitada (trabalho AvaliarQualidade)",
        "6. recalcular pêntadas e climatologia só com Valida (trabalhos RecalcularPentadas e RecalcularClimatologia)",
        "7. cobertura e saúde por estação e fonte (calculadas na consulta)",
        "8. calibração marcada como desactualizada até nova execução (POST /calibracao/executar)"
    ];

    public async Task<DadosEstadoResponse> EstadoAsync(CancellationToken ct)
    {
        var saude = (await qualidade.SaudeFontesAsync(ct)).ToDictionary(s => s.FonteDadosId);
        var ultimaCalibracao = await repo.UltimoTrabalhoConcluidoAsync(TipoTrabalho.Calibracao, ct);
        var frescuraDias = (int)((await parametros.GetByCodigoAsync(CodigosParametros.FrescuraDegradadaDias, ct))?.Valor ?? 5m);
        var totais = await repo.TotaisPorEstadoAsync(ct);
        var lista = (await fontes.ListAsync(ct)).OrderBy(f => f.Papel).ThenBy(f => f.Codigo).Select(f =>
        {
            var s = saude.GetValueOrDefault(f.Id);
            var frescura = s?.DiasSemDados is null ? "SemDados" : s.DiasSemDados > frescuraDias ? "Atrasada" : "Fresca";
            var calibracao = ultimaCalibracao is null ? "NuncaCalibrada"
                : s?.UltimaIngestao is { } u && u > ultimaCalibracao ? "Desactualizada" : "Actualizada";
            var estadoSaude = s?.Estado ?? SaudeDados.SemDados;
            return new EstadoFonteDadosResponse(f.Id, f.Codigo, f.Nome, f.Papel, f.Papel.GetDescription(), f.Estado, f.Activa, s?.UltimaIngestao,
                s?.DiasSemDados, frescura, estadoSaude, estadoSaude.GetDescription(), s?.CompletudePct ?? 0m, s?.Locais ?? 0, calibracao, s?.Motivos ?? []);
        }).ToList();
        var resposta = new DadosEstadoResponse(clock.AgoraUtc, Pipeline, totais.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value),
            await repo.ContarConflitosAsync(EstadoConflitoObservacao.Pendente, ct), ultimaCalibracao, lista);
        var agora = clock.AgoraUtc;
        var atrasadas = lista.Where(f => f.Activa && f.Frescura is "Atrasada" or "SemDados")
            .Select(f => new FonteAtrasadaResponse(f.Codigo, f.Nome, f.UltimaIngestao is { } u
                ? Math.Round((agora - u).TotalHours, 1) : (f.DiasSemDados ?? JanelaQualidadeDias) * 24d)).ToList();
        resposta = resposta with { FontesActivas = new FontesActivasResponse(lista.Count(f => f.Activa), lista.Count, atrasadas) };
        if (consultas is null) return resposta;
        var limiar = opcoes?.LimiarQualidadeProvinciaPct ?? 80m;
        var locais = await consultas.QualidadeLocaisAsync(clock.Hoje.AddDays(-JanelaQualidadeDias), clock.Hoje.AddDays(-1), ct);
        decimal? Pct(IEnumerable<QualidadeLocal> ls)
        {
            var l = ls.ToList();
            return l.Count == 0 ? null : Math.Round(l.Sum(x => x.DiasValidos) * 100m / (l.Count * JanelaQualidadeDias), 1, MidpointRounding.AwayFromZero);
        }
        var porProvincia = CatalogoProvincias.Suportadas.Select(p =>
        {
            var pct = Pct(locais.Where(l => l.Provincia == p));
            return new QualidadeProvinciaResponse(p.ToString(), p.GetDescription(), pct, limiar, pct is { } v && v < limiar);
        }).ToList();
        return resposta with
        {
            PeriodosEmFalta = locais.Sum(l => l.EmFalta), QualidadeMediaPct = Pct(locais), QualidadePorProvincia = porProvincia,
            LimiarQualidadeMinimoPct = limiar, JanelaQualidadeDias = JanelaQualidadeDias
        };
    }
}
