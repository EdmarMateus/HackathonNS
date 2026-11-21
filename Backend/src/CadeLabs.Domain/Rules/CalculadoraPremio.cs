namespace CadeLabs.Domain.Rules;

/// Taxas sobre o prémio puro; Impostos sobre o subtotal. Valores a fixar pela tarifa NOSSA (nos seeds são fictícios).
public sealed record ComponentesPremio(decimal MargemRisco, decimal Despesas, decimal Resseguro, decimal MargemComercial, decimal Impostos);

public sealed record PremioCalculado(
    decimal TaxaPura, decimal PremioPuro, decimal PremioComercial,
    int CampanhasUtilizadas, decimal FrequenciaActivacao, decimal PerdaMaximaAoa);

public static class CalculadoraPremio
{
    /// acumuladosHistoricosMm: P da MESMA janela em cada campanha histórica válida.
    public static PremioCalculado Calcular(
        RegrasCobertura regras, IReadOnlyList<decimal> acumuladosHistoricosMm, decimal capitalAoa, ComponentesPremio c)
    {
        if (acumuladosHistoricosMm.Count == 0)
            throw new ArgumentException("Sem campanhas históricas utilizáveis.", nameof(acumuladosHistoricosMm));

        var fraccoes = acumuladosHistoricosMm
            .Select(p => MotorDeActivacao.NivelPara(regras, p)?.Fraccao ?? 0m).ToList();
        var taxaPura = fraccoes.Average();
        var puro = Math.Round(capitalAoa * taxaPura, 2);
        var subtotal = puro * (1 + c.MargemRisco + c.Despesas + c.Resseguro + c.MargemComercial);
        var comercial = Math.Round(subtotal * (1 + c.Impostos), 2);

        return new(taxaPura, puro, comercial, fraccoes.Count,
            (decimal)fraccoes.Count(f => f > 0) / fraccoes.Count, Math.Round(capitalAoa * fraccoes.Max(), 2));
    }
}