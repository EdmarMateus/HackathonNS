using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>Onde a chuva foi medida ou estimada: uma estação ou o centro de uma célula de grelha. Código único.</summary>
public class LocalObservacao : BaseEntity
{
    public TipoLocalObservacao Tipo { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}
