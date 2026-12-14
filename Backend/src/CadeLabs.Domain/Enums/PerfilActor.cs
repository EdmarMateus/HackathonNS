using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>
/// Quem agiu, tal como fica registado (auditoria, entradas dos casos). Vem do token (P13): Cliente → Agricultor,
/// Gestor → Gestor, Operador → Operador, Inspector → Inspector. FuncionarioNossa fica para os registos anteriores ao P13.
/// </summary>
public enum PerfilActor
{
    [Description("Sistema")] Sistema = 1,
    [Description("Agricultor")] Agricultor = 2,
    [Description("Funcionário NOSSA")] FuncionarioNossa = 3,
    [Description("Inspector")] Inspector = 4,
    [Description("Gestor")] Gestor = 5,
    [Description("Operador")] Operador = 6
}

public static class PerfilActorExtensions
{
    /// <summary>Funcionário da NOSSA: Gestor, Operador ou o perfil antigo FuncionarioNossa.</summary>
    public static bool EhFuncionarioNossa(this PerfilActor perfil) =>
        perfil is PerfilActor.FuncionarioNossa or PerfilActor.Gestor or PerfilActor.Operador;
}
