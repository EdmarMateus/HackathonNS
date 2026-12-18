using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class PainelService(
    IApoliceRepository apoliceRepository,
    IIndemnizacaoRepository indemnizacaoRepository,
    IEventoRecebidoRepository eventoRepository,
    IIndicadoresRepository indicadoresRepository,
    IClock clock,
    IConsultasPaineis? consultas = null) : IPainelService
{
    private IConsultasPaineis Consultas => consultas ?? throw new InvalidOperationException("IConsultasPaineis não registado.");

    private static FiltrosPainelResponse Filtros(FiltroPainel f) => new(f.Campanha, f.Provincia?.ToString(), f.Cultura?.ToString());

    private static decimal Pct(decimal parte, decimal todo) => todo == 0 ? 0m : Math.Round(parte * 100m / todo, 1, MidpointRounding.AwayFromZero);

    public async Task<PainelResumoResponse> GetResumoAsync(FiltroPainel filtro, CancellationToken ct)
    {
        Validar(filtro);
        var antigo = await GetResumoAsync(ct);
        var a = await Consultas.ResumoAsync(filtro, clock.AgoraUtc, ct);
        decimal? variacao = a.AgricultoresHaMais30Dias == 0 ? null
            : Math.Round((a.Agricultores - a.AgricultoresHaMais30Dias) * 100m / a.AgricultoresHaMais30Dias, 1, MidpointRounding.AwayFromZero);
        return antigo with
        {
            Agricultores = new TotalVariacaoResponse(a.Agricultores, variacao),
            Fazendas = new FazendasPainelResponse(a.Fazendas, a.ProvinciasComFazendas),
            ApolicesActivas = new ApolicesActivasPainelResponse(a.ApolicesActivas, Pct(a.ApolicesActivas, a.ApolicesTotal)),
            Premios = new PremiosPainelResponse(a.PremiosEmitidos, a.PremiosRecebidos, Pct(a.PremiosRecebidos, a.PremiosEmitidos)),
            Indemnizacoes = new IndemnizacoesPainelResponse(a.IndemnizacoesPagas, a.PagamentosIndemnizacao),
            PedidosPendentes = new PedidosPendentesPainelResponse(a.PedidosPendentes, a.PedidosPrioritarios),
            Filtros = Filtros(filtro),
            GeradoEm = clock.AgoraUtc
        };
    }

    public async Task<EvolucaoPainelResponse> GetEvolucaoAsync(FiltroPainel filtro, int meses, CancellationToken ct)
    {
        Validar(filtro);
        if (meses is < 1 or > 24) throw new Domain.Exceptions.ValidacaoException("MESES_INVALIDOS", "meses", "Indique entre 1 e 24 meses.");
        var agora = clock.AgoraUtc;
        var primeiro = new DateTime(agora.Year, agora.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-(meses - 1));
        var (emitidos, recebidos) = await Consultas.EvolucaoAsync(filtro, primeiro, ct);
        var serie = Enumerable.Range(0, meses).Select(i => primeiro.AddMonths(i)).Select(m => new PontoEvolucaoResponse($"{m:yyyy-MM}",
            emitidos.Where(x => x.Ano == m.Year && x.Mes == m.Month).Sum(x => x.Valor),
            recebidos.Where(x => x.Ano == m.Year && x.Mes == m.Month).Sum(x => x.Valor))).ToList();
        return new EvolucaoPainelResponse(meses, serie, serie.Sum(x => x.PremiosEmitidos), serie.Sum(x => x.PremiosRecebidos), Filtros(filtro), agora);
    }

    public async Task<DistribuicaoPainelResponse> GetDistribuicaoAsync(FiltroPainel filtro, CancellationToken ct)
    {
        Validar(filtro);
        var provincias = (await Consultas.PorProvinciaAsync(filtro, ct)).Select(p => new DistribuicaoProvinciaResponse(p.Provincia.ToString(),
            p.Provincia.GetDescription(), p.Agricultores, p.Fazendas, p.AreaHa, p.ApolicesActivas, p.CapitalSegurado, p.Premios, p.Indemnizacoes,
            p.Premios == 0 ? null : Pct(p.Indemnizacoes, p.Premios))).ToList();
        var culturas = await Consultas.PorCulturaAsync(filtro, ct);
        var totalFazendas = culturas.Sum(c => c.Fazendas);
        var porCultura = culturas.OrderByDescending(c => c.Fazendas).ThenBy(c => c.Cultura)
            .Select(c => new DistribuicaoCulturaResponse(c.Cultura.ToString(), c.Cultura.GetDescription(), c.Fazendas, Pct(c.Fazendas, totalFazendas))).ToList();
        return new DistribuicaoPainelResponse(provincias, porCultura, Filtros(filtro), clock.AgoraUtc);
    }

    private static void Validar(FiltroPainel f)
    {
        if (f.Provincia is { } p && (!Enum.IsDefined(p) || !CatalogoProvincias.Suportada(p)))
            throw new Domain.Exceptions.ValidacaoException("FILTRO_INVALIDO", "provincia", "Província inválida ou fora do âmbito actual (Cuanza Sul, Huíla, Icolo e Bengo).");
        if (f.Cultura is { } c && (!Enum.IsDefined(c) || !CatalogoCulturas.Suportada(c)))
            throw new Domain.Exceptions.ValidacaoException("FILTRO_INVALIDO", "cultura", "Cultura inválida ou fora do âmbito actual (Mandioca, Milho, Batata-doce, Ginguba).");
        if (f.Campanha is { Length: > 20 }) throw new Domain.Exceptions.ValidacaoException("FILTRO_INVALIDO", "campanha", "Campanha inválida (ex.: 2026/2027).");
    }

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
        if (provincia is not null && (!Enum.IsDefined(provincia.Value) || !CatalogoProvincias.Suportada(provincia.Value)))
            throw new Domain.Exceptions.DomainException("A província é inválida ou fora do âmbito actual (Cuanza Sul, Huíla, Icolo e Bengo).");
        var hoje = clock.Hoje;
        var dados = await indicadoresRepository.CarregarAsync(provincia,
            hoje.AddDays(-IndicadoresCalculator.DiasJanelaClima), hoje.AddDays(-1),
            clock.AgoraUtc.AddDays(-IndicadoresCalculator.DiasJanelaClima), ct);
        return IndicadoresCalculator.Calcular(dados, provincia, hoje);
    }
}
