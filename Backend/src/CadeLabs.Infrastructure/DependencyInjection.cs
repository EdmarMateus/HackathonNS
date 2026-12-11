using CadeLabs.Domain.Interfaces;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Repositories;
using CadeLabs.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = ConnectionStringResolver.Resolve(configuration);

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IAgricultorRepository, AgricultorRepository>();
        services.AddScoped<IFazendaRepository, FazendaRepository>();
        services.AddScoped<IParcelaRepository, ParcelaRepository>();
        services.AddScoped<IProdutoSeguroRepository, ProdutoSeguroRepository>();
        services.AddScoped<IEstacaoMeteorologicaRepository, EstacaoMeteorologicaRepository>();
        services.AddScoped<IApoliceRepository, ApoliceRepository>();
        services.AddScoped<INotificacaoRepository, NotificacaoRepository>();
        services.AddScoped<DadosReferenciaSeeder>();
        return services;
    }
}