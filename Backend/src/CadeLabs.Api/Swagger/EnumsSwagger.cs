using System.ComponentModel;
using System.Reflection;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace CadeLabs.Api.Swagger;

/// <summary>
/// Enums no Swagger: valores em texto (como o JsonStringEnumConverter os serializa) e, com o rótulo
/// [Description] de cada valor, na descrição do esquema e em "x-enum-descriptions".
/// </summary>
public sealed class EnumSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        var tipo = Nullable.GetUnderlyingType(context.Type) ?? context.Type;
        // Só no esquema do enum (components/schemas); as propriedades referenciam-no por allOf, sem repetir a lista.
        if (!tipo.IsEnum || schema.AllOf.Count > 0 || schema.Reference is not null) return;

        var nomes = Enum.GetNames(tipo);
        var rotulos = nomes.Select(n => tipo.GetField(n)!.GetCustomAttribute<DescriptionAttribute>()?.Description ?? n).ToArray();

        schema.Type = "string";
        schema.Format = null;
        schema.Enum = nomes.Select(n => (IOpenApiAny)new OpenApiString(n)).ToList();

        schema.Extensions["x-enum-varnames"] = Lista(nomes);
        schema.Extensions["x-enum-descriptions"] = Lista(rotulos);

        if (nomes.Zip(rotulos).Any(p => p.First != p.Second))
            schema.Description = string.Join(" · ", nomes.Zip(rotulos, (n, r) => n == r ? n : $"{n} = {r}"));
    }

    private static OpenApiArray Lista(IEnumerable<string> valores)
    {
        var a = new OpenApiArray();
        a.AddRange(valores.Select(v => (IOpenApiAny)new OpenApiString(v)));
        return a;
    }
}

/// <summary>
/// Publica em components/schemas todos os enums do domínio, mesmo os que ainda nenhum endpoint usa
/// (ex.: MetodoCalibracao, EstadoCalibracao), para o front ter a lista completa de valores.
/// </summary>
public sealed class EnumsDoDominioDocumentFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument doc, DocumentFilterContext context)
    {
        var enums = typeof(CadeLabs.Domain.Enums.PapelFonte).Assembly.GetExportedTypes().Where(t => t.IsEnum);
        foreach (var e in enums.OrderBy(t => t.Name))
            if (!context.SchemaRepository.Schemas.ContainsKey(e.Name))
                context.SchemaGenerator.GenerateSchema(e, context.SchemaRepository);
    }
}
