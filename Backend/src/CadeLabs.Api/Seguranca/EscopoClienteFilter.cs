using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CadeLabs.Api.Seguranca;

/// <summary>
/// Filtro global: nas listagens com parâmetro agricultorId, o Cliente só pode pedir o seu (em falta → preenchido com o
/// do token; outro → 403). Um único sítio, em vez de verificações espalhadas pelos controllers.
/// </summary>
// TODO(P13a): âmbito do Cliente nos endpoints por id (casos, mensagens, notificação lida, cotações); hoje só apólice e explicação.
public class EscopoClienteFilter(IActorContext actor) : IAsyncActionFilter
{
    public const string Parametro = "agricultorId";

    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (actor.Perfil != PerfilActor.Agricultor
            || !context.ActionDescriptor.Parameters.Any(p => string.Equals(p.Name, Parametro, StringComparison.OrdinalIgnoreCase)))
            return next();

        var chave = context.ActionArguments.Keys.FirstOrDefault(k => string.Equals(k, Parametro, StringComparison.OrdinalIgnoreCase)) ?? Parametro;
        var pedido = context.ActionArguments.TryGetValue(chave, out var v) ? v as Guid? : null;
        if (actor.AgricultorId is not { } proprio || (pedido is { } p && p != Guid.Empty && p != proprio))
        {
            var problema = new ProblemDetails { Status = 403, Title = "Sem permissão", Detail = "O Cliente só pode consultar os seus próprios dados." };
            problema.Extensions["codigo"] = "SEM_PERMISSAO";
            context.Result = new ObjectResult(problema) { StatusCode = 403, ContentTypes = { "application/problem+json" } };
            return Task.CompletedTask;
        }
        context.ActionArguments[chave] = proprio;
        return next();
    }
}
