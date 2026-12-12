using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class EstacaoService(
    IEstacaoMeteorologicaRepository repository,
    IObservacaoChuvaRepository observacaoRepository,
    IClock clock) : IEstacaoService
{
    public const int MaxDiasObservacoes = 366;

    public async Task<IReadOnlyList<LeituraResponse>> ListObservacoesAsync(Guid id, DateOnly? de, DateOnly? ate, CancellationToken ct)
    {
        _ = await repository.GetByIdAsync(id, ct) ?? throw new Domain.Exceptions.NotFoundException("Estação não encontrada.");
        var fim = ate ?? clock.Hoje;
        var inicio = de ?? fim.AddDays(-59);
        if (inicio > fim)
            throw new Domain.Exceptions.DomainException("A data 'de' tem de ser anterior ou igual a 'ate'.");
        if (fim.DayNumber - inicio.DayNumber + 1 > MaxDiasObservacoes)
            throw new Domain.Exceptions.DomainException($"Peça no máximo {MaxDiasObservacoes} dias de cada vez.");
        return (await observacaoRepository.ListAsync(id, inicio, fim, ct))
            .OrderBy(o => o.Data)
            .Select(o => new LeituraResponse(o.Data, o.Milimetros, o.Fonte))
            .ToList();
    }

    public async Task<IReadOnlyList<EstacaoResponse>> ListAsync(CancellationToken ct) =>
        (await repository.ListAsync(ct)).Select(ToResponse).ToList();

    internal static EstacaoResponse ToResponse(EstacaoMeteorologica e) =>
        new(e.Id, e.Nome, e.Provincia, e.Provincia.GetDescription(), e.Latitude, e.Longitude, e.Fonte);
}
