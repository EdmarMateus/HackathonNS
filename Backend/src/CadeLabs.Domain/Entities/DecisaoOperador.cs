namespace CadeLabs.Domain.Entities;

public sealed class DecisaoOperador
{
    private DecisaoOperador() { }

    public static DecisaoOperador Criar(Guid id, Guid sinistroId, Guid utilizadorId,
        string accao, string motivo, DateTimeOffset registadaEm) => new()
        {
            Id = id,
            SinistroId = sinistroId,
            UtilizadorId = utilizadorId,
            Accao = accao,
            Motivo = motivo,
            RegistadaEm = registadaEm
        };

    public Guid Id { get; internal set; }
    public Guid SinistroId { get; internal set; }
    public Guid UtilizadorId { get; internal set; }
    public string Accao { get; internal set; } = null!;
    public string Motivo { get; internal set; } = null!;
    public DateTimeOffset RegistadaEm { get; internal set; }
}
