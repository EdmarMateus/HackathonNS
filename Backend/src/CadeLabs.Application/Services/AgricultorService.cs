using System.Net.Mail;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>Telefone e NIF mascarados conforme o perfil (<see cref="MascaraDados"/>).</summary>
public class AgricultorService(IAgricultorRepository repository, IUnitOfWork unitOfWork, IActorContext actor)
    : IAgricultorService
{
    public async Task<AgricultorResponse> CreateAsync(CreateAgricultorRequest request, CancellationToken ct)
    {
        var nome = request.Nome?.Trim();
        var email = request.Email?.Trim().ToLowerInvariant();
        var nif = request.Nif?.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("O nome é obrigatório.");

        if (string.IsNullOrWhiteSpace(email) || !MailAddress.TryCreate(email, out _))
            throw new DomainException("O e-mail é inválido.");

        // TODO: aplicar aqui a regra de formato do NIF (AGT)
        if (string.IsNullOrWhiteSpace(nif) || nif.Length > 20 || !nif.All(char.IsLetterOrDigit))
            throw new DomainException("O NIF é inválido.");

        if (await repository.ExistsByEmailAsync(email, ct))
            throw new DomainException("Já existe um agricultor com este e-mail.");

        if (await repository.ExistsByNifAsync(nif, ct))
            throw new DomainException("Já existe um agricultor com este NIF.");

        var agricultor = new Agricultor
        {
            Nome = nome,
            Email = email,
            Nif = nif,
            Telefone = request.Telefone?.Trim()
        };

        await repository.AddAsync(agricultor, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(agricultor);
    }

    public async Task<AgricultorResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var agricultor = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Agricultor não encontrado.");
        return ToResponse(agricultor);
    }

    public async Task<IReadOnlyList<AgricultorResponse>> ListAsync(CancellationToken ct) =>
        (await repository.ListAsync(ct)).Select(ToResponse).ToList();

    private AgricultorResponse ToResponse(Agricultor a) => MascaraDados.VeCompleto(actor, a.Id)
        ? new(a.Id, a.Nome, a.Email, a.Nif, a.Telefone)
        : new(a.Id, a.Nome, a.Email, MascaraDados.Mascarar(a.Nif), MascaraDados.MascararOpcional(a.Telefone));
}