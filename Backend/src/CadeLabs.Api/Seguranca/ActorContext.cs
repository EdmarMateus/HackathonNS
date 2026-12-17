using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Api.Seguranca;

/// <summary>Preenchido por <see cref="Middlewares.ActorMiddleware"/> em cada pedido, a partir das claims do token.</summary>
public class ActorContext : IActorContext
{
    public PerfilActor Perfil { get; set; } = PerfilActor.Sistema;
    public string Nome { get; set; } = "Sistema";
    public string? Sub { get; set; }
    public Guid? AgricultorId { get; set; }
    public Guid? SessaoId { get; set; }
    public string? NomeAutenticado { get; set; }
    public string? SubAutenticado { get; set; }
}
