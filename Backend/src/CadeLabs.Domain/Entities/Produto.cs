using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Produto
{
    private Produto() { }

    public Guid Id { get; internal set; }
    public string Codigo { get; internal set; } = null!;
    public string Nome { get; internal set; } = null!;
    public TipoRiscoEnum TipoRisco { get; internal set; }
    public bool Activo { get; internal set; }
    public DateTimeOffset CriadoEm { get; internal set; }
}
