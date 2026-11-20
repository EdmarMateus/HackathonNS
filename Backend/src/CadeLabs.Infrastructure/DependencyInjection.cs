using CadeLabs.Application.Interfaces;
using CadeLabs.Infrastructure.Data;
using CadeLabs.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace CadeLabs.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(
            configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Configure ConnectionStrings__DefaultConnection."),
            postgres => postgres.UseNetTopologySuite()));
        services.AddScoped<IAgricultorRepository, AgricultorRepository>();
        return services;
    }
}
