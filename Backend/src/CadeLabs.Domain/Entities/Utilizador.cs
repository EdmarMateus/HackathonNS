using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Utilizador
{
    private Utilizador() { }

    public static Utilizador Criar(Guid id, Guid? agricultorId, string nome, string email, string hashSenha,
        PerfilUtilizadorEnum perfil, DateTimeOffset criadoEm) => new()
        {
            Id = id,
            AgricultorId = agricultorId,
            Nome = nome,
            Email = email,
            HashSenha = hashSenha,
            Perfil = perfil,
            Activo = true,
            CriadoEm = criadoEm
        };

    public Guid Id { get; internal set; }
    public Guid? AgricultorId { get; internal set; }
    public string Nome { get; internal set; } = null!;
    public string Email { get; internal set; } = null!;
    public string HashSenha { get; internal set; } = null!;
    public PerfilUtilizadorEnum Perfil { get; internal set; }
    public bool Activo { get; internal set; }
    public DateTimeOffset CriadoEm { get; internal set; }
}
