namespace CadeLabs.Domain.Entities;

public sealed class Parcela
{
    private Parcela() { }

    public static Parcela Criar(Guid id, Guid agricultorId, string nome, decimal areaHectares,
        decimal latitude, decimal longitude, DateTimeOffset criadaEm) => new()
        {
            Id = id,
            AgricultorId = agricultorId,
            Nome = nome,
            AreaHectares = areaHectares,
            Latitude = latitude,
            Longitude = longitude,
            CriadaEm = criadaEm
        };

    public void Actualizar(string nome, decimal areaHectares, decimal latitude, decimal longitude)
    { Nome = nome; AreaHectares = areaHectares; Latitude = latitude; Longitude = longitude; }

    public Guid Id { get; internal set; }
    public Guid AgricultorId { get; internal set; }
    public string Nome { get; internal set; } = null!;
    public decimal AreaHectares { get; internal set; }
    public decimal Latitude { get; internal set; }
    public decimal Longitude { get; internal set; }
    public DateTimeOffset CriadaEm { get; internal set; }
}
