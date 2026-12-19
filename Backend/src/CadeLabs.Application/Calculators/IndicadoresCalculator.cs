using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Calculators;

/// <summary>
/// Indicadores do painel (funções puras). Regras:
/// - agricultores únicos = pessoas distintas (nunca somar fazendas);
/// - prémios e indemnizações nunca se somam entre si;
/// - "recebidos" e "pagos" são simulados;
/// - sinistralidade = indemnizações calculadas ÷ prémios emitidos;
/// - taxa de indemnização = apólices com indemnização &gt; 0 ÷ apólices avaliadas (encerradas).
/// </summary>
public static class IndicadoresCalculator
{
    public const int DiasJanelaClima = 30;
    public const decimal QualidadeBoa = 0.80m;
    public const decimal QualidadeFraca = 0.50m;

    public static readonly FormulasIndicadoresResponse Formulas = new(
        "Sinistralidade = indemnizações calculadas (AOA, todas as que têm valor > 0) ÷ prémios emitidos (AOA, com imposto).",
        "Taxa de indemnização = apólices com indemnização > 0 ÷ apólices avaliadas (encerradas).",
        "Capital segurado = soma do capital das apólices activas (exposição em vigor).",
        $"Qualidade de dados = dias com leitura nos últimos {DiasJanelaClima} dias ÷ {DiasJanelaClima}: Boa ≥ 80%, Fraca ≥ 50%, Insuficiente < 50%.");

    private static readonly EstadoApolice[] Emitidas = [EstadoApolice.AguardaPagamento, EstadoApolice.Activa, EstadoApolice.Encerrada];

    public static IndicadoresResponse Calcular(DadosIndicadores d, Provincia? provincia, DateOnly hoje)
    {
        var naoRecusadas = d.Apolices.Where(a => a.Estado is not (EstadoApolice.Recusada or EstadoApolice.Arquivada)).ToList();
        var porEstado = Enum.GetValues<EstadoApolice>().ToDictionary(e => e.ToString(), e => d.Apolices.Count(a => a.Estado == e));

        var premiosEmitidos = d.Apolices.Where(a => Emitidas.Contains(a.Estado)).Sum(a => a.PremioTotal);
        var carteira = new CarteiraIndicadoresResponse(
            naoRecusadas.Select(a => a.AgricultorId).Distinct().Count(),
            naoRecusadas.Select(a => a.FazendaId).Distinct().Count(),
            naoRecusadas.Select(a => a.ParcelaId).Distinct().Count(),
            porEstado,
            d.Apolices.Where(a => a.Estado == EstadoApolice.Activa).Sum(a => a.Capital),
            premiosEmitidos,
            d.Apolices.Where(a => a.PremioRecebido && a.Estado != EstadoApolice.Recusada).Sum(a => a.PremioTotal));

        var avaliadas = d.Apolices.Where(a => a.Estado == EstadoApolice.Encerrada).Select(a => a.ApoliceId).ToHashSet();
        var comValor = d.Indemnizacoes.Where(i => i.Valor > 0).ToList();
        var comIndemnizacao = comValor.Where(i => avaliadas.Contains(i.ApoliceId)).Select(i => i.ApoliceId).Distinct().Count();
        var calculadas = comValor.Sum(i => i.Valor);
        decimal Soma(params EstadoIndemnizacao[] estados) => comValor.Where(i => estados.Contains(i.Estado)).Sum(i => i.Valor);

        var sinistros = new SinistrosIndicadoresResponse(
            avaliadas.Count,
            comIndemnizacao,
            avaliadas.Count == 0 ? null : Math.Round((decimal)comIndemnizacao / avaliadas.Count, 4),
            calculadas,
            Soma(EstadoIndemnizacao.Autorizada),
            Soma(EstadoIndemnizacao.PagaSimulada),
            Soma(EstadoIndemnizacao.AguardaAutorizacao, EstadoIndemnizacao.Calculada),
            Soma(EstadoIndemnizacao.Suspensa),
            premiosEmitidos == 0 ? null : Math.Round(calculadas / premiosEmitidos, 4));

        var clima = new ClimaIndicadoresResponse(
            d.Estacoes.Select(e => new EstacaoQualidadeResponse(e.Id, e.Nome, e.Provincia.ToString(), e.UltimaLeitura,
                e.DiasComDadosJanela, DiasJanelaClima, Qualidade(e.DiasComDadosJanela, DiasJanelaClima))).ToList(),
            d.AlertasGgpenActivos);

        var casos = new CasosIndicadoresResponse(d.CasosAbertosPorTipo.Values.Sum(),
            Enum.GetValues<TipoCaso>().ToDictionary(t => t.ToString(), t => d.CasosAbertosPorTipo.GetValueOrDefault(t)));

        var porProvincia = naoRecusadas
            .Where(a => CatalogoProvincias.Suportada(a.Provincia))
            .GroupBy(a => a.Provincia)
            .Select(g => new ProvinciaIndicadoresResponse(g.Key.ToString(), g.Key.GetDescription(),
                g.Select(a => a.AgricultorId).Distinct().Count(),
                g.Count(),
                g.Where(a => a.Estado == EstadoApolice.Activa).Sum(a => a.Capital),
                comValor.Where(i => i.Provincia == g.Key).Sum(i => i.Valor)))
            .OrderByDescending(p => p.Apolices).ThenBy(p => p.ProvinciaNome)
            .ToList();

        var referencia = new ReferenciaIndicadoresResponse(hoje, provincia?.ToString(), provincia?.GetDescription(),
            hoje.AddDays(-DiasJanelaClima), hoje.AddDays(-1),
            "Valores em AOA. Prémios recebidos e indemnizações pagas são simulados. Prémios e indemnizações nunca se somam.");

        return new IndicadoresResponse(referencia, carteira, sinistros, clima, casos, porProvincia, Formulas);
    }

    public static string Qualidade(int diasComDados, int diasJanela)
    {
        if (diasComDados <= 0) return "SemDados";
        var c = (decimal)diasComDados / diasJanela;
        return c >= QualidadeBoa ? "Boa" : c >= QualidadeFraca ? "Fraca" : "Insuficiente";
    }
}
