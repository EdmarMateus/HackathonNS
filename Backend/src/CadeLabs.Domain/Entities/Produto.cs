using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Produto
{
    private Produto() { }

    public Guid Id { get; internal set; }
    public string Codigo { get; internal set; } = null!;
    public string Nome { get; internal set; } = null!;
    public string Descricao { get; internal set; } = null!;
    public TipoRiscoEnum TipoRisco { get; internal set; }
    public EstadoProdutoEnum Estado { get; internal set; }
    public string RegrasJson { get; internal set; } = null!;
    public int VersaoRegras { get; internal set; }
    public string ComponentesPremioJson { get; internal set; } = null!;
    public string FornecedorPrincipal { get; internal set; } = null!;
    public string FornecedorConfirmacao { get; internal set; } = null!;
    public string RegiaoJson { get; internal set; } = null!;
    public decimal CapitalMinimoAoa { get; internal set; }
    public decimal CapitalMaximoAoa { get; internal set; }
    public string TextoCondicoes { get; internal set; } = null!;
    public DateTimeOffset CriadoEm { get; internal set; }
}
