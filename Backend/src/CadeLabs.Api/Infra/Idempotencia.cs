using System.Collections.Concurrent;
using System.Security.Cryptography;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CadeLabs.Api.Infra;

/// <summary>
/// Aceita o cabeçalho Idempotency-Key (A6, B5). Sem cabeçalho o pedido corre como sempre. Com ele: a mesma chave e o mesmo corpo
/// devolvem a resposta guardada (cabeçalho Idempotent-Replay: true) sem voltar a executar; outro corpo dá 409 IDEMPOTENCY_CONFLICT.
/// Dois pedidos simultâneos com a mesma chave são serializados neste processo; entre processos decide o índice único da tabela.
/// Só se guardam respostas abaixo de 500 (um erro do servidor pode repetir-se).
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class IdempotenteAttribute() : TypeFilterAttribute(typeof(IdempotenciaFiltro));

public sealed class IdempotenciaFiltro(IIdempotenciaService servico, IActorContext actor) : IAsyncResourceFilter
{
    public const string Cabecalho = "Idempotency-Key";
    public const string CabecalhoRepeticao = "Idempotent-Replay";
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Bloqueios = new();
    private const long CorpoMaximoGuardado = 1_000_000;

    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (!http.Request.Headers.TryGetValue(Cabecalho, out var valor) || string.IsNullOrWhiteSpace(valor))
        {
            await next();
            return;
        }
        var chave = valor.ToString().Trim();
        IdempotenciaService.ValidarChave(chave);
        http.Request.EnableBuffering();
        string hash;
        using (var sha = SHA256.Create())
        {
            hash = Convert.ToHexString(await sha.ComputeHashAsync(http.Request.Body, http.RequestAborted));
            http.Request.Body.Position = 0;
        }
        var ambito = $"{http.Request.Method} {http.Request.Path.Value?.ToLowerInvariant()}|{SeparacaoFuncoes.Identidade(actor)}";
        if (ambito.Length > 400) ambito = ambito[..400];

        var bloqueio = Bloqueios.GetOrAdd($"{ambito}#{chave}", _ => new SemaphoreSlim(1, 1));
        await bloqueio.WaitAsync(http.RequestAborted);
        try
        {
            if (await servico.ProcurarAsync(ambito, chave, hash, http.RequestAborted) is { } guardado)
            {
                http.Response.Headers[CabecalhoRepeticao] = "true";
                context.Result = new ContentResult { StatusCode = guardado.StatusCode, Content = guardado.Corpo ?? "", ContentType = guardado.TipoConteudo };
                return;
            }
            var original = http.Response.Body;
            await using var buffer = new MemoryStream();
            http.Response.Body = buffer;
            try
            {
                var executado = await next(); // o filtro de recurso envolve a acção e a escrita do resultado: a resposta já está no buffer
                if (http.Response.StatusCode < 500 && executado.Exception is null && buffer.Length <= CorpoMaximoGuardado)
                {
                    buffer.Position = 0;
                    var corpo = await new StreamReader(buffer).ReadToEndAsync(http.RequestAborted);
                    await servico.GuardarAsync(ambito, chave, hash, new ResultadoGuardado(http.Response.StatusCode, corpo, http.Response.ContentType),
                        http.RequestAborted);
                }
            }
            finally
            {
                buffer.Position = 0;
                http.Response.Body = original;
                if (buffer.Length > 0) await buffer.CopyToAsync(original, http.RequestAborted);
            }
        }
        finally
        {
            bloqueio.Release();
        }
    }
}
