using System.Globalization;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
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
        _ = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Estação não encontrada.");
        var fim = ate ?? clock.Hoje;
        var inicio = de ?? fim.AddDays(-59);
        if (inicio > fim)
            throw new DomainException("A data 'de' tem de ser anterior ou igual a 'ate'.");
        if (fim.DayNumber - inicio.DayNumber + 1 > MaxDiasObservacoes)
            throw new DomainException($"Peça no máximo {MaxDiasObservacoes} dias de cada vez.");
        return (await observacaoRepository.ListAsync(id, inicio, fim, ct))
            .OrderBy(o => o.Data)
            .Select(o => new LeituraResponse(o.Data, o.Milimetros, o.Fonte))
            .ToList();
    }

    public async Task<IReadOnlyList<EstacaoResponse>> ListAsync(CancellationToken ct) => await ListAsync(null, null, ct);

    public async Task<IReadOnlyList<EstacaoResponse>> ListAsync(Provincia? provincia, string? tipo, CancellationToken ct)
    {
        TipoFonteChuva? t = tipo is null ? null : FonteChuvaMapper.Ler(tipo) ?? throw new DomainException("tipo inválido. Use ESTACAO ou CHIRPS_GRADE.");
        return (await repository.ListAsync(ct))
            .Where(e => provincia is null || e.Provincia == provincia)
            .Where(e => t is null || e.Tipo == t)
            .Select(ToResponse)
            .ToList();
    }

    internal static EstacaoResponse ToResponse(EstacaoMeteorologica e)
    {
        var regiao = CatalogoProvincias.Regiao(e.Provincia);
        return new(e.Id, e.Nome, e.Provincia, e.Provincia.GetDescription(), e.Latitude, e.Longitude, e.Fonte,
            e.Codigo, FonteChuvaMapper.Codigo(e.Tipo), e.Demo, e.Demo || e.Fonte == OrigemDados.Simulada, regiao.Codigo, regiao.Nome, e.Virtual);
    }
}
