using CadeLabs.Application.Interfaces;

namespace CadeLabs.Infrastructure.Persistence;

public class GeradorReferencias(AppDbContext context) : IGeradorReferencias
{
    public Task<long> ProximoAsync(string tipo, int ano, long piso, CancellationToken ct) =>
        ReferenciasLegiveis.ProximoAsync(context, context.Contadores, tipo, ano, piso, ct);
}
