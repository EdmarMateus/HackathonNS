using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Campanha
{
    private Campanha() { }

    public static Campanha Criar(Guid id, Guid parcelaId, Guid produtoId, string nome, string cultura,
        string sistemaProducao, DateOnly dataPlantio, DateOnly dataInicio, DateOnly dataFim,
        EstadoCampanhaEnum estado, DateTimeOffset criadaEm) => new()
        {
            Id = id,
            ParcelaId = parcelaId,
            ProdutoId = produtoId,
            Nome = nome,
            Cultura = cultura,
            SistemaProducao = sistemaProducao,
            DataPlantio = dataPlantio,
            DataInicio = dataInicio,
            DataFim = dataFim,
            Estado = estado,
            CriadaEm = criadaEm
        };

    public void Actualizar(string nome, string cultura, string sistemaProducao, DateOnly dataPlantio, DateOnly dataInicio, DateOnly dataFim)
    { Nome = nome; Cultura = cultura; SistemaProducao = sistemaProducao; DataPlantio = dataPlantio; DataInicio = dataInicio; DataFim = dataFim; }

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
