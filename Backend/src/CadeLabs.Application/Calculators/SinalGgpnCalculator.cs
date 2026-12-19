using System.ComponentModel;
using System.Globalization;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

public enum EstadoSinalGgpn
{
    [Description("Concorda")] Concorda = 1,
    [Description("Não concorda")] NaoConcorda = 2,
    [Description("Sem dados")] SemDados = 3
}

/// <summary>Limites do Sinal GGPN, lidos dos parâmetros.</summary>
public record LimiaresSinalGgpn(decimal SpiSeca, decimal SpiExcesso, decimal PctSeca, decimal PctExcesso, decimal NdviBaixo);

/// <summary>
/// O que o GGPN diz do evento medido pelo INAMET (A.5). Confirma ou contradiz; nunca muda o índice nem o valor.
/// </summary>
/// <param name="Mes">Mês das leituras usadas ("2026-10"); nulo sem dados.</param>
public record SinalGgpn(EstadoSinalGgpn Estado, string Texto, decimal? Spi3 = null, decimal? PctNormal = null, decimal? Ndvi = null, string? Mes = null)
{
    public string EstadoNome => Estado.GetDescription();
}

/// <summary>Compara o nível do INAMET com o SPI-3, a % da chuva normal e o NDVI do GGPN. Funções puras.</summary>
public static class SinalGgpnCalculator
{
    private static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-PT");

    /// <summary>
    /// Só contam leituras do período da apólice: o SPI-3 e a % do normal quando os 3 meses cabem no período, o NDVI do próprio mês.
    /// Usa-se a mais recente de cada indicador até <paramref name="ate"/>.
    /// </summary>
    public static IReadOnlyList<LeituraGgpn> DoPeriodo(IEnumerable<LeituraGgpn> leituras, DateOnly inicio, DateOnly ate) =>
        leituras.Where(l =>
            {
                var mes = new DateOnly(l.Ano, l.Mes, 1);
                var primeiro = l.Indicador == IndicadorGgpn.Ndvi ? mes : mes.AddMonths(-2);
                return primeiro >= inicio && mes.AddMonths(1).AddDays(-1) <= ate;
            })
            .GroupBy(l => l.Indicador).Select(g => g.MaxBy(l => l.Ano * 12 + l.Mes)!).ToList();

    /// <param name="evento">Seca, excesso ou nulo (sem evento) segundo o INAMET.</param>
    public static SinalGgpn Avaliar(TipoEventoIndice? evento, IReadOnlyList<LeituraGgpn> leituras, LimiaresSinalGgpn l)
    {
        LeituraGgpn? De(IndicadorGgpn i) => leituras.FirstOrDefault(x => x.Indicador == i);
        LeituraGgpn? spi = De(IndicadorGgpn.Spi3), pct = De(IndicadorGgpn.PctNormal), ndvi = De(IndicadorGgpn.Ndvi);
        var chuva = spi is not null || pct is not null;
        if (leituras.Count == 0 || evento == TipoEventoIndice.Excesso && !chuva)
            return new(EstadoSinalGgpn.SemDados, "O GGPN não tem leituras para este período.", null, null, ndvi?.Valor, ndvi is null ? null : Mes(ndvi));

        bool seca = spi?.Valor < l.SpiSeca || pct?.Valor < l.PctSeca, excesso = spi?.Valor > l.SpiExcesso || pct?.Valor > l.PctExcesso, fraca = ndvi?.Valor < l.NdviBaixo;
        var concorda = evento switch
        {
            TipoEventoIndice.Seca => seca || fraca,
            TipoEventoIndice.Excesso => excesso,
            _ => !seca && !excesso && !fraca
        };
        var partes = new List<string>();
        if (spi is not null) partes.Add(T($"SPI-3 {spi.Valor:0.00}"));
        if (pct is not null) partes.Add(T($"chuva {pct.Valor:0} % do normal"));
        if (ndvi is not null) partes.Add(T($"NDVI {ndvi.Valor:0.00}"));
        var medido = evento switch { TipoEventoIndice.Seca => "seca", TipoEventoIndice.Excesso => "excesso de chuva", _ => "sem evento" };
        return new(concorda ? EstadoSinalGgpn.Concorda : EstadoSinalGgpn.NaoConcorda,
            $"{string.Join(", ", partes)}: {(concorda ? "concorda" : "não concorda")} com o INAMET ({medido}).", spi?.Valor, pct?.Valor, ndvi?.Valor,
            Mes(leituras.MaxBy(x => x.Ano * 12 + x.Mes)!));
    }

    /// <summary>Sem evento determinado não há o que confirmar: mostra-se o que o GGPN tem de mais recente, sem o comparar.</summary>
    public static SinalGgpn PorDeterminar(IReadOnlyList<LeituraGgpn> leituras, string motivo)
    {
        if (leituras.Count == 0) return new(EstadoSinalGgpn.SemDados, "O GGPN ainda não entregou SPI-3 nem chuva do normal para esta zona.");
        LeituraGgpn? De(IndicadorGgpn i) => leituras.Where(x => x.Indicador == i).MaxBy(x => x.Ano * 12 + x.Mes);
        LeituraGgpn? spi = De(IndicadorGgpn.Spi3), pct = De(IndicadorGgpn.PctNormal), ndvi = De(IndicadorGgpn.Ndvi);
        var m = leituras.MaxBy(x => x.Ano * 12 + x.Mes)!;
        return new(EstadoSinalGgpn.SemDados, $"{motivo} Última leitura do GGPN: {m.Mes:00}/{m.Ano}.",
            spi?.Valor, pct?.Valor, ndvi?.Valor, Mes(m));
    }

    private static string Mes(LeituraGgpn l) => $"{l.Ano:0000}-{l.Mes:00}";
    private static string T(FormattableString s) => s.ToString(Pt);
}
