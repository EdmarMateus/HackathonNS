namespace CadeLabs.Domain.Entities;

public sealed class Parcela
{
    private Parcela() { }

    public Guid Id { get; internal set; }
    public Guid AgricultorId { get; internal set; }
    public string Nome { get; internal set; } = null!;
    public decimal AreaHectares { get; internal set; }
    public decimal Latitude { get; internal set; }
    public decimal Longitude { get; internal set; }
    public DateTimeOffset CriadaEm { get; internal set; }
}
