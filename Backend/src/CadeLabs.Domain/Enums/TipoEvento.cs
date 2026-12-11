using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum TipoEvento
{
    [Description("Chuva diária")] ChuvaDiaria = 1,
    [Description("Alerta de seca")] AlertaSeca = 2
}
