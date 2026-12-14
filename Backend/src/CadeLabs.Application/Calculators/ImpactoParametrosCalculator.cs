using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <summary>
/// Compara o que uma apólice receberia com dois conjuntos de parâmetros, sobre a mesma chuva observada.
/// Só contam fases decididas (Fechadas); fases abertas ou suspensas valem 0 nos dois lados.
/// </summary>
public static class ImpactoParametrosCalculator
{
    public record Resultado(
        ResultadoIndemnizacao Actual,
        ResultadoIndemnizacao Proposto,
        decimal ValorActual,
        decimal ValorProposto);

    public static Resultado Comparar(
        IReadOnlyList<FaseCobertura> fasesActuais, decimal minimoActual,
        IReadOnlyList<FaseCobertura> fasesPropostas, decimal minimoProposto,
        decimal capital, DateOnly sementeira,
        IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras, DateOnly hoje)
    {
        var actual = IndemnizacaoCalculator.Calcular(fasesActuais, capital, sementeira, leituras, hoje, "estação", minimoActual);
        var proposto = IndemnizacaoCalculator.Calcular(fasesPropostas, capital, sementeira, leituras, hoje, "estação", minimoProposto);
        return new Resultado(actual, proposto, Total(actual, capital), Total(proposto, capital));
    }

    /// <summary>Soma das fases fechadas, limitada ao capital (mesma regra da decisão final).</summary>
    public static decimal Total(ResultadoIndemnizacao r, decimal capital) =>
        Math.Min(r.Fases.Where(f => f.Estado == EstadoAvaliacaoFase.Fechada).Sum(f => f.ValorCalculado ?? 0m), capital);

    public static List<FaseCobertura> ParaFases(IEnumerable<ParametrosFase> fases) =>
        fases.OrderBy(f => f.DiaInicio)
            .Select(f => new FaseCobertura
            {
                Nome = f.Nome, DiaInicio = f.DiaInicio, DiaFim = f.DiaFim,
                PesoCapital = f.PesoCapital, GatilhoMm = f.GatilhoMm, SaidaMm = f.SaidaMm, Indice = f.Indice
            })
            .ToList();
}
