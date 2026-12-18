using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Domain.ValueObjects;

/// <summary>
/// Área com a unidade em que foi introduzida. O domínio usa sempre <see cref="Hectares"/> (4 casas decimais);
/// <see cref="Valor"/> e <see cref="Unidade"/> só servem para mostrar o que a pessoa escreveu.
/// 1 km² = 100 ha; 1 ha = 10 000 m².
/// </summary>
public readonly record struct Area(decimal Valor, UnidadeArea Unidade, decimal Hectares)
{
    public const decimal M2PorHectare = 10_000m;
    public const decimal HectaresPorKm2 = 100m;
    public const int CasasHectares = 4;
    /// <summary>Limite por omissão contra valores absurdos (configurável em Cobertura:AreaMaximaHa).</summary>
    public const decimal MaximoHectaresPadrao = 100_000m;

    public static Area De(decimal valor, UnidadeArea unidade, decimal maximoHectares = MaximoHectaresPadrao)
    {
        if (!Enum.IsDefined(unidade))
            throw new DomainException("A unidade de área é inválida. Use ha, m2 ou km2.");
        if (valor <= 0)
            throw new DomainException("A área deve ser maior que zero.");

        var hectares = ParaHectares(valor, unidade);
        if (hectares <= 0)
            throw new DomainException($"A área é demasiado pequena: {valor} {Sigla(unidade)} dá menos de 0,0001 ha (1 m²).");
        if (hectares > maximoHectares)
            throw new DomainException(
                $"A área não pode passar {maximoHectares:0.##} ha ({maximoHectares / HectaresPorKm2:0.##} km²). Confirme o valor e a unidade.");
        return new Area(valor, unidade, hectares);
    }

    public static Area DeHectares(decimal hectares, decimal maximoHectares = MaximoHectaresPadrao) =>
        De(hectares, UnidadeArea.Ha, maximoHectares);

    public static decimal ParaHectares(decimal valor, UnidadeArea unidade) => Math.Round(unidade switch
    {
        UnidadeArea.Ha => valor,
        UnidadeArea.M2 => valor / M2PorHectare,
        UnidadeArea.Km2 => valor * HectaresPorKm2,
        _ => throw new DomainException("A unidade de área é inválida. Use ha, m2 ou km2.")
    }, CasasHectares, MidpointRounding.AwayFromZero);

    public static decimal DeHectaresPara(decimal hectares, UnidadeArea unidade) => unidade switch
    {
        UnidadeArea.Ha => hectares,
        UnidadeArea.M2 => hectares * M2PorHectare,
        UnidadeArea.Km2 => hectares / HectaresPorKm2,
        _ => throw new DomainException("A unidade de área é inválida. Use ha, m2 ou km2.")
    };

    /// <summary>Código usado na API: "ha", "m2", "km2".</summary>
    public static string Codigo(UnidadeArea u) => u switch { UnidadeArea.M2 => "m2", UnidadeArea.Km2 => "km2", _ => "ha" };

    public static string Sigla(UnidadeArea u) => u switch { UnidadeArea.M2 => "m²", UnidadeArea.Km2 => "km²", _ => "ha" };

    /// <summary>Aceita os códigos de API ha/m2/km2 e os atalhos ha/m/km enviados pelo formulário, além dos nomes por extenso.</summary>
    public static UnidadeArea LerUnidade(string? texto) => (texto ?? "ha").Trim().ToLowerInvariant() switch
    {
        "" or "ha" or "hectare" or "hectares" => UnidadeArea.Ha,
        "m" or "m2" or "m²" or "metro quadrado" or "metros quadrados" => UnidadeArea.M2,
        "km" or "km2" or "km²" or "quilometro quadrado" or "quilómetro quadrado" or "quilómetros quadrados" => UnidadeArea.Km2,
        _ => throw new DomainException($"Unidade de área desconhecida: \"{texto}\". Use ha, m2 ou km2.")
    };
}
