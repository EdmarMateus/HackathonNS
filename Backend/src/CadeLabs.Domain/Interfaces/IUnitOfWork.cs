namespace CadeLabs.Domain.Interfaces;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Corre a acção numa transacção (se já houver uma, junta-se a ela).</summary>
    Task ExecutarEmTransacaoAsync(Func<Task> accao, CancellationToken ct = default);
}