using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Quem agiu (cabeçalho X-Demo-Perfil). Não é autenticação, só registo.</summary>
public enum PerfilActor
{
    [Description("Sistema")] Sistema = 1,
    [Description("Agricultor")] Agricultor = 2,
    [Description("Funcionário NOSSA")] FuncionarioNossa = 3,
    [Description("Inspector")] Inspector = 4
}
