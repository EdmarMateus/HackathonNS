using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum OrigemCoordenadas
{
    [Description("GPS")] Gps = 1,
    [Description("Informada")] Informada = 3,
    [Description("Ponto no mapa")] PontoNoMapa = 2
}
