using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAgricultorService, AgricultorService>();
        services.AddScoped<IFazendaService, FazendaService>();
        services.AddScoped<IParcelaService, ParcelaService>();
        services.AddScoped<IElegibilidadeService, ElegibilidadeService>();
        services.AddScoped<IProdutoService, ProdutoService>();
        services.AddScoped<IEstacaoService, EstacaoService>();
        services.AddScoped<ICotacaoService, CotacaoService>();
        services.AddScoped<IApoliceService, ApoliceService>();
        services.AddScoped<INotificacaoService, NotificacaoService>();
        services.AddScoped<IMotorParametricoService, MotorParametricoService>();
        services.AddScoped<IAuditoriaService, AuditoriaService>();
        services.AddScoped<ICasoRegisto, CasoRegisto>();
        services.AddScoped<IIndemnizacaoService, IndemnizacaoService>();
        services.AddScoped<ICasoService, CasoService>();
        services.AddScoped<IEventoProcessor, EventoProcessor>();
        services.AddScoped<IExplicacaoService, ExplicacaoService>();
        services.AddScoped<IPainelService, PainelService>();
        services.AddScoped<IDemoService, DemoService>();
        return services;
    }
}