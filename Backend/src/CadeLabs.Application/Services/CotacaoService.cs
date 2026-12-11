using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class CotacaoService(
    IParcelaRepository parcelaRepository,
    IFazendaRepository fazendaRepository,
    IProdutoSeguroRepository produtoRepository,
    IEstacaoMeteorologicaRepository estacaoRepository,
    IElegibilidadeService elegibilidadeService) : ICotacaoService
{
    public async Task<CotacaoResponse> CreateAsync(CreateCotacaoRequest request, CancellationToken ct)
    {
        if (request.DataSementeira == default)
            throw new DomainException("Indique a data de sementeira.");

        var parcela = await parcelaRepository.GetByIdAsync(request.ParcelaId, ct)
            ?? throw new NotFoundException("Parcela não encontrada.");
        var fazenda = await fazendaRepository.GetByIdAsync(parcela.FazendaId, ct)
            ?? throw new NotFoundException("Fazenda não encontrada.");

        var produto = await produtoRepository.GetActiveByCulturaAsync(parcela.Cultura, ct);
        var (estacao, distanciaKm) = await EscolherEstacaoAsync(fazenda, ct);

        decimal? capital = request.Capital ?? (produto is null ? null : parcela.AreaHectares * produto.CapitalPorHectare);
        string? capitalExplicacao = request.Capital is not null
            ? $"Capital indicado: {request.Capital.Value.ToValor()} AOA"
            : produto is null
                ? null
                : $"Área {parcela.AreaHectares.ToValor()} ha × {produto.CapitalPorHectare.ToValor()} AOA por hectare = {capital!.Value.ToValor()} AOA";

        var dataAdesao = DateOnly.FromDateTime(DateTime.UtcNow);
        var elegibilidade = elegibilidadeService.Avaliar(new ContextoElegibilidade(
            parcela.Cultura, fazenda.Localizacao.Provincia, produto, estacao,
            request.DataSementeira, dataAdesao, capital));

        PremioResponse? premio = null;
        if (elegibilidade.Elegivel)
        {
            var r = PremioCalculator.Calcular(capital!.Value, produto!);
            premio = new PremioResponse(r.Puro, r.Margem, r.Imposto, r.Total, r.Passos);
        }

        var fases = produto is null || capital is not > 0
            ? []
            : produto.Fases.OrderBy(f => f.DiaInicio)
                .Select(f => ToFaseCotacao(f, request.DataSementeira, capital.Value))
                .ToList();

        return new CotacaoResponse(
            elegibilidade.Elegivel,
            elegibilidade.Motivos,
            parcela.Id,
            request.DataSementeira,
            dataAdesao,
            elegibilidade.PrazoAdesaoAte,
            produto is null ? null : new ProdutoResumoResponse(produto.Id, produto.Nome, produto.TaxaPremio, produto.CapitalPorHectare),
            estacao is null ? null : EstacaoService.ToResponse(estacao),
            distanciaKm is null ? null : Math.Round(distanciaKm.Value, 1),
            capital ?? 0,
            capitalExplicacao,
            premio,
            fases,
            AvisoRiscoBase(estacao, distanciaKm));
    }

    /// <summary>Estação da província da fazenda; se a fazenda tiver coordenadas, a mais próxima.</summary>
    private async Task<(EstacaoMeteorologica?, double?)> EscolherEstacaoAsync(Fazenda fazenda, CancellationToken ct)
    {
        var estacoes = await estacaoRepository.ListByProvinciaAsync(fazenda.Localizacao.Provincia, ct);
        if (estacoes.Count == 0)
            return (null, null);

        var (lat, lon) = (fazenda.Localizacao.Latitude, fazenda.Localizacao.Longitude);
        if (lat is null || lon is null)
            return (estacoes[0], null);

        return estacoes
            .Select(e => (e, (double?)DistanciaCalculator.Km(lat.Value, lon.Value, e.Latitude, e.Longitude)))
            .MinBy(x => x.Item2);
    }

    private static FaseCotacaoResponse ToFaseCotacao(FaseCobertura f, DateOnly sementeira, decimal capital)
    {
        var inicio = sementeira.AddDays(f.DiaInicio);
        var fim = sementeira.AddDays(f.DiaFim);
        var maximo = Math.Round(capital * f.PesoCapital, 2, MidpointRounding.AwayFromZero);

        var mensagem =
            $"{f.Nome} ({inicio.ToData()} a {fim.ToData()}): se chover menos de {f.GatilhoMm.ToMm()} nesta fase, começa a receber; " +
            $"com {f.SaidaMm.ToMm()} ou menos recebe o máximo de {maximo.ToValor()} AOA.";
        var equivalencia =
            $"{f.GatilhoMm.ToMm()} de chuva = {f.GatilhoMm.ToValor()} litros de água em cada metro quadrado de terra " +
            $"(cerca de {(f.GatilhoMm / 10m).ToValor()} baldes de 10 litros).";

        return new FaseCotacaoResponse(f.Nome, inicio, fim, f.PesoCapital, maximo, f.GatilhoMm, f.SaidaMm, mensagem, equivalencia);
    }

    private static string AvisoRiscoBase(EstacaoMeteorologica? estacao, double? distanciaKm)
    {
        var onde = estacao is null
            ? "numa estação meteorológica"
            : distanciaKm is null
                ? $"na estação {estacao.Nome}"
                : $"na estação {estacao.Nome}, a cerca de {Math.Round(distanciaKm.Value):0} km da sua lavra";

        return $"Este seguro paga conforme a chuva medida {onde}, e não a chuva que cai exactamente na sua lavra. " +
               "Por isso pode ter perdas e não receber, ou receber sem ter perdas.";
    }
}
