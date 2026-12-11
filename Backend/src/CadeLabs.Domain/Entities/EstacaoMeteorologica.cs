using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class EstacaoMeteorologica : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public Provincia Provincia { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public FonteDados Fonte { get; set; } = FonteDados.Inamet;
}
