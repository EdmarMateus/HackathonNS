using CadeLabs.Api.Extensions;
using CadeLabs.Application;
using CadeLabs.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiControllers();
builder.Services.AddCors(options => options.AddPolicy("DesenvolvimentoLocal", policy =>
    policy.SetIsOriginAllowed(origem => Uri.TryCreate(origem, UriKind.Absolute, out var uri) &&
        (uri.Host == "localhost" || uri.Host == "127.0.0.1" || uri.Host == "::1"))
        .AllowAnyHeader()
        .AllowAnyMethod()));
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier);
builder.Logging.AddJsonConsole();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.UseCors("DesenvolvimentoLocal");

app.UseApiErrors();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapFoundationHealth();
app.MapControllers();
app.Run();

public partial class Program { }
