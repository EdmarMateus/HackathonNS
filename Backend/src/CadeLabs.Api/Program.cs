using CadeLabs.Api.Extensions;
using CadeLabs.Application;
using CadeLabs.Infrastructure;
using System.Diagnostics;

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
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.OperationFilter<RespostaRealSwaggerFilter>());
var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.UseCors("DesenvolvimentoLocal");

app.Use(async (context, next) =>
{
    var timer = Stopwatch.StartNew();
    try
    {
        await next(context);
    }
    finally
    {
        timer.Stop();
        app.Logger.LogInformation("{Method} {Path} responded {StatusCode} in {ElapsedMilliseconds} ms; CorrelationId: {CorrelationId}",
            context.Request.Method, context.Request.Path, context.Response.StatusCode, timer.ElapsedMilliseconds,
            context.TraceIdentifier);
    }
});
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
