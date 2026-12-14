using System.Globalization;
using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Volume;

/// <summary>
/// Climatologia por pêntada do ano (função pura): média e percentis das pêntadas completas na janela da normal.
/// Percentil por interpolação linear entre ordens (Hyndman–Fan tipo 7, o do Excel PERCENTIL e do numpy por defeito).
/// Com menos anos do que o mínimo, a linha existe mas sem estatísticas (diz quantos anos há).
/// </summary>
public static class ClimatologiaCalculator
{
    public static string Metodo(OpcoesClimatologia o) =>
        $"Pêntadas completas (100%) de {o.AnoInicio} a {o.AnoFim}; mínimo {o.MinimoAnos} anos. Média aritmética; percentis " +
        $"{string.Join(", ", o.Percentis)} por interpolação linear (Hyndman–Fan tipo 7). mm com 4 casas.";

    public static IReadOnlyList<ClimatologiaPentada> Calcular(Guid localId, Guid fonteId, IEnumerable<AcumuladoPentada> pentadas,
        OpcoesClimatologia o, DateTime agora)
    {
        var metodo = Metodo(o);
        var porPentada = pentadas
            .Where(p => p.LocalObservacaoId == localId && p.FonteDadosId == fonteId && p.Inicio.Year >= o.AnoInicio && p.Inicio.Year <= o.AnoFim
                        && p.CompletudePct >= 100m && p.Milimetros is not null)
            .GroupBy(p => p.PentadaDoAno)
            .ToDictionary(g => g.Key, g => g.Select(p => p.Milimetros!.Value).OrderBy(v => v).ToList());

        var r = new List<ClimatologiaPentada>();
        for (var pa = 1; pa <= 72; pa++)
        {
            var valores = porPentada.GetValueOrDefault(pa) ?? [];
            var suficiente = valores.Count >= o.MinimoAnos && valores.Count > 0;
            r.Add(new ClimatologiaPentada
            {
                LocalObservacaoId = localId,
                FonteDadosId = fonteId,
                PentadaDoAno = pa,
                AnoInicio = o.AnoInicio,
                AnoFim = o.AnoFim,
                AnosComDado = valores.Count,
                MediaMm = suficiente ? Arredondamento.MmGuardado(valores.Average()) : null,
                PercentisJson = suficiente
                    ? JsonSerializer.Serialize(o.Percentis.Distinct().Order().ToDictionary(p => p.ToString(CultureInfo.InvariantCulture),
                        p => Arredondamento.MmGuardado(Percentil(valores, p))))
                    : "{}",
                Metodo = metodo,
                CalculadaEm = agora
            });
        }
        return r;
    }

    /// <summary>Percentil p (0–100) de valores já ordenados, tipo 7: h = (n − 1)·p/100, interpolação entre ⌊h⌋ e ⌈h⌉.</summary>
    public static decimal Percentil(IReadOnlyList<decimal> ordenados, int p)
    {
        if (ordenados.Count == 0) throw new ArgumentException("Sem valores.", nameof(ordenados));
        if (p is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(p));
        var h = (ordenados.Count - 1) * p / 100m;
        var i = (int)Math.Floor(h);
        if (i >= ordenados.Count - 1) return ordenados[^1];
        return ordenados[i] + (h - i) * (ordenados[i + 1] - ordenados[i]);
    }
}
