using CadeLabs.Application.Interfaces;
using CadeLabs.Infrastructure.Data;
using CadeLabs.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace CadeLabs.Infrastructure;

public sealed class BaseDadosNaoConfiguradaException : InvalidOperationException
{
    public BaseDadosNaoConfiguradaException()
        : base("Configure ConnectionStrings__DefaultConnection antes de executar operações que usam a base de dados.") { }
}

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            var useInMemoryDemo = configuration.GetValue<bool>("Demo:UseInMemoryDatabase");
            if (!string.IsNullOrWhiteSpace(connectionString)) options.UseNpgsql(connectionString);
            else if (useInMemoryDemo) options.UseInMemoryDatabase("cadelabs-demo");
            else throw new BaseDadosNaoConfiguradaException();
        });
        services.AddScoped<IAgricultorRepository, AgricultorRepository>();
        return services;
    }
}
