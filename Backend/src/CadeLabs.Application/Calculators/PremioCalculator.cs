using CadeLabs.Application.Extensions;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Calculators;

/// <summary>
/// Prémio comercial:
///   Puro    = Capital × Taxa
///   Margem  = Puro × MargemPercentual
///   Imposto = (Puro + Margem) × ImpostoPercentual
///   Total   = Puro + Margem + Imposto
/// Cada parcela é arredondada a 2 casas (meio para cima) e o total é a soma das parcelas arredondadas.
/// </summary>
public static class PremioCalculator
{
    public static ResultadoPremio Calcular(decimal capital, ProdutoSeguro produto) =>
        Calcular(capital, produto.TaxaPremio, produto.MargemPercentual, produto.ImpostoPercentual);

    public static ResultadoPremio Calcular(decimal capital, decimal taxa, decimal margemPercentual, decimal impostoPercentual)
    {
        var puro = Arredondar(capital * taxa);
        var margem = Arredondar(puro * margemPercentual);
        var imposto = Arredondar((puro + margem) * impostoPercentual);
        var total = puro + margem + imposto;

        var passos = new List<string>
        {
            $"Prémio puro: capital {capital.ToValor()} × {taxa.ToPercentagem()} = {puro.ToValor()} AOA",
            $"Margem: {puro.ToValor()} × {margemPercentual.ToPercentagem()} = {margem.ToValor()} AOA",
            $"Imposto: ({puro.ToValor()} + {margem.ToValor()}) × {impostoPercentual.ToPercentagem()} = {imposto.ToValor()} AOA",
            $"Total a pagar: {puro.ToValor()} + {margem.ToValor()} + {imposto.ToValor()} = {total.ToValor()} AOA"
        };

        return new ResultadoPremio(puro, margem, imposto, total, passos);
    }

    private static decimal Arredondar(decimal valor) =>
        Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
