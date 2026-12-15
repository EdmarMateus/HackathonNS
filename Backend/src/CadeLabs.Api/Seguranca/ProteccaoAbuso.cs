using System.Net;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Caching.Memory;

namespace CadeLabs.Api.Seguranca;

/// <summary>
/// Proxy reverso (secção "ProxyReverso"). Atrás da Render o IP do cliente vem em X-Forwarded-For; sem isto o limite por IP
/// vê sempre o IP do proxy e bloqueia toda a gente ao mesmo tempo.
/// </summary>
public class OpcoesProxyReverso
{
    public bool Activo { get; set; } = true;
    /// <summary>Quantos proxies à frente da API (a Render põe um). Só se lê esse número de entradas, da direita.</summary>
    public int Saltos { get; set; } = 1;
    /// <summary>IPs ou redes (CIDR) dos proxies. Vazio = confia no salto imediato (a Render não publica os IPs do proxy).</summary>
    public string[] ProxiesConhecidos { get; set; } = [];
}

/// <summary>
/// Contadores em memória do processo (expiram sozinhos). Os bloqueios comparam-se com o IClock e a entrada da cache dura
/// o tempo que falta segundo o mesmo relógio (nunca pela hora do sistema, que pode não coincidir).
/// </summary>
public class ContadoresTentativasMemoria(IMemoryCache cache, IClock clock) : IContadoresTentativas
{
    private sealed class Contador { public int Total; }

    public int Incrementar(string chave, TimeSpan validade)
    {
        var c = cache.GetOrCreate("cnt:" + chave, e => { e.AbsoluteExpirationRelativeToNow = validade; return new Contador(); })!;
        return Interlocked.Increment(ref c.Total);
    }

    public DateTime? Bloqueio(string chave) => cache.TryGetValue("blq:" + chave, out DateTime ate) && ate > clock.AgoraUtc ? ate : null;

    public void Bloquear(string chave, DateTime ate)
    {
        var falta = ate - clock.AgoraUtc;
        if (falta <= TimeSpan.Zero) return;
        cache.Set("blq:" + chave, ate, falta);
    }
}

public static class ProteccaoAbusoExtensions
{
    public static IServiceCollection AddProteccaoAbuso(this IServiceCollection services, IConfiguration configuracao)
    {
        services.AddMemoryCache();
        services.AddSingleton(configuracao.GetSection("Autenticacao:Proteccao").Get<OpcoesProteccaoEntrada>() ?? new());
        services.AddSingleton<IContadoresTentativas, ContadoresTentativasMemoria>();
        // O IContaService passa a ser o decorador; o ContaService fica por baixo.
        services.AddScoped<ContaService>();
        services.AddScoped<IContaService, ContaServiceComProteccao>();

        var proxy = configuracao.GetSection("ProxyReverso").Get<OpcoesProxyReverso>() ?? new();
        services.AddSingleton(proxy);
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.ForwardLimit = Math.Max(1, proxy.Saltos);
            o.KnownNetworks.Clear();
            o.KnownProxies.Clear();
            foreach (var p in proxy.ProxiesConhecidos)
            {
                if (p.Contains('/'))
                {
                    var partes = p.Split('/');
                    o.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(IPAddress.Parse(partes[0]), int.Parse(partes[1])));
                }
                else
                    o.KnownProxies.Add(IPAddress.Parse(p));
            }
        });
        return services;
    }

    /// <summary>Primeiro middleware do pipeline: o IP e o esquema reais valem para HTTPS, limitação de pedidos e sessões.</summary>
    public static IApplicationBuilder UseProxyReverso(this WebApplication app)
    {
        if (app.Services.GetRequiredService<OpcoesProxyReverso>().Activo)
            app.UseForwardedHeaders();
        return app;
    }
}
