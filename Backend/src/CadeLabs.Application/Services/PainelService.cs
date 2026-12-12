using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class PainelService(
    IApoliceRepository apoliceRepository,
    IIndemnizacaoRepository indemnizacaoRepository,
    IEventoRecebidoRepository eventoRepository,
    IIndicadoresRepository indicadoresRepository,
    IClock clock) : IPainelService
{
    public async Task<PainelResumoResponse> GetResumoAsync(CancellationToken ct)
    {
        var contagem = await apoliceRepository.CountByEstadoAsync(ct);
        var porEstado = Enum.GetValues<EstadoApolice>()
            .ToDictionary(e => e.ToString(), e => contagem.GetValueOrDefault(e));

        var somas = await indemnizacaoRepository.SumByEstadoAsync(ct);
        var pago = somas.GetValueOrDefault(EstadoIndemnizacao.PagaSimulada);
        var calculado = somas.Where(s => s.Key != EstadoIndemnizacao.SemDireito).Sum(s => s.Value);

        var eventos = (await eventoRepository.ListRecentesAsync(10, ct)).Select(EventoProcessor.ToResponse).ToList();
        var decisoes = (await indemnizacaoRepository.ListRecentesAsync(10, ct))
            .Select(x => new DecisaoResumoResponse(x.Indemnizacao.ApoliceId, x.NumeroApolice, x.Indemnizacao.Estado.GetDescription(),
                x.Indemnizacao.ValorCalculado, x.Indemnizacao.Explicacao, x.Indemnizacao.CalculadaEm))
            .ToList();

        return new PainelResumoResponse(porEstado, porEstado.Values.Sum(), eventos, decisoes, calculado, pago);
    }

    public async Task<IndicadoresResponse> GetIndicadoresAsync(Provincia? provincia, CancellationToken ct)
    {
        if (provincia is not null && !Enum.IsDefined(provincia.Value))
            throw new Domain.Exceptions.DomainException("A província é inválida.");
        var hoje = clock.Hoje;
        var dados = await indicadoresRepository.CarregarAsync(provincia,
            hoje.AddDays(-IndicadoresCalculator.DiasJanelaClima), hoje.AddDays(-1),
            clock.AgoraUtc.AddDays(-IndicadoresCalculator.DiasJanelaClima), ct);
        return IndicadoresCalculator.Calcular(dados, provincia, hoje);
    }
}
