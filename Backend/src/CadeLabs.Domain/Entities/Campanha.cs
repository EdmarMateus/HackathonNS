using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Campanha
{
    private Campanha() { }

    public Guid Id { get; internal set; }
    public Guid ParcelaId { get; internal set; }
    public Guid ProdutoId { get; internal set; }
    public string Nome { get; internal set; } = null!;
    public string Cultura { get; internal set; } = null!;
    public string SistemaProducao { get; internal set; } = null!;
    public DateOnly DataPlantio { get; internal set; }
    public DateOnly DataInicio { get; internal set; }
    public DateOnly DataFim { get; internal set; }
    public EstadoCampanhaEnum Estado { get; internal set; }
    public DateTimeOffset CriadaEm { get; internal set; }
}
