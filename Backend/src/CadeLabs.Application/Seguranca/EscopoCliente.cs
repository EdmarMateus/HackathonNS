using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Seguranca;

/// <summary>
/// O Cliente só vê os seus dados. Recurso de outro agricultor → 404 (não 403), para não revelar que existe.
/// Os outros perfis passam (o que podem fazer já foi decidido pelas políticas).
/// </summary>
public static class EscopoCliente
{
    public static bool PodeVer(IActorContext actor, Guid? agricultorIdDoRecurso) =>
        actor.Perfil != PerfilActor.Agricultor
        || (actor.AgricultorId is { } proprio && proprio == agricultorIdDoRecurso);

    public static void ExigirDono(IActorContext actor, Guid? agricultorIdDoRecurso, string recurso)
    {
        if (!PodeVer(actor, agricultorIdDoRecurso))
            throw new NotFoundException($"{recurso} não encontrada.");
    }
}
