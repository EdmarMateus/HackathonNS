using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class EstacaoService(IEstacaoMeteorologicaRepository repository) : IEstacaoService
{
    public async Task<IReadOnlyList<EstacaoResponse>> ListAsync(CancellationToken ct) =>
        (await repository.ListAsync(ct)).Select(ToResponse).ToList();

    internal static EstacaoResponse ToResponse(EstacaoMeteorologica e) =>
        new(e.Id, e.Nome, e.Provincia, e.Provincia.GetDescription(), e.Latitude, e.Longitude, e.Fonte);
}
