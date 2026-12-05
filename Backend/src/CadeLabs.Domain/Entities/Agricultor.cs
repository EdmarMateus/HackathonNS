using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

public class Agricultor : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Nif { get; set; } = string.Empty;
    public string? Telefone { get; set; }
}