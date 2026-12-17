using System.Security.Claims;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Api.Middlewares;

/// <summary>
/// Depois da autenticação: o actor (auditoria, casos) passa a vir das claims do token (sub, perfil, agricultorId, name).
/// Sem utilizador autenticado → Sistema. A consola /demo e as entradas INAMET/GGPEN agem sempre como Sistema.
/// </summary>
public class ActorMiddleware(RequestDelegate next)
{
    public const string NomeSistemaDemo = "Sistema (demo)";

    public Task InvokeAsync(HttpContext context, ActorContext actor)
    {
        // A consola de demonstração cria dados em nome de várias pessoas (cenários, carteira):
        // o autor é sempre o sistema, nunca o utilizador que estava com a sessão aberta.
        // O mesmo para as entradas INAMET/GGPEN (sistemas externos, simulados na demo).
        if (context.Request.Path.StartsWithSegments("/api/v1/demo", StringComparison.OrdinalIgnoreCase)
            || (HttpMethods.IsPost(context.Request.Method)
                && context.Request.Path.StartsWithSegments("/api/v1/eventos", StringComparison.OrdinalIgnoreCase)))
        {
            actor.Perfil = PerfilActor.Sistema;
            actor.Nome = NomeSistemaDemo;
            // A7: em POST /eventos guarda-se à parte quem está autenticado (separação de funções); na consola /demo não.
            if (!context.Request.Path.StartsWithSegments("/api/v1/demo", StringComparison.OrdinalIgnoreCase))
            {
                var real = new ActorContext();
                Preencher(real, context.User);
                if (real.Perfil != PerfilActor.Sistema)
                {
                    actor.NomeAutenticado = real.Nome;
                    actor.SubAutenticado = real.Sub;
                }
            }
            return next(context);
        }

        Preencher(actor, context.User);
        return next(context);
    }

    public static void Preencher(ActorContext actor, ClaimsPrincipal utilizador)
    {
        if (utilizador.Identity?.IsAuthenticated != true
            || PerfisAcesso.Interpretar(utilizador.FindFirst(PerfisAcesso.ClaimPerfil)?.Value) is not { } perfil)
        {
            actor.Perfil = PerfilActor.Sistema;
            actor.Nome = "Sistema";
            return;
        }
        actor.Perfil = PerfisAcesso.ParaActor(perfil);
        actor.Sub = utilizador.FindFirst(PerfisAcesso.ClaimSub)?.Value;
        actor.Nome = utilizador.FindFirst(PerfisAcesso.ClaimNome)?.Value ?? perfil.ToString();
        actor.AgricultorId = Guid.TryParse(utilizador.FindFirst(PerfisAcesso.ClaimAgricultorId)?.Value, out var a) ? a : null;
        actor.SessaoId = Guid.TryParse(utilizador.FindFirst(PerfisAcesso.ClaimSessao)?.Value, out var s) ? s : null;
    }
}
