using System.ComponentModel.DataAnnotations;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Domain.Entities;

public sealed class Agricultor
{
    private Agricultor() { }

    public Agricultor(string nomeCompleto, string telefone, string? email)
    {
        if (string.IsNullOrWhiteSpace(nomeCompleto) || nomeCompleto.Trim().Length is < 2 or > 200 || nomeCompleto.Any(char.IsControl))
            throw new ViolacaoDeInvarianteException("Nome deve ter entre 2 e 200 caracteres.");

        var telefoneNormalizado = telefone?.Trim() ?? "";
        if (telefoneNormalizado.Length is < 7 or > 32 || telefoneNormalizado.Count(char.IsAsciiDigit) is < 7 or > 15 ||
            telefoneNormalizado.Any(c => !char.IsAsciiDigit(c) && !"+ ()-".Contains(c)) || telefoneNormalizado.Count(c => c == '+') > 1 ||
            (telefoneNormalizado.Contains('+') && !telefoneNormalizado.StartsWith('+')))
            throw new ViolacaoDeInvarianteException("Telefone inválido.");

        var emailNormalizado = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        if (emailNormalizado is not null && (emailNormalizado.Length > 254 || !new EmailAddressAttribute().IsValid(emailNormalizado) || emailNormalizado.Any(char.IsControl)))
            throw new ViolacaoDeInvarianteException("Email inválido.");

        Id = Guid.NewGuid();
        NomeCompleto = nomeCompleto.Trim();
        Telefone = telefoneNormalizado;
        Email = emailNormalizado;
        var agora = DateTimeOffset.UtcNow;
        CriadoEm = new DateTimeOffset(agora.Ticks - agora.Ticks % 10, TimeSpan.Zero);
    }

    public Guid Id { get; private set; }
    public string NomeCompleto { get; private set; } = null!;
    public string Telefone { get; private set; } = null!;
    public string? Email { get; private set; }
    public DateTimeOffset CriadoEm { get; private set; }
}
