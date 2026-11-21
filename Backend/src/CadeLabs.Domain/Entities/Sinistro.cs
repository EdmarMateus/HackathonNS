using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Sinistro
{
    private Sinistro() { }

    public Guid Id { get; internal set; }
    public Guid ApoliceId { get; internal set; }
    public TipoRiscoEnum TipoRisco { get; internal set; }
    public EstadoSinistroEnum Estado { get; internal set; }
    public NivelSeveridadeEnum NivelSeveridade { get; internal set; }
    public DateTimeOffset InicioPeriodo { get; internal set; }
    public DateTimeOffset FimPeriodo { get; internal set; }
    public decimal? ValorIndemnizacaoAoa { get; internal set; }
    public DateTimeOffset RegistadoEm { get; internal set; }
}
