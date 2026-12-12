using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>Quem fez o pedido (cabeçalhos X-Demo-Perfil e X-Demo-Utilizador). Sem cabeçalhos: Sistema.</summary>
public interface IActorContext
{
    PerfilActor Perfil { get; }
    string Nome { get; }
}
