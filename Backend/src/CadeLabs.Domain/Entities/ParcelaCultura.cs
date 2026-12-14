using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Uma cultura numa parcela, numa campanha (consórcio: várias culturas na mesma parcela).
/// A soma das percentagens por parcela e campanha não passa 100% e a mesma cultura não se repete.
/// Cada uma pode ter a sua apólice: capital = área da parcela × percentagem × capital por hectare.
/// </summary>
public class ParcelaCultura : BaseEntity
{
    public Guid ParcelaId { get; set; }
    public Cultura Cultura { get; set; }
    /// <summary>Campanha agrícola, "2026/2027" (de 1 de Agosto a 31 de Julho).</summary>
    public string Campanha { get; set; } = string.Empty;
    /// <summary>0 a 100.</summary>
    public decimal PercentagemArea { get; set; }
}
