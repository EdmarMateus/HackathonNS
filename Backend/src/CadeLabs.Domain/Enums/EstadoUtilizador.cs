using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum EstadoUtilizador
{
    [Description("Activo")] Activo = 1,
    [Description("Bloqueado")] Bloqueado = 2,
    [Description("Desactivado")] Desactivado = 3
}
