using System.ComponentModel.DataAnnotations;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Domain.Entities;

public sealed class Agricultor
{
    private Agricultor() { }

    public Agricultor(string nome, string telefone, string? email)
    {
        var dados = Validar(nome, telefone, email);

        Id = Guid.NewGuid();
        Nome = dados.Nome;
        Telefone = dados.Telefone;
        Email = dados.Email;
        var agora = DateTimeOffset.UtcNow;
        CriadoEm = new DateTimeOffset(agora.Ticks - agora.Ticks % 10, TimeSpan.Zero);
    }

    public void Actualizar(string nome, string telefone, string? email)
    {
        var dados = Validar(nome, telefone, email);
        Nome = dados.Nome;
        Telefone = dados.Telefone;
        Email = dados.Email;
    }

    public Guid Id { get; private set; }
    public string Nome { get; private set; } = null!;
    public string Telefone { get; private set; } = null!;
    public string? Email { get; private set; }
    public DateTimeOffset CriadoEm { get; private set; }

    private static (string Nome, string Telefone, string? Email) Validar(string nome, string telefone, string? email)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Trim().Length is < 2 or > 200 || nome.Any(char.IsControl))
            throw new ViolacaoDeInvarianteException("Nome deve ter entre 2 e 200 caracteres.");

        var telefoneNormalizado = telefone?.Trim() ?? "";
        if (telefoneNormalizado.Length is < 7 or > 32 || telefoneNormalizado.Count(char.IsAsciiDigit) is < 7 or > 15 ||
            telefoneNormalizado.Any(c => !char.IsAsciiDigit(c) && !"+ ()-".Contains(c)) || telefoneNormalizado.Count(c => c == '+') > 1 ||
            (telefoneNormalizado.Contains('+') && !telefoneNormalizado.StartsWith('+')))
            throw new ViolacaoDeInvarianteException("Telefone inválido.");

        var emailNormalizado = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        if (emailNormalizado is not null && (emailNormalizado.Length > 254 || !new EmailAddressAttribute().IsValid(emailNormalizado) || emailNormalizado.Any(char.IsControl)))
            throw new ViolacaoDeInvarianteException("Email inválido.");

        return (nome.Trim(), telefoneNormalizado, emailNormalizado);
    }
}
