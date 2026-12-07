using System.Globalization;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class ParcelaService(
    IParcelaRepository repository,
    IFazendaRepository fazendaRepository,
    IUnitOfWork unitOfWork) : IParcelaService
{
    public async Task<ParcelaResponse> CreateAsync(CreateParcelaRequest request, CancellationToken ct)
    {
        var nome = request.Nome?.Trim();

        if (string.IsNullOrWhiteSpace(nome))
            throw new DomainException("O nome é obrigatório.");

        if (!Enum.IsDefined(request.Cultura))
            throw new DomainException("A cultura é inválida.");

        if (request.AreaHectares <= 0)
            throw new DomainException("A área deve ser maior que zero.");

        var fazenda = await fazendaRepository.GetByIdAsync(request.FazendaId, ct)
            ?? throw new NotFoundException("Fazenda não encontrada.");

        if (await repository.ExistsByNomeAsync(fazenda.Id, nome, ct))
            throw new DomainException("Já existe uma parcela com este nome nesta fazenda.");

        var somaAreas = await repository.SumAreaByFazendaAsync(fazenda.Id, ct) + request.AreaHectares;
        if (somaAreas > fazenda.AreaHectares)
            throw new DomainException(
                $"A soma das áreas das parcelas ({somaAreas.ToString(CultureInfo.InvariantCulture)} ha) excede a área da fazenda ({fazenda.AreaHectares.ToString(CultureInfo.InvariantCulture)} ha).");

        var parcela = new Parcela
        {
            Nome = nome,
            Cultura = request.Cultura,
            AreaHectares = request.AreaHectares,
            FazendaId = fazenda.Id
        };

        await repository.AddAsync(parcela, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(parcela);
    }

    public async Task<ParcelaResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var parcela = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Parcela não encontrada.");
        return ToResponse(parcela);
    }

    public async Task<IReadOnlyList<ParcelaResponse>> ListAsync(Guid? fazendaId, CancellationToken ct) =>
        (await repository.ListAsync(fazendaId, ct)).Select(ToResponse).ToList();

    private static ParcelaResponse ToResponse(Parcela p) =>
        new(p.Id, p.FazendaId, p.Nome, p.Cultura, p.Cultura.GetDescription(), p.AreaHectares);
}
