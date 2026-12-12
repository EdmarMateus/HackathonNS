using CadeLabs.Application.Extensions;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Notificacoes;

/// <summary>Textos curtos, em português simples, para o agricultor.</summary>
public static class MensagensNotificacao
{
    public const string TituloApoliceActiva = "Apólice activa";

    public static string ApoliceActiva(Apolice apolice, ProdutoSeguro produto, EstacaoMeteorologica estacao)
    {
        var limites = string.Join(" ou ", produto.Fases.OrderBy(f => f.DiaInicio)
            .Select(f => $"{f.GatilhoMm.ToMm()} na {f.Nome}"));
        return $"A apólice {apolice.Numero} está activa. Pagou {apolice.PremioTotal.ToValor()} AOA. " +
               $"Medimos a chuva na estação {estacao.Nome}. Recebe dinheiro se chover menos de {limites} " +
               "(1 mm = 1 litro por metro quadrado).";
    }

    public static string Chuva(EstacaoMeteorologica estacao, decimal milimetros, FaseCobertura? fase, decimal? acumuladoFase) =>
        $"Estação {estacao.Nome}: {milimetros.ToMm()} ({milimetros.ToLitros()} litros por metro quadrado)." +
        (fase is null || acumuladoFase is null
            ? ""
            : $" {fase.Nome}: {acumuladoFase.Value.ToMm()} de {fase.GatilhoMm.ToMm()} até agora.");

    public static string LinhaFase(FaseCobertura f, AvaliacaoFase a)
    {
        var comparacao = a.AcumuladoMm > f.GatilhoMm ? "acima de" : a.AcumuladoMm == f.GatilhoMm ? "igual a" : "abaixo de";
        return $"{f.Nome}: choveu {a.AcumuladoMm.ToMm()} ({a.AcumuladoMm.ToLitros()} litros por metro quadrado), " +
               $"{comparacao} {f.GatilhoMm.ToMm()} → {a.ValorCalculado.ToValor()} AOA.";
    }
}
