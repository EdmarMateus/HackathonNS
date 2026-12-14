using CadeLabs.Application.Calculators;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Notificacoes;

/// <summary>Textos curtos, em português simples, para o agricultor.</summary>
public static class MensagensNotificacao
{
    public const string TituloApoliceActiva = "Apólice activa";

    public static string ApoliceActiva(Apolice apolice, ProdutoSeguro produto, EstacaoMeteorologica estacao)
    {
        var limites = string.Join(" ou ", produto.Fases.OrderBy(f => f.DiaInicio)
            .Select(f => f.Indice == TipoIndice.Cdd
                ? $"se houver mais de {f.GatilhoMm:0.##} dias seguidos sem chuva na {f.Nome}"
                : $"se chover menos de {f.GatilhoMm.ToMm()} na {f.Nome}"));
        return $"A apólice {apolice.Numero} está activa. Pagou {apolice.PremioTotal.ToValor()} AOA. " +
               $"Medimos a chuva na {IndemnizacaoCalculator.LocalFonte(estacao.Nome)}. Recebe dinheiro {limites} " +
               "(1 mm = 1 litro por metro quadrado).";
    }

    public static string Chuva(EstacaoMeteorologica estacao, decimal milimetros, FaseCobertura? fase, decimal? acumuladoFase) =>
        $"Choveu {milimetros.ToMm()} na {IndemnizacaoCalculator.LocalFonte(estacao.Nome)} ({milimetros.ToLitros()} litros por metro quadrado)." +
        (fase is null || acumuladoFase is null
            ? ""
            : $" {fase.Nome}: {acumuladoFase.Value.ToMm()} de {fase.GatilhoMm.ToMm()} até agora.");

    public static string LinhaFase(FaseCobertura f, ResultadoFase r)
    {
        if (r.Indice == TipoIndice.Cdd)
            return $"{f.Nome}: {r.ValorIndice ?? 0:0} dias seguidos sem chuva útil (limite {f.GatilhoMm:0.##}) → {(r.ValorCalculado ?? 0m).ToValor()} AOA.";
        var comparacao = r.AcumuladoMm > f.GatilhoMm ? "acima de" : r.AcumuladoMm == f.GatilhoMm ? "igual a" : "abaixo de";
        return $"{f.Nome}: choveu {r.AcumuladoMm.ToMm()} ({r.AcumuladoMm.ToLitros()} litros por metro quadrado), " +
               $"{comparacao} {f.GatilhoMm.ToMm()} → {(r.ValorCalculado ?? 0m).ToValor()} AOA.";
    }

    public static string AlertaGgpen(string provincia, string descricao, EstacaoMeteorologica? estacao) =>
        $"Alerta de seca do GGPEN na sua província ({provincia}): {descricao} " +
        $"O pagamento só depende da chuva medida pelo INAMET{(estacao is null ? "" : $" na {IndemnizacaoCalculator.LocalFonte(estacao.Nome)}")}, " +
        "em mm (1 mm = 1 litro por metro quadrado).";
}
