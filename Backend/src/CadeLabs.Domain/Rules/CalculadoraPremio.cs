namespace CadeLabs.Domain.Rules;

public sealed record ResultadoPremio(decimal CapitalAoa, decimal TaxaPercentual, decimal PremioAoa);

public static class CalculadoraPremio
{
    /// <summary>Calcula com taxa e arredondamento fornecidos. Não define uma tarifa comercial.</summary>
    public static ResultadoPremio Calcular(decimal capitalAoa, decimal taxaPercentual, int casasDecimais,
        MidpointRounding modoArredondamento)
    {
        if (capitalAoa <= 0)
            throw new ArgumentOutOfRangeException(nameof(capitalAoa), "O capital deve ser positivo.");
        if (taxaPercentual < 0)
            throw new ArgumentOutOfRangeException(nameof(taxaPercentual), "A taxa não pode ser negativa.");
        if (casasDecimais is < 0 or > 28)
            throw new ArgumentOutOfRangeException(nameof(casasDecimais));

        var premio = decimal.Round(capitalAoa * taxaPercentual / 100m, casasDecimais, modoArredondamento);
        return new(capitalAoa, taxaPercentual, premio);
    }
}
