using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Apolice
{
    private Apolice() { }

    public Guid Id { get; internal set; }
    public Guid SimulacaoId { get; internal set; }
    public Guid AgricultorId { get; internal set; }
    public Guid ParcelaId { get; internal set; }
    public Guid CampanhaId { get; internal set; }
    public Guid ProdutoId { get; internal set; }
    public string Numero { get; internal set; } = null!;
    public EstadoApoliceEnum Estado { get; internal set; }
    public DateOnly DataInicio { get; internal set; }
    public DateOnly DataFim { get; internal set; }
    public DateOnly JanelaInicio { get; internal set; }
    public DateOnly JanelaFim { get; internal set; }
    public decimal CapitalAoa { get; internal set; }
    public decimal PremioAoa { get; internal set; }
    public string RegrasSnapshotJson { get; internal set; } = null!;
    public string HashDocumento { get; internal set; } = null!;
    public DateTimeOffset EmitidaEm { get; internal set; }
}
