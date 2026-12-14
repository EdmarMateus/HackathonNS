namespace CadeLabs.Application.Calculators;

/// <summary>
/// Arredondamentos, todos metade para cima (MidpointRounding.AwayFromZero). Aplicam-se só no fim de um cálculo.
/// Os cálculos anteriores a este ficheiro (prémio, indemnização) ainda arredondam por conta própria (a unificar).
/// </summary>
public static class Arredondamento
{
    /// <summary>Milímetros mostrados e decididos: 1 casa.</summary>
    public static decimal Mm(decimal valor) => Math.Round(valor, 1, MidpointRounding.AwayFromZero);

    /// <summary>Kwanzas: 2 casas.</summary>
    public static decimal Aoa(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Milímetros guardados como dado (ex.: valor calibrado): 4 casas, a precisão da coluna e do original.
    /// Não é um resultado final: o arredondamento a 1 casa faz-se no fim de quem o usar.
    /// </summary>
    public static decimal MmGuardado(decimal valor) => Math.Round(valor, 4, MidpointRounding.AwayFromZero);

    /// <summary>Estatísticas sem unidade (correlação): 4 casas.</summary>
    public static double Estatistica(double valor) => Math.Round(valor, 4, MidpointRounding.AwayFromZero);
}
