using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CadeLabs.Api.Seguranca;

/// <summary>As rotas de demonstração só respondem com DEMO_ENABLED=true (desligado por omissão). Corre depois da autorização por perfil.</summary>
public class DemoActivoFilter(IConfiguration configuracao) : IResourceFilter
{
    public const string Codigo = "DEMO_DESACTIVADA";

    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        if (!string.Equals(configuracao["DEMO_ENABLED"], "true", StringComparison.OrdinalIgnoreCase))
            throw new AccaoNaoPermitidaException("O modo demonstração está desligado neste ambiente (DEMO_ENABLED).", Codigo);
    }

    public void OnResourceExecuted(ResourceExecutedContext context) { }
}
