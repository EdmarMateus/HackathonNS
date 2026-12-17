using CadeLabs.Application.Configuracao;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace CadeLabs.Api.Importacao;

/// <summary>
/// Endpoint de entrada em massa (importação por ficheiro, F1): só responde com Importacao:EmMassaActiva=true. Com false (por omissão)
/// responde 410 IMPORTACAO_EM_MASSA_DESACTIVADA, depois da autenticação e da autorização (401 e 403 mantêm-se) e antes de ler o corpo.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ImportacaoEmMassaAttribute : Attribute, IAsyncResourceFilter
{
    public const string Codigo = "IMPORTACAO_EM_MASSA_DESACTIVADA";

    public Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var opcoes = context.HttpContext.RequestServices.GetRequiredService<OpcoesImportacao>();
        if (!opcoes.EmMassaActiva)
            throw new RecursoDesactivadoException(Codigo,
                "A importação em massa está desactivada: envie um ficheiro de cada vez em POST /api/v1/ficheiros-dados.");
        return next();
    }
}

/// <summary>Tira do Swagger (e do docs/openapi.json) os endpoints de entrada em massa quando estão desligados.</summary>
public sealed class ImportacaoEmMassaDocumentFilter(OpcoesImportacao opcoes) : IDocumentFilter
{
    public void Apply(OpenApiDocument doc, DocumentFilterContext context)
    {
        if (opcoes.EmMassaActiva) return;
        foreach (var api in context.ApiDescriptions)
        {
            if (!api.ActionDescriptor.EndpointMetadata.OfType<ImportacaoEmMassaAttribute>().Any()) continue;
            var caminho = "/" + api.RelativePath!.Split('?')[0];
            if (!doc.Paths.TryGetValue(caminho, out var item)) continue;
            if (Enum.TryParse<OperationType>(api.HttpMethod, true, out var op)) item.Operations.Remove(op);
            if (item.Operations.Count == 0) doc.Paths.Remove(caminho);
        }
    }
}
