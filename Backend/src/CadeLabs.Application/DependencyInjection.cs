using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAgricultorService, AgricultorService>();
        return services;
    }
}
