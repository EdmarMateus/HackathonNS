using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CadeLabs.Api.Seguranca;

/// <summary>
/// Políticas nomeadas. Os endpoints referem só o nome da política; quem a satisfaz decide-se aqui.
/// O P13 (autenticação a sério) define os perfis Gestor e Operador e actualiza esta lista, sem mexer nos endpoints.
/// </summary>
public static class Politicas
{
    /// <summary>Uploads e importações (lotes, pacotes, camadas, observações, estações) e exportações de dados importados.</summary>
    public const string PodeCarregarDados = "PodeCarregarDados";

    /// <summary>Perfis aceites por PodeCarregarDados. Por agora só FuncionarioNossa (P13: Gestor e Operador).</summary>
    public static readonly PerfilActor[] PerfisPodeCarregarDados = [PerfilActor.FuncionarioNossa];

    /// <summary>Limitação de pedidos dos uploads (por actor e IP).</summary>
    public const string LimiteUploads = "uploads";
}

/// <summary>
/// Esquema de autenticação da demonstração: o mesmo X-Demo-Perfil do DemoActorMiddleware passa a claim de papel, para as
/// políticas poderem decidir. Não é autenticação (o P13 substitui-o); sem cabeçalho o actor é o Sistema.
/// </summary>
public class DemoAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Esquema = "Demo";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var actor = Context.RequestServices.GetRequiredService<ActorContext>();
        var identidade = new ClaimsIdentity([new Claim(ClaimTypes.Name, actor.Nome), new Claim(ClaimTypes.Role, actor.Perfil.ToString())], Esquema);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidade), Esquema)));
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        Response.ContentType = "application/problem+json; charset=utf-8";
        var problema = new ProblemDetails
        {
            Status = 403,
            Title = "Sem permissão",
            Detail = $"Esta operação exige a política {Politicas.PodeCarregarDados} (perfis aceites: " +
                     $"{string.Join(", ", Politicas.PerfisPodeCarregarDados)}). Envie o perfil no cabeçalho X-Demo-Perfil."
        };
        problema.Extensions["codigo"] = "SEM_PERMISSAO";
        await Response.WriteAsync(JsonSerializer.Serialize(problema, Json));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) => HandleForbiddenAsync(properties);
}

public static class AutorizacaoExtensions
{
    public static IServiceCollection AddPoliticasDemo(this IServiceCollection services)
    {
        services.AddAuthentication(DemoAuthenticationHandler.Esquema)
            .AddScheme<AuthenticationSchemeOptions, DemoAuthenticationHandler>(DemoAuthenticationHandler.Esquema, null);
        services.AddAuthorization(o => o.AddPolicy(Politicas.PodeCarregarDados,
            p => p.RequireRole(Politicas.PerfisPodeCarregarDados.Select(x => x.ToString()))));
        return services;
    }
}
