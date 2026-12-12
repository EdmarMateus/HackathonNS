using CadeLabs.Application.Interfaces;

namespace CadeLabs.Application.Mappers;

public static class NumeroApolice
{
    public static string Gerar(IClock clock) =>
        $"NS-{clock.Hoje.Year}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
}
