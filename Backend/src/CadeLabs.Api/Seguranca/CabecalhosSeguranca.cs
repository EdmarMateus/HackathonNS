namespace CadeLabs.Api.Seguranca;

/// <summary>
/// Cabeçalhos de segurança em todas as respostas (X-Content-Type-Options, Referrer-Policy, frame-ancestors) e cache:
/// - /api/v1/auth: sempre no-store (tokens, perfil);
/// - pedidos autenticados: no-store, ou "private" acrescentado quando o endpoint já define a sua cache (ETag);
/// - o resto (catálogos públicos, saúde) fica como o endpoint o deixar.
/// </summary>
public class CabecalhosSegurancaMiddleware(RequestDelegate next)
{
    public const string PrefixoAuth = "/api/v1/auth";

    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var h = context.Response.Headers;
            h.XContentTypeOptions = "nosniff";
            h["Referrer-Policy"] = "no-referrer";
            h.XFrameOptions = "DENY";
            // A API só devolve JSON; o Swagger UI (só em desenvolvimento) precisa de scripts e estilos próprios.
            if (!context.Request.Path.StartsWithSegments("/swagger"))
                h.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";

            if (context.Request.Path.StartsWithSegments(PrefixoAuth, StringComparison.OrdinalIgnoreCase))
                SemCache(h);
            else if (context.User.Identity?.IsAuthenticated == true)
            {
                var actual = h.CacheControl.ToString();
                if (actual.Length == 0) SemCache(h);
                else if (!actual.Contains("private", StringComparison.OrdinalIgnoreCase) && !actual.Contains("no-store", StringComparison.OrdinalIgnoreCase))
                    h.CacheControl = "private, " + actual;
            }
            return Task.CompletedTask;
        });
        return next(context);
    }

    private static void SemCache(IHeaderDictionary h)
    {
        h.CacheControl = "no-store";
        h.Pragma = "no-cache";
    }
}

/// <summary>
/// Origens do CORS (Cors:AllowedOrigins). Fora de Development/Testing, as origens de localhost e 127.0.0.1 são retiradas
/// mesmo que estejam na configuração, e só se aceitam origens https.
/// </summary>
public static class OrigensCors
{
    public static string[] Filtrar(IEnumerable<string> configuradas, bool desenvolvimento) =>
        configuradas
            .Select(o => o.Trim().TrimEnd('/'))
            .Where(o => Uri.TryCreate(o, UriKind.Absolute, out var u)
                        && (desenvolvimento || (u.Scheme == Uri.UriSchemeHttps && !Local(u))))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static bool Local(Uri u) =>
        u.IsLoopback || u.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || u.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase);
}
