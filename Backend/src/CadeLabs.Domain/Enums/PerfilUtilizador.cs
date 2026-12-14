using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Perfil de quem se autentica (claim "perfil" do token). Decide o que cada pessoa pode fazer.</summary>
public enum PerfilUtilizador
{
    [Description("Cliente")] Cliente = 1,
    [Description("Gestor")] Gestor = 2,
    [Description("Operador")] Operador = 3,
    [Description("Inspector")] Inspector = 4
}
