using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Seguranca;

/// <summary>Nomes das claims do token e conversão entre o perfil do utilizador e o perfil registado na auditoria.</summary>
public static class PerfisAcesso
{
    public const string ClaimSub = "sub";
    public const string ClaimPerfil = "perfil";
    public const string ClaimAgricultorId = "agricultorId";
    public const string ClaimNome = "name";
    /// <summary>Sessão (SessaoUtilizador.Id) e família de sessões: só nos tokens de contas registadas.</summary>
    public const string ClaimSessao = "sid";
    public const string ClaimFamilia = "fam";

    public static PerfilActor ParaActor(PerfilUtilizador perfil) => perfil switch
    {
        PerfilUtilizador.Cliente => PerfilActor.Agricultor,
        PerfilUtilizador.Gestor => PerfilActor.Gestor,
        PerfilUtilizador.Operador => PerfilActor.Operador,
        PerfilUtilizador.Inspector => PerfilActor.Inspector,
        _ => throw new ArgumentOutOfRangeException(nameof(perfil), perfil, "Perfil desconhecido.")
    };

    /// <summary>Inverso de <see cref="ParaActor"/> (FuncionarioNossa, dos registos antigos, conta como Gestor). Sistema → null.</summary>
    public static PerfilUtilizador? DeActor(PerfilActor perfil) => perfil switch
    {
        PerfilActor.Agricultor => PerfilUtilizador.Cliente,
        PerfilActor.Gestor or PerfilActor.FuncionarioNossa => PerfilUtilizador.Gestor,
        PerfilActor.Operador => PerfilUtilizador.Operador,
        PerfilActor.Inspector => PerfilUtilizador.Inspector,
        _ => null
    };

    /// <summary>
    /// Lê um perfil escrito por extenso (claim ou cabeçalho X-Demo-Perfil de desenvolvimento). Aceita também os nomes
    /// anteriores ao P13 (Agricultor → Cliente, FuncionarioNossa → Gestor). Números e textos desconhecidos → null.
    /// </summary>
    public static PerfilUtilizador? Interpretar(string? texto)
    {
        var t = texto?.Trim();
        if (string.IsNullOrEmpty(t) || t.Any(char.IsDigit))
            return null;
        if (Enum.TryParse<PerfilUtilizador>(t, ignoreCase: true, out var perfil) && Enum.IsDefined(perfil))
            return perfil;
        if (t.Equals(nameof(PerfilActor.Agricultor), StringComparison.OrdinalIgnoreCase))
            return PerfilUtilizador.Cliente;
        if (t.Equals(nameof(PerfilActor.FuncionarioNossa), StringComparison.OrdinalIgnoreCase))
            return PerfilUtilizador.Gestor;
        return null;
    }
}
