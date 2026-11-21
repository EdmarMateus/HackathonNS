using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Pagamento
{
    private Pagamento() { }

    public Guid Id { get; internal set; }
    public Guid ApoliceId { get; internal set; }
    public Guid? SinistroId { get; internal set; }
    public TipoPagamentoEnum Tipo { get; internal set; }
    public EstadoPagamentoEnum Estado { get; internal set; }
    public string ChaveIdempotencia { get; internal set; } = null!;
    public decimal ValorAoa { get; internal set; }
    public string? ReferenciaFornecedor { get; internal set; }
    public DateTimeOffset CriadoEm { get; internal set; }
    public DateTimeOffset? PagoEm { get; internal set; }
}
