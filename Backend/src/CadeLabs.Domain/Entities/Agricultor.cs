namespace CadeLabs.Domain.Entities;

public sealed class Agricultor
{
    private Agricultor() { }

    internal Agricultor(Guid id, string nome, string telefone, string? email, DateTimeOffset criadoEm)
    {
        Id = id;
        Nome = nome;
        Telefone = telefone;
        Email = email;
        CriadoEm = criadoEm;
    }

    public Guid Id { get; internal set; }
    public string Nome { get; internal set; } = null!;
    public string Telefone { get; internal set; } = null!;
    public string? Email { get; internal set; }
    public DateTimeOffset CriadoEm { get; internal set; }
}
