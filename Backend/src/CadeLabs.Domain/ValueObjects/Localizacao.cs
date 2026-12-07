using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.ValueObjects;

public class Localizacao
{
    public Provincia Provincia { get; set; }
    public string Municipio { get; set; } = string.Empty;
    public string? Comuna { get; set; }
    public string? Referencia { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? PrecisaoMetros { get; set; }
    public OrigemCoordenadas? Origem { get; set; }
}
