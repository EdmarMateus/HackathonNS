using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Validation;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Application.Services;

public class FazendaService(
    IFazendaRepository repository,
    IAgricultorRepository agricultorRepository,
    IUnitOfWork unitOfWork) : IFazendaService
{
    public async Task<FazendaResponse> CreateAsync(CreateFazendaRequest request, CancellationToken ct)
    {
        var nome = request.Nome?.Trim();

        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("O nome é obrigatório.");

        if (nome.Length > 150)
            throw new DomainException("O nome deve ter no máximo 150 caracteres.");

        if (request.AreaHectares <= 0)
            throw new DomainException("A área deve ser maior que zero.");

        var localizacao = LocalizacaoValidator.ValidateAndNormalize(request.Localizacao);

        var agricultor = await agricultorRepository.GetByIdAsync(request.AgricultorId, ct)
            ?? throw new NotFoundException("Agricultor não encontrado.");

        if (await repository.ExistsByNomeAsync(agricultor.Id, nome, ct))
            throw new DomainException("Já existe uma fazenda com este nome para este agricultor.");

        var fazenda = new Fazenda
        {
            Nome = nome,
            Localizacao = localizacao,
            AreaHectares = request.AreaHectares,
            AgricultorId = agricultor.Id
        };

        await repository.AddAsync(fazenda, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(fazenda);
    }

    public async Task<FazendaResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var fazenda = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Fazenda não encontrada.");
        return ToResponse(fazenda);
    }

    public async Task<IReadOnlyList<FazendaResponse>> ListAsync(Guid? agricultorId, CancellationToken ct) =>
        (await repository.ListAsync(agricultorId, ct)).Select(ToResponse).ToList();

    private static FazendaResponse ToResponse(Fazenda f) =>
        new(f.Id, f.AgricultorId, f.Nome, f.AreaHectares, ToLocalizacaoResponse(f.Localizacao));

    private static LocalizacaoResponse ToLocalizacaoResponse(Localizacao l) =>
        new(
            l.Provincia,
            l.Municipio,
            l.Comuna,
            l.Referencia,
            l.Latitude,
            l.Longitude,
            l.PrecisaoMetros,
            l.Origem,
            l.Provincia.GetDescription());
}
