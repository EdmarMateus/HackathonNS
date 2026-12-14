using System.Text.Json;
using CadeLabs.Application.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Seguranca;

/// <summary>401 (sem token ou token inválido) e 403 (perfil errado) em ProblemDetails, com código estável e sem detalhes internos.</summary>
public class RespostaAutorizacao : IAuthorizationMiddlewareResultHandler
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly AuthorizationMiddlewareResultHandler _padrao = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult resultado)
    {
        if (resultado.Challenged)
        {
            context.Response.Headers.WWWAuthenticate = "Bearer";
            await EscreverAsync(context, 401, "Não autenticado", "Envie um token válido no cabeçalho Authorization: Bearer.", "NAO_AUTENTICADO");
            return;
        }
        if (resultado.Forbidden)
        {
            var perfis = resultado.AuthorizationFailure?.FailedRequirements.OfType<ClaimsAuthorizationRequirement>()
                .Where(r => r.ClaimType == PerfisAcesso.ClaimPerfil)
                .SelectMany(r => r.AllowedValues ?? []).Distinct().ToList() ?? [];
            var detalhe = perfis.Count > 0
                ? $"Esta operação exige um destes perfis: {string.Join(", ", perfis)}."
                : "Sem permissão para esta operação.";
            await EscreverAsync(context, 403, "Sem permissão", detalhe, "SEM_PERMISSAO");
            return;
        }
        await _padrao.HandleAsync(next, context, policy, resultado);
    }

    private static Task EscreverAsync(HttpContext context, int status, string titulo, string detalhe, string codigo)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json; charset=utf-8";
        var p = new ProblemDetails { Status = status, Title = titulo, Detail = detalhe };
        p.Extensions["codigo"] = codigo;
        return context.Response.WriteAsync(JsonSerializer.Serialize(p, Json));
    }
}
