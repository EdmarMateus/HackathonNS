using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <summary>
/// Aptidão do solo e vigor da vegetação de uma parcela (A.4), por amostragem: uma grelha regular de pontos dentro do polígono, cada um a
/// valer a mesma área. Um ponto sozinho conta como a parcela toda.
/// </summary>
public static class TerrenoCalculator
{
    private const int PorLado = 15;

    public static TerrenoParcela Medir(GeometriaParcela g, Cultura cultura, ICamadasPiloto camadas)
    {
        var pontos = Amostra(g);
        var solo = pontos.Select(p => camadas.Aptidao(cultura, p.Lat, p.Lon)).ToList();
        var ndvi = pontos.Select(p => camadas.NdviAnual(p.Lat, p.Lon)).OfType<(decimal Valor, int Ano)>().ToList();
        return new(solo.OfType<AptidaoSolo>().GroupBy(s => s.Classe).MaxBy(x => x.Count())?.Key,
            Math.Round(100m * solo.Count(s => s is { Apto: true }) / pontos.Count, 1, MidpointRounding.AwayFromZero),
            ndvi.Count == 0 ? null : Mediana(ndvi.Select(n => n.Valor)), ndvi.Count == 0 ? null : ndvi[0].Ano);
    }

    /// <summary>Centros de uma grelha de 15 × 15 sobre a caixa do polígono, só os que caem dentro; num polígono muito fino, o centro.</summary>
    public static IReadOnlyList<(double Lat, double Lon)> Amostra(GeometriaParcela g)
    {
        if (!g.EhPoligono) return [(g.Latitude, g.Longitude)];
        double s = g.Vertices.Min(v => v.Lat), n = g.Vertices.Max(v => v.Lat), o = g.Vertices.Min(v => v.Lon), l = g.Vertices.Max(v => v.Lon);
        var r = new List<(double, double)>();
        for (var i = 0; i < PorLado; i++)
            for (var j = 0; j < PorLado; j++)
            {
                double lat = s + (n - s) * (i + 0.5) / PorLado, lon = o + (l - o) * (j + 0.5) / PorLado;
                if (Dentro(g.Vertices, lat, lon)) r.Add((lat, lon));
            }
        return r.Count > 0 ? r : [(g.Latitude, g.Longitude)];
    }

    private static bool Dentro(IReadOnlyList<(double Lat, double Lon)> v, double lat, double lon)
    {
        var dentro = false;
        for (int i = 0, j = v.Count - 1; i < v.Count; j = i++)
            if (v[i].Lat > lat != v[j].Lat > lat && lon < (v[j].Lon - v[i].Lon) * (lat - v[i].Lat) / (v[j].Lat - v[i].Lat) + v[i].Lon) dentro = !dentro;
        return dentro;
    }

    private static decimal Mediana(IEnumerable<decimal> valores)
    {
        var o = valores.Order().ToList();
        return o.Count % 2 == 1 ? o[o.Count / 2] : (o[o.Count / 2 - 1] + o[o.Count / 2]) / 2m;
    }
}
