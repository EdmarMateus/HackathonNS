using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Seguranca;

/// <summary>
/// Não é autenticação (os cabeçalhos X-Demo-* são declarativos), mas evita que o ecrã do agricultor ou do inspector
/// dispare acções do funcionário por engano. Sem cabeçalhos (Sistema) é permitido, para testes por curl/Swagger.
/// </summary>
public static class Permissoes
{
    public static void ExigirFuncionario(IActorContext actor, string accao)
    {
        if (actor.Perfil is PerfilActor.Agricultor or PerfilActor.Inspector)
            throw new AccaoNaoPermitidaException($"Só um funcionário da NOSSA pode {accao}.");
    }
}
