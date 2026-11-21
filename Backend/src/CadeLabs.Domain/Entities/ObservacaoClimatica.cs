namespace CadeLabs.Domain.Entities;

public sealed class ObservacaoClimatica
{
    private ObservacaoClimatica() { }

    public Guid Id { get; internal set; }
    public Guid? ParcelaId { get; internal set; }
    public string Fonte { get; internal set; } = null!;
    public string Indicador { get; internal set; } = null!;
    public decimal Latitude { get; internal set; }
    public decimal Longitude { get; internal set; }
    public DateTimeOffset InicioPeriodo { get; internal set; }
    public DateTimeOffset FimPeriodo { get; internal set; }
    public decimal? Valor { get; internal set; }
    public string Unidade { get; internal set; } = null!;
    public string Qualidade { get; internal set; } = null!;
    public string? ReferenciaOrigem { get; internal set; }
    public DateTimeOffset RecebidaEm { get; internal set; }
}
