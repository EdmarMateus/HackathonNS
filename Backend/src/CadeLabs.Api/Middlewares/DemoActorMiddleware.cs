using CadeLabs.Api.Seguranca;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Api.Middlewares;

/// <summary>
/// Lê X-Demo-Perfil (Agricultor|FuncionarioNossa|Inspector) e X-Demo-Utilizador (nome, pode vir com encodeURIComponent).
/// Não é autenticação: serve só para registar quem agiu. Sem cabeçalhos (ou perfil desconhecido) → Sistema.
/// </summary>
public class DemoActorMiddleware(RequestDelegate next)
{
    public const string CabecalhoPerfil = "X-Demo-Perfil";
    public const string CabecalhoUtilizador = "X-Demo-Utilizador";
    private const int MaxNome = 100;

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
            return next(context);
        }

        var perfilTexto = context.Request.Headers[CabecalhoPerfil].ToString().Trim();
        if (Enum.TryParse<PerfilActor>(perfilTexto, ignoreCase: true, out var perfil) && Enum.IsDefined(perfil)
            && !int.TryParse(perfilTexto, out _))
            actor.Perfil = perfil;

        var nome = Limpar(context.Request.Headers[CabecalhoUtilizador].ToString());
        actor.Nome = nome ?? (actor.Perfil == PerfilActor.Sistema ? "Sistema" : actor.Perfil.ToString());
        return next(context);
    }

    private static string? Limpar(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return null;
        try { valor = Uri.UnescapeDataString(valor); } catch (UriFormatException) { /* fica como veio */ }
        var limpo = new string(valor.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (limpo.Length == 0)
            return null;
        return limpo.Length > MaxNome ? limpo[..MaxNome] : limpo;
    }
}
