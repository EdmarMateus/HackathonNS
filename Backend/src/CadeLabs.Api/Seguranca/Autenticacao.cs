using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.RateLimiting;
using CadeLabs.Api.Middlewares;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CadeLabs.Api.Seguranca;

/// <summary>O cabeçalho X-Demo-Perfil só existe em Development e Testing. Em produção (ou outro ambiente) fica desligado.</summary>
public static class ModoDemo
{
    public const string AmbienteTestes = "Testing";

    public static bool Permitido(IHostEnvironment ambiente) => Permitido(ambiente.EnvironmentName);

    public static bool Permitido(string ambiente) =>
        string.Equals(ambiente, Environments.Development, StringComparison.OrdinalIgnoreCase)
        || string.Equals(ambiente, AmbienteTestes, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Constrói a identidade com as mesmas claims do token (sub, perfil, agricultorId, name).</summary>
public static class Identidades
{
    public static ClaimsIdentity Criar(string sub, PerfilUtilizador perfil, string? nome, Guid? agricultorId, string esquema)
    {
        var claims = new List<Claim>
        {
            new(PerfisAcesso.ClaimSub, sub),
            new(PerfisAcesso.ClaimPerfil, perfil.ToString()),
            new(PerfisAcesso.ClaimNome, nome ?? perfil.ToString())
        };
        if (agricultorId is { } a) claims.Add(new Claim(PerfisAcesso.ClaimAgricultorId, a.ToString()));
        return new ClaimsIdentity(claims, esquema, PerfisAcesso.ClaimNome, PerfisAcesso.ClaimPerfil);
    }
}

/// <summary>
/// Desenvolvimento e testes: X-Demo-Perfil (Cliente|Gestor|Operador|Inspector; aceita Agricultor e FuncionarioNossa),
/// X-Demo-Utilizador e X-Demo-AgricultorId passam a claims, sem token. Nunca registado em produção.
/// </summary>
public class DemoAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Esquema = "Demo";
    public const string CabecalhoPerfil = "X-Demo-Perfil";
    public const string CabecalhoUtilizador = "X-Demo-Utilizador";
    public const string CabecalhoAgricultorId = "X-Demo-AgricultorId";
    private const int MaxNome = 100;

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(CabecalhoPerfil, out var valor))
            return Task.FromResult(AuthenticateResult.NoResult());
        if (PerfisAcesso.Interpretar(valor.ToString()) is not { } perfil)
            return Task.FromResult(AuthenticateResult.Fail("X-Demo-Perfil desconhecido."));
        Guid? agricultorId = Guid.TryParse(Request.Headers[CabecalhoAgricultorId].ToString(), out var a) ? a : null;
        var nome = Limpar(Request.Headers[CabecalhoUtilizador].ToString());
        var identidade = Identidades.Criar($"demo:{perfil}", perfil, nome, agricultorId, Esquema);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidade), Esquema)));
    }

    private static string? Limpar(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        try { valor = Uri.UnescapeDataString(valor); } catch (UriFormatException) { /* fica como veio */ }
        var limpo = new string(valor.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (limpo.Length == 0) return null;
        return limpo.Length > MaxNome ? limpo[..MaxNome] : limpo;
    }
}

/// <summary>Assina os access tokens (HS256) com a chave actual. Claims: sub, perfil, agricultorId, name, jti, iss, aud, exp.</summary>
public class EmissorTokensJwt(ChaveAssinaturaJwt chave, OpcoesAutenticacao opcoes, IClock clock) : IEmissorTokens
{
    public TokenAcessoEmitido EmitirAcesso(string sub, PerfilUtilizador perfil, string nome, Guid? agricultorId,
        Guid? sessaoId = null, Guid? familiaId = null)
    {
        var assinatura = chave.Chave ?? throw new InvalidOperationException("Chave de assinatura ainda não inicializada.");
        var agora = clock.AgoraUtc;
        var expira = agora.AddMinutes(Math.Max(1, opcoes.MinutosValidade));
        var identidade = Identidades.Criar(sub, perfil, nome, agricultorId, "local");
        identidade.AddClaim(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")));
        if (sessaoId is { } sid) identidade.AddClaim(new Claim(PerfisAcesso.ClaimSessao, sid.ToString()));
        if (familiaId is { } fam) identidade.AddClaim(new Claim(PerfisAcesso.ClaimFamilia, fam.ToString()));
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = identidade,
            Issuer = opcoes.Emissor,
            Audience = opcoes.Audiencia,
            IssuedAt = agora,
            NotBefore = agora,
            Expires = expira,
            SigningCredentials = new SigningCredentials(assinatura, SecurityAlgorithms.HmacSha256)
        });
        return new TokenAcessoEmitido(token, expira);
    }
}

/// <summary>Lê a matriz de Politicas.cs (só leitura).</summary>
public class MatrizPermissoes : IMatrizPermissoes
{
    public IReadOnlyList<string> Para(PerfilUtilizador perfil) =>
        Politicas.Matriz.Where(m => m.Value.Contains(perfil)).Select(m => m.Key).OrderBy(x => x).ToList();
}

/// <summary>
/// Emissor local do P13 (token para qualquer perfil, sem conta). Só existe enquanto Autenticacao:Demo:Activo estiver ligado;
/// fora de Development/Testing exige ainda Autenticacao:EmissorLocal:Senha.
/// </summary>
public class AutenticacaoLocalProvider(IEmissorTokens emissor, OpcoesAutenticacao opcoes, OpcoesContas contas, IHostEnvironment ambiente)
    : IAutenticacaoProvider
{
    public Task<TokenResponse> EmitirAsync(PedidoTokenRequest pedido, CancellationToken ct)
    {
        if (!Activo(opcoes, contas, ambiente))
            throw new AccaoNaoPermitidaException("O emissor local de tokens está desligado neste ambiente.");
        if (!string.IsNullOrEmpty(opcoes.EmissorLocal.Senha) && !SenhaCerta(pedido.Senha, opcoes.EmissorLocal.Senha))
            throw new AccaoNaoPermitidaException("Credenciais inválidas.");
        ValidacaoPedidoToken.Validar(pedido);
        var nome = pedido.Utilizador.Trim();
        var token = emissor.EmitirAcesso($"local:{nome}", pedido.Perfil, nome, pedido.AgricultorId);
        return Task.FromResult(new TokenResponse(token.Token, "Bearer", token.ExpiraEm, pedido.Perfil));
    }

    public static bool Activo(OpcoesAutenticacao opcoes, OpcoesContas contas, IHostEnvironment ambiente) =>
        contas.Demo.Activo && (ModoDemo.Permitido(ambiente) || !string.IsNullOrEmpty(opcoes.EmissorLocal.Senha));

    private static bool SenhaCerta(string? dada, string esperada) =>
        dada is not null && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(dada)), SHA256.HashData(Encoding.UTF8.GetBytes(esperada)));
}

public static class SegurancaExtensions
{
    public const string EsquemaAuto = "Auto";

    public static IServiceCollection AddSegurancaApi(this IServiceCollection services, IConfiguration configuracao, IHostEnvironment ambiente,
        bool arranqueEmSegundoPlano = false)
    {
        var opcoes = configuracao.GetSection("Autenticacao").Get<OpcoesAutenticacao>() ?? new();
        services.AddSingleton(opcoes);
        services.AddSingleton(configuracao.GetSection("Autenticacao").Get<OpcoesContas>() ?? new());
        services.AddSingleton<ChaveAssinaturaJwt>();
        services.AddSingleton<InicializadorChaveAssinatura>();
        services.AddSingleton<SemeadorContas>();
        // Em segundo plano, a chave e as contas vêm depois das migrações (ArranqueEmSegundoPlano), já com a porta aberta.
        if (!arranqueEmSegundoPlano)
            services.AddHostedService(sp => sp.GetRequiredService<InicializadorChaveAssinatura>());
        services.AddHostedService<RecargaChavesAssinatura>();
        if (!arranqueEmSegundoPlano)
            services.AddHostedService(sp => sp.GetRequiredService<SemeadorContas>());   // depois da chave
        services.AddSingleton<IEmissorTokens, EmissorTokensJwt>();
        services.AddSingleton<IMatrizPermissoes, MatrizPermissoes>();
        services.AddScoped<IAutenticacaoProvider, AutenticacaoLocalProvider>();
        services.AddScoped<RotacaoChaveAssinatura>();
        services.AddHttpContextAccessor();
        services.AddScoped<IContextoPedido, ContextoPedido>();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, RespostaAutorizacao>();

        var demo = ModoDemo.Permitido(ambiente);
        var auth = services.AddAuthentication(EsquemaAuto)
            .AddPolicyScheme(EsquemaAuto, EsquemaAuto, o => o.ForwardDefaultSelector = ctx =>
                demo && ctx.Request.Headers.ContainsKey(DemoAuthenticationHandler.CabecalhoPerfil)
                    ? DemoAuthenticationHandler.Esquema : JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, o =>
            {
                o.MapInboundClaims = false;
                o.RequireHttpsMetadata = !demo;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = opcoes.Emissor,
                    ValidAudience = opcoes.Audiencia,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = PerfisAcesso.ClaimNome,
                    RoleClaimType = PerfisAcesso.ClaimPerfil,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });
        if (demo)
            auth.AddScheme<AuthenticationSchemeOptions, DemoAuthenticationHandler>(DemoAuthenticationHandler.Esquema, null);

        // As chaves só existem depois do arranque e mudam na rotação: resolvem-se em cada validação, pelo kid.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme).Configure<ChaveAssinaturaJwt>((o, chave) =>
        {
            o.TokenValidationParameters.IssuerSigningKeyResolver = (_, _, kid, _) => chave.ParaValidar(kid);
            // Token de uma sessão saída, bloqueada, com palavra-passe alterada ou refresh reutilizado: recusado logo.
            o.Events = new JwtBearerEvents
            {
                OnTokenValidated = async ctx =>
                {
                    if (!Guid.TryParse(ctx.Principal?.FindFirst(PerfisAcesso.ClaimFamilia)?.Value, out var familia))
                        return;
                    var sessoes = ctx.HttpContext.RequestServices.GetRequiredService<ISessaoUtilizadorRepository>();
                    if (await sessoes.FamiliaRevogadaAsync(familia, ctx.HttpContext.RequestAborted))
                        ctx.Fail("Sessão revogada.");
                }
            };
        });

        services.AddAuthorization(o =>
        {
            foreach (var (nome, perfis) in Politicas.Matriz)
                o.AddPolicy(nome, p => p.RequireAuthenticatedUser().RequireClaim(PerfisAcesso.ClaimPerfil, perfis.Select(x => x.ToString())));
            o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        });

        services.AddRateLimiter(o => o.AddPolicy(Politicas.LimitePublico, http =>
            RateLimitPartition.GetFixedWindowLimiter($"publico:{http.Connection.RemoteIpAddress}", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, opcoes.PedidosPublicosPorMinuto), Window = TimeSpan.FromMinutes(1), QueueLimit = 0
            })));
        return services;
    }
}

/// <summary>IP (depois do UseForwardedHeaders), user-agent e CorrelationId do pedido actual.</summary>
public class ContextoPedido(IHttpContextAccessor acessor) : IContextoPedido
{
    public string? Ip => acessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => acessor.HttpContext?.Request.Headers.UserAgent.ToString() is { Length: > 0 } ua ? ua : null;
    public string? CorrelationId => acessor.HttpContext?.TraceIdentifier;
}
