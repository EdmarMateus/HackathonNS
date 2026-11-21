using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Pagamento
{
    private Pagamento() { }

    public static Pagamento Criar(Guid id, Guid apoliceId, Guid? sinistroId, TipoPagamentoEnum tipo,
        EstadoPagamentoEnum estado, string chaveIdempotencia, decimal valorAoa,
        string? referenciaFornecedor, DateTimeOffset criadoEm, DateTimeOffset? pagoEm) => new()
        {
            Id = id,
            ApoliceId = apoliceId,
            SinistroId = sinistroId,
            Tipo = tipo,
            Estado = estado,
            ChaveIdempotencia = chaveIdempotencia,
            ValorAoa = valorAoa,
            ReferenciaFornecedor = referenciaFornecedor,
            CriadoEm = criadoEm,
            PagoEm = pagoEm
        };

    public void ConfirmarPagamento(string referencia, DateTimeOffset quando)
    { Estado = EstadoPagamentoEnum.Pago; ReferenciaFornecedor = referencia; PagoEm = quando; }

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
