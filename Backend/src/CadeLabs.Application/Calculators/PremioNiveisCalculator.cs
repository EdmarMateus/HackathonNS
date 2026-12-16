using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

/// <summary>Resultado do prémio por níveis, com os passos em texto e as entradas.</summary>
public record PremioNiveis(decimal Capital, decimal PerdaEsperada, decimal CarregamentoPct, decimal Premio, IReadOnlyList<string> Passos);

/// <summary>
/// Prémio por níveis de seca (P3): perda esperada = Σ probabilidade × % do capital × capital; prémio = perda × (1 + carregamento).
/// Puro; arredonda só no fim (AOA, 2 casas). Ex.: 200 000 × (8 %×25 % + 5 %×50 % + 2 %×100 %) = 13 000; × 1,40 = 18 200 AOA.
/// </summary>
public static class PremioNiveisCalculator
{
    public static PremioNiveis Calcular(decimal capital, IReadOnlyList<NivelSeveridade> niveis, decimal carregamentoPct)
    {
        var ordenados = NivelSeveridade.Validar(niveis);
        var passos = new List<string>();
        var perda = 0m;
        foreach (var n in ordenados)
        {
            var parcela = n.ProbabilidadePct / 100m * n.CapitalPct / 100m * capital;
            perda += parcela;
            passos.Add($"Nível {n.Nivel}: {n.ProbabilidadePct:0.##} % × {n.CapitalPct:0.##} % × {capital:0.##} AOA = {Arredondamento.Aoa(parcela):0.00} AOA");
        }
        var premio = perda * (1m + carregamentoPct / 100m);
        passos.Add($"Perda esperada {Arredondamento.Aoa(perda):0.00} AOA × (1 + {carregamentoPct:0.##} %) = {Arredondamento.Aoa(premio):0.00} AOA");
        return new PremioNiveis(capital, Arredondamento.Aoa(perda), carregamentoPct, Arredondamento.Aoa(premio), passos);
    }

    /// <summary>Níveis lidos dos parâmetros NIVEL_n_* (LeitorParametros garante que existem).</summary>
    public static IReadOnlyList<NivelSeveridade> NiveisDe(IReadOnlyDictionary<string, ParametroActuarial> p) =>
        CodigosParametros.Niveis.Select(n => new NivelSeveridade(n,
            p[CodigosParametros.NivelLimitePctNormal(n)].Valor, p[CodigosParametros.NivelCapitalPct(n)].Valor,
            p[CodigosParametros.NivelProbabilidadePct(n)].Valor)).ToList();

    public static IReadOnlyList<string> CodigosNecessarios =>
        [.. CodigosParametros.Niveis.SelectMany(n => new[] { CodigosParametros.NivelLimitePctNormal(n), CodigosParametros.NivelCapitalPct(n), CodigosParametros.NivelProbabilidadePct(n) }),
         CodigosParametros.CarregamentoTotalPct];
}
