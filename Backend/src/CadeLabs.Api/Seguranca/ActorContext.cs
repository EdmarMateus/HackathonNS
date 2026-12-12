using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Api.Seguranca;

/// <summary>Preenchido por <see cref="Middlewares.DemoActorMiddleware"/> em cada pedido.</summary>
public class ActorContext : IActorContext
{
    public PerfilActor Perfil { get; set; } = PerfilActor.Sistema;
    public string Nome { get; set; } = "Sistema";
}
