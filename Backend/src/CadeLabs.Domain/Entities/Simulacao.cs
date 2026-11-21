using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Simulacao
{
    private Simulacao() { }

    public static Simulacao Criar(Guid id, Guid agricultorId, Guid parcelaId, Guid campanhaId, Guid produtoId,
        decimal capitalAoa, decimal taxaPremioPercentual, decimal premioAoa, NivelSeveridadeEnum nivel,
        string detalheJson, int versaoRegras, DateTimeOffset criadaEm, DateTimeOffset expiraEm) => new()
        {
            Id = id,
            AgricultorId = agricultorId,
            ParcelaId = parcelaId,
            CampanhaId = campanhaId,
            ProdutoId = produtoId,
            CapitalAoa = capitalAoa,
            TaxaPremioPercentual = taxaPremioPercentual,
            PremioAoa = premioAoa,
            NivelSeveridade = nivel,
            DetalheJson = detalheJson,
            VersaoRegras = versaoRegras,
            CriadaEm = criadaEm,
            ExpiraEm = expiraEm
        };

    public void Aceitar(string versao, DateTimeOffset agora) { VersaoCondicoes = versao; AceiteEm = agora; }
    public void LiquidarPremio(string referencia, DateTimeOffset agora) { ReferenciaPagamentoPremio = referencia; PremioPagoEm = agora; }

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
