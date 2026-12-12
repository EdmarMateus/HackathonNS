namespace CadeLabs.Application.Interfaces;

/// <summary>Garante produto e estações de referência. Idempotente.</summary>
public interface IDadosReferenciaSeeder
{
    Task SeedAsync(CancellationToken ct = default);
}
