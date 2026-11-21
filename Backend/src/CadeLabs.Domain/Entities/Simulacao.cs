using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Simulacao
{
    private Simulacao() { }

    public Guid Id { get; internal set; }
    public Guid AgricultorId { get; internal set; }
    public Guid ParcelaId { get; internal set; }
    public Guid CampanhaId { get; internal set; }
    public Guid ProdutoId { get; internal set; }
    public decimal CapitalAoa { get; internal set; }
    public decimal TaxaPremioPercentual { get; internal set; }
    public decimal PremioAoa { get; internal set; }
    public NivelSeveridadeEnum NivelSeveridade { get; internal set; }
    public string DetalheJson { get; internal set; } = null!;
    public int VersaoRegras { get; internal set; }
    public DateTimeOffset? AceiteEm { get; internal set; }
    public string? VersaoCondicoes { get; internal set; }
    public DateTimeOffset? PremioPagoEm { get; internal set; }
    public string? ReferenciaPagamentoPremio { get; internal set; }
    public DateTimeOffset CriadaEm { get; internal set; }
    public DateTimeOffset? ExpiraEm { get; internal set; }
}
