using CadeLabs.Application.Calculators;
using CadeLabs.Application.Calculators.Indicadores;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Application.Services;

/// <summary>Cultura que se segura numa parcela (consórcio) e a sua fracção da área.</summary>
public record CulturaSegurada(Guid? ParcelaCulturaId, Cultura Cultura, decimal PercentagemArea, string Campanha);

/// <summary>Tudo o que a cotação decidiu, para a apólice gravar sem voltar a calcular.</summary>
/// <param name="Local">Localização da lavra (para a verificação de cobertura da proposta).</param>
public record CotacaoInterna(CotacaoResponse Resposta, FonteChuva? Fonte, CulturaSegurada Cultura, ProdutoSeguro? Produto, Localizacao? Local = null);

public class CotacaoService(
    IParcelaRepository parcelaRepository,
    IParcelaCulturaRepository parcelaCulturaRepository,
    IFazendaRepository fazendaRepository,
    IProdutoSeguroRepository produtoRepository,
    IEstacaoMeteorologicaRepository estacaoRepository,
    IFonteChuvaService fonteChuvaService,
    IElegibilidadeService elegibilidadeService,
    OpcoesCobertura opcoes,
    IClock clock,
    IParametroActuarialService? parametrosActuariais = null,
    IParametroActuarialRepository? parametroRepository = null,
    ICoberturaService? cobertura = null,
    IGeoespacialService? geoespacial = null) : ICotacaoService
{
    public async Task<CotacaoResponse> CreateAsync(CreateCotacaoRequest request, CancellationToken ct) =>
        (await CotarAsync(request, ct)).Resposta;

    public async Task<CotacaoInterna> CotarAsync(CreateCotacaoRequest request, CancellationToken ct)
    {
        if (request.DataSementeira == default)
            throw new DomainException("Indique a data de sementeira.");

        var parcela = await parcelaRepository.GetByIdAsync(request.ParcelaId, ct)
            ?? throw new NotFoundException("Parcela não encontrada.");
        var fazenda = await fazendaRepository.GetByIdAsync(parcela.FazendaId, ct)
            ?? throw new NotFoundException("Fazenda não encontrada.");
        var segurada = await EscolherCulturaAsync(parcela, request, ct);

        // Fonte de chuva: o raio vem do produto, e o produto pode depender da região da fonte.
        // Com produtoId escolhido, usa esse (activo e da cultura); a região e a campanha verificam-se na elegibilidade.
        var escolhido = request.ProdutoId is { } prodId ? await ProdutoEscolhidoAsync(prodId, segurada.Cultura, ct) : null;
        var produto = escolhido ?? await produtoRepository.GetActiveByCulturaAsync(segurada.Cultura, ct);
        var fonte = await fonteChuvaService.EscolherAsync(fazenda.Localizacao, produto?.RaioMaximoEstacaoKm ?? 30m, ct);
        if (fonte is not null && escolhido is null)
        {
            var regional = await produtoRepository.GetActiveByCulturaRegiaoAsync(segurada.Cultura, fonte.RegiaoCodigo, ct);
            if (regional is not null && regional.Id != produto?.Id)
            {
                if (regional.RaioMaximoEstacaoKm != produto?.RaioMaximoEstacaoKm)
                    fonte = await fonteChuvaService.EscolherAsync(fazenda.Localizacao, regional.RaioMaximoEstacaoKm, ct);
                produto = regional;
            }
        }
        var regiao = fonte is null ? null : CatalogoRegioes.Obter(fonte.RegiaoCodigo);
        var estacao = fonte?.Id is { } fid ? await estacaoRepository.GetByIdAsync(fid, ct) : null;

        var areaSegurada = AreaMapper.Fraccao(parcela.AreaHectares, parcela.AreaUnidade, segurada.PercentagemArea);
        decimal? capital = request.Capital ?? (produto is null
            ? null
            : Math.Round(parcela.AreaHectares * segurada.PercentagemArea / 100m * produto.CapitalPorHectare, 2, MidpointRounding.AwayFromZero));
        string? capitalExplicacao = request.Capital is not null
            ? $"Capital indicado: {request.Capital.Value.ToValor()} AOA"
            : produto is null
                ? null
                : segurada.PercentagemArea == 100m
                    ? $"Área {parcela.AreaHectares.ToArea()} ha × {produto.CapitalPorHectare.ToValor()} AOA por hectare = {capital!.Value.ToValor()} AOA"
                    : $"Área {parcela.AreaHectares.ToArea()} ha × {segurada.PercentagemArea:0.##}% de {segurada.Cultura.GetDescription()} = " +
                      $"{areaSegurada.Hectares.ToArea()} ha × {produto.CapitalPorHectare.ToValor()} AOA por hectare = {capital!.Value.ToValor()} AOA";

        var dataAdesao = clock.Hoje;
        var elegibilidade = elegibilidadeService.Avaliar(new ContextoElegibilidade(
            segurada.Cultura, fazenda.Localizacao.Provincia, produto, estacao,
            request.DataSementeira, capital, dataAdesao, fonte, regiao, opcoes.ToleranciaEpocaDias));

        // Fecho T6: sem cobertura suficiente a cotação não é elegível (motivosRecusa com o código); avisos de zona não bloqueiam.
        IReadOnlyList<string> avisosZona = [];
        if (elegibilidade.Elegivel && cobertura is not null)
        {
            var v = await cobertura.VerificarAsync(fazenda.Localizacao, ct);
            avisosZona = v.Avisos;
            // Fecho dos dados (D8): fora das áreas agrícolas do GGPEN é só aviso, nunca recusa.
            if (geoespacial is not null && await geoespacial.AvisoAreaAgricolaAsync(fazenda.Localizacao, ct) is { } avisoArea)
                avisosZona = [.. avisosZona, avisoArea];
            if (!v.Cumpre)
                elegibilidade = elegibilidade with
                {
                    Elegivel = false,
                    Motivos = [.. elegibilidade.Motivos, $"{v.Codigo}: {v.Mensagem}", .. v.OQueFalta.Select(f => $"Falta: {f}")]
                };
        }

        PremioResponse? premio = null;
        var porNiveis = false;
        if (elegibilidade.Elegivel)
        {
            (premio, porNiveis) = await Parametros.PremioProduto.CalcularComOrigemAsync(capital!.Value, produto!, parametroRepository, ct);
        }

        var fases = produto is null || capital is not > 0
            ? []
            : produto.Fases.OrderBy(f => f.DiaInicio)
                .Select(f => ToFaseCotacao(f, request.DataSementeira, capital.Value))
                .ToList();

        var resposta = new CotacaoResponse(
            elegibilidade.Elegivel,
            elegibilidade.Motivos,
            parcela.Id,
            request.DataSementeira,
            dataAdesao,
            elegibilidade.PrazoAdesaoAte,
            produto is null ? null : new ProdutoResumoResponse(produto.Id, produto.Nome, produto.TaxaPremio, produto.CapitalPorHectare),
            estacao is null ? null : EstacaoService.ToResponse(estacao),
            fonte?.DistanciaKm,
            capital ?? 0,
            capitalExplicacao,
            premio,
            fases,
            AvisoRiscoBase(fonte),
            fonte is null ? null : FonteChuvaMapper.ToResponse(fonte),
            regiao is null ? null : FonteChuvaMapper.ToResponse(regiao),
            segurada.Cultura,
            segurada.Cultura.GetDescription(),
            segurada.ParcelaCulturaId,
            segurada.PercentagemArea,
            areaSegurada.Hectares,
            areaSegurada,
            segurada.Campanha)
        {
            // A simulação não grava: só mostra os avisos. A proposta e a apólice registam as versões (LigacaoParametro).
            Avisos = [.. parametrosActuariais is null ? [] : await parametrosActuariais.AvisosAsync(Parametros.CodigosParametros.Premio, ct),
                      .. avisosZona,
                      .. porNiveis ? [$"{Parametros.PremioProduto.AvisoImposto}: o imposto ainda não está definido pela NOSSA; o prémio por níveis não o inclui."] : Array.Empty<string>()],
            NiveisIndemnizacao = capital is { } cap ? await NiveisAsync(cap, ct) : []
        };
        return new CotacaoInterna(resposta, fonte, segurada, produto, fazenda.Localizacao);
    }

    public const string ProdutoInvalido = "PRODUTO_INVALIDO";


    /// <summary>Indemnização por nível (D11 a): % do capital × capital, arredondada a AOA no fim.</summary>
    private async Task<IReadOnlyList<NivelIndemnizacaoResponse>> NiveisAsync(decimal capital, CancellationToken ct)
    {
        if (parametroRepository is null) return [];
        var lista = new List<NivelIndemnizacaoResponse>();
        foreach (var n in Parametros.CodigosParametros.Niveis)
        {
            var limite = await parametroRepository.GetByCodigoAsync(Parametros.CodigosParametros.NivelLimitePctNormal(n), ct);
            var pct = await parametroRepository.GetByCodigoAsync(Parametros.CodigosParametros.NivelCapitalPct(n), ct);
            var prob = await parametroRepository.GetByCodigoAsync(Parametros.CodigosParametros.NivelProbabilidadePct(n), ct);
            if (limite is null || pct is null) return [];
            lista.Add(new NivelIndemnizacaoResponse(n, limite.Valor, $"chuva da janela ≤ {limite.Valor:0.##} % da normal", pct.Valor,
                Arredondamento.Aoa(capital * pct.Valor / 100m), prob?.Valor ?? 0m));
        }
        return lista;
    }

    private async Task<ProdutoSeguro> ProdutoEscolhidoAsync(Guid id, Cultura cultura, CancellationToken ct)
    {
        var p = await produtoRepository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Produto não encontrado.");
        if (!p.Activo)
            throw new ValidacaoException(ProdutoInvalido, "produtoId", $"A versão {p.Versao} de {p.Nome} já não está publicada.");
        if (p.Cultura != cultura)
            throw new ValidacaoException(ProdutoInvalido, "produtoId",
                $"O produto {p.Nome} é de {p.Cultura.GetDescription()}, não de {cultura.GetDescription()}.");
        return p;
    }

    /// <summary>
    /// Qual das culturas da parcela se segura: a indicada (id ou cultura); senão, a única; senão a cultura antiga da parcela.
    /// As culturas são as da campanha da sementeira. Parcelas antigas sem culturas registadas: a cultura antiga a 100%.
    /// </summary>
    private async Task<CulturaSegurada> EscolherCulturaAsync(Parcela parcela, CreateCotacaoRequest request, CancellationToken ct)
    {
        var campanha = Campanha.De(request.DataSementeira);
        if (request.ParcelaCulturaId is { } id && id != Guid.Empty)
        {
            var pc = await parcelaCulturaRepository.GetByIdAsync(id, ct);
            if (pc is null || pc.ParcelaId != parcela.Id)
                throw new NotFoundException("Esta cultura não pertence a esta parcela.");
            if (pc.Campanha != campanha)
                throw new DomainException(
                    $"{pc.Cultura.GetDescription()} está registada na campanha {pc.Campanha}, mas a sementeira de {request.DataSementeira.ToData()} é da campanha {campanha}.");
            return new CulturaSegurada(pc.Id, pc.Cultura, pc.PercentagemArea, pc.Campanha);
        }

        var itens = await parcelaCulturaRepository.ListByParcelasAsync([parcela.Id], campanha, ct);
        if (request.Cultura is { } c)
        {
            var pc = itens.FirstOrDefault(i => i.Cultura == c);
            if (pc is not null)
                return new CulturaSegurada(pc.Id, pc.Cultura, pc.PercentagemArea, pc.Campanha);
            if (itens.Count > 0 || c != parcela.Cultura)
                throw new DomainException($"A parcela não tem {c.GetDescription()} na campanha {campanha}. Acrescente-a às culturas da parcela.");
            return new CulturaSegurada(null, c, 100m, campanha);
        }

        var escolhida = itens.FirstOrDefault(i => i.Cultura == parcela.Cultura) ?? itens.FirstOrDefault();
        return escolhida is null
            ? new CulturaSegurada(null, parcela.Cultura, 100m, campanha)
            : new CulturaSegurada(escolhida.Id, escolhida.Cultura, escolhida.PercentagemArea, escolhida.Campanha);
    }

    private static FaseCotacaoResponse ToFaseCotacao(FaseCobertura f, DateOnly sementeira, decimal capital)
    {
        var inicio = sementeira.AddDays(f.DiaInicio);
        var fim = sementeira.AddDays(f.DiaFim);
        var maximo = Math.Round(capital * f.PesoCapital, 2, MidpointRounding.AwayFromZero);
        var ind = CatalogoIndicadores.Para(f.Indice);

        var (mensagem, equivalencia) = f.Indice switch
        {
            TipoIndice.Cdd => (
                $"{f.Nome} ({inicio.ToData()} a {fim.ToData()}): se houver mais de {f.GatilhoMm:0.##} dias seguidos quase sem chuva " +
                $"(menos de 1 mm por dia), começa a receber; com {f.SaidaMm:0.##} dias ou mais recebe o máximo de {maximo.ToValor()} AOA.",
                $"Índice: {ind.Nome}. Um dia com menos de 1 mm conta como seco; um dia sem leitura não conta como seco."),
            TipoIndice.Spi => ($"{f.Nome}: {IndicadorSpi.MotivoIndisponivel}", $"Índice: {ind.Nome}."),
            _ => (
                $"{f.Nome} ({inicio.ToData()} a {fim.ToData()}): se chover menos de {f.GatilhoMm.ToMm()} nesta fase, começa a receber; " +
                $"com {f.SaidaMm.ToMm()} ou menos recebe o máximo de {maximo.ToValor()} AOA.",
                $"{f.GatilhoMm.ToMm()} de chuva = {f.GatilhoMm.ToLitros()} litros de água em cada metro quadrado de terra " +
                $"(cerca de {(f.GatilhoMm / 10m).ToValor()} baldes de 10 litros).")
        };

        return new FaseCotacaoResponse(f.Nome, inicio, fim, f.PesoCapital, maximo, f.GatilhoMm, f.SaidaMm, mensagem, equivalencia,
            f.Indice, ind.Nome, ind.Unidade);
    }

    internal static string AvisoRiscoBase(FonteChuva? fonte)
    {
        var onde = fonte is null ? "numa estação meteorológica ou por satélite" : $"na {fonte.Descricao()}";
        return $"Este seguro paga conforme a chuva medida {onde}, e não a chuva que cai exactamente na sua lavra. " +
               "Por isso pode ter perdas e não receber, ou receber sem ter perdas.";
    }
}
