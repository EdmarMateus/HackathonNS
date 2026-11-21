namespace CadeLabs.Api.Extensions;

public static class ApiRegistration
{
    public static IMvcBuilder AddApiControllers(this IServiceCollection services) =>
        services.AddControllers().AddJsonOptions(options =>
            options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()))
        .ConfigureApiBehaviorOptions(options =>
            options.InvalidModelStateResponseFactory = context =>
            {
                var problem = new Microsoft.AspNetCore.Mvc.ValidationProblemDetails(context.ModelState)
                {
                    Status = 400,
                    Title = "Parâmetros inválidos"
                };
                problem.Extensions["correlationId"] = context.HttpContext.TraceIdentifier;
                return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(problem);
            });
}
