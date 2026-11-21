using System.ComponentModel.DataAnnotations;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Domain.Services;

public sealed class AgricultorDomainService
{
    public Agricultor Criar(string nome, string telefone, string? email)
    {
        var dados = Validar(nome, telefone, email);
        var agora = DateTimeOffset.UtcNow;
        var criadoEm = new DateTimeOffset(agora.Ticks - agora.Ticks % 10, TimeSpan.Zero);
        return new Agricultor(Guid.NewGuid(), dados.Nome, dados.Telefone, dados.Email, criadoEm);
    }

    public void Actualizar(Agricultor agricultor, string nome, string telefone, string? email)
    {
        ArgumentNullException.ThrowIfNull(agricultor);
        var dados = Validar(nome, telefone, email);
        agricultor.Nome = dados.Nome;
        agricultor.Telefone = dados.Telefone;
        agricultor.Email = dados.Email;
    }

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
