using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace CadeLabs.Api.Extensions;

public sealed class RespostaRealSwaggerFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.HttpMethod != "POST" ||
            context.ApiDescription.RelativePath?.TrimEnd('/') != "api/v1/agricultores")
            return;

        operation.Responses.Clear();
        operation.Responses.Add("default", new OpenApiResponse
        {
            Description = "Consulte a resposta real devolvida ao executar o pedido."
        });
    }
}
