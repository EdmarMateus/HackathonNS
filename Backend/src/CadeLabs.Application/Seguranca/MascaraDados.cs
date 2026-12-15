using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Seguranca;

/// <summary>
/// Dados pessoais nas respostas (P13f): telefone e documento (NIF) só por inteiro para o próprio Cliente, para o Operador
/// (que fala com o agricultor e paga) e para o Sistema; os outros perfis vêem só os últimos 3 caracteres.
/// </summary>
public static class MascaraDados
{
    public const int CaracteresVisiveis = 3;

    public static bool VeCompleto(IActorContext actor, Guid agricultorId) => actor.Perfil switch
    {
        PerfilActor.Sistema or PerfilActor.Operador => true,
        PerfilActor.Agricultor => actor.AgricultorId == agricultorId,
        _ => false
    };

    /// <summary>"923100700" → "******700". Textos de 3 caracteres ou menos ficam todos tapados.</summary>
    public static string Mascarar(string valor)
    {
        var v = valor.Trim();
        if (v.Length <= CaracteresVisiveis) return new string('*', v.Length);
        return new string('*', v.Length - CaracteresVisiveis) + v[^CaracteresVisiveis..];
    }

    public static string? MascararOpcional(string? valor) => string.IsNullOrEmpty(valor) ? valor : Mascarar(valor);
}
