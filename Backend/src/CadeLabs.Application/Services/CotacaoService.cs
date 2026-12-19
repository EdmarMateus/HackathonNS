using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

/// <summary>Cultura que se segura numa parcela (consórcio) e a sua fracção da área.</summary>
public record CulturaSegurada(Guid? ParcelaCulturaId, Cultura Cultura, decimal PercentagemArea);

/// <summary>Tudo o que a cotação decidiu, para a proposta gravar sem voltar a calcular. <paramref name="Condicoes"/> é nulo se faltar algo.</summary>
public record CotacaoInterna(CotacaoResponse Resposta, CulturaSegurada Cultura, ProdutoSeguro? Produto, CondicoesApolice? Condicoes,
    IReadOnlyList<ParametroActuarial> Parametros);

/// <summary>
/// Simulador do Anexo A: localização de referência (A.1), risco (A.2), prémio em camadas e alternativas (A.3) e condições de
/// subscrição (A.4). Só calcula: a proposta e a apólice gravam-se no PropostaService.
/// </summary>
public class CotacaoService(
    IParcelaRepository parcelas,
    IParcelaCulturaRepository parcelaCulturas,
    IFazendaRepository fazendas,
    IAgricultorRepository agricultores,
    IProdutoSeguroRepository produtos,
    IParametroActuarialRepository parametros,
    IRiscoRepository riscos,
    IReferenciaService referencias,
    ICalculoRisco calculoRisco,
    ICamadasPiloto camadas,
    IDadosQualidadeRepository dadosQualidade,
    IDataSubscricao data,
    IClock clock) : ICotacaoService
{
    public const string ProdutoInvalido = "PRODUTO_INVALIDO";
    public const string CapitalInvalido = "CAPITAL_INVALIDO";
    public const string AlternativaInvalida = "ALTERNATIVA_INDISPONIVEL";
    private const decimal PassoReducaoSeca = 5m, PrimeiraReducaoSeca = 10m;

    public async Task<CotacaoResponse> CreateAsync(CreateCotacaoRequest request, CancellationToken ct) => (await CotarAsync(request, ct)).Resposta;

    public async Task<CotacaoInterna> CotarAsync(CreateCotacaoRequest request, CancellationToken ct)
    {
        var parcela = await parcelas.GetByIdAsync(request.ParcelaId, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        var fazenda = await fazendas.GetByIdAsync(parcela.FazendaId, ct) ?? throw new NotFoundException("Fazenda não encontrada.");
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        var cultura = await EscolherCulturaAsync(parcela, request, ct);
        var factos = await MedirAsync(parcela, fazenda, ct);
        var area = AreaMapper.Fraccao(parcela.AreaHectares, parcela.AreaUnidade, cultura.PercentagemArea);

        if (factos.Provincia is not { } provincia || regras.Periodo(cultura.Cultura, provincia) is not { } definicao || regras.CustoPorHa(cultura.Cultura) is not { } custo)
            return SemCondicoes(CondicoesSubscricao.Avaliar(factos), parcela, cultura, area, request);

        // A.1: período fixo da região e referência escolhida pelo sistema.
        var geo = Geometria(parcela, fazenda)!;
        var (ini, fim) = definicao.Periodo.ProximoAVenda(data.Hoje, regras.FechoDias);
        var campanha = Campanha.De(ini);
        var referencia = await referencias.EscolherAsync(geo.Latitude, geo.Longitude, provincia, regras, ct);
        // A.2
        var risco = await calculoRisco.CalcularAsync(referencia, cultura.Cultura, definicao.Periodo, regras, ct);
        var produto = await ProdutoAsync(request.ProdutoId, cultura.Cultura, provincia, ct);

        // A.3
        var padrao = Arredondamento.Aoa(custo * area.Hectares);
        if (request.Capital is { } pedido && (pedido <= 0 || pedido > padrao))
            throw new ValidacaoException(CapitalInvalido, "capital", $"O capital tem de ficar entre 0 e {padrao.ToValor()} Kz (custo de produção × área).");
        var explicacao = $"{area.Hectares.ToArea()} ha × {custo.ToValor()} Kz/ha (custo de produção) = {padrao.ToValor()} Kz";
        var alternativas = new List<AlternativaResponse>();
        DecomposicaoPremio? premio = null;
        var tabela = regras.Tabela;
        var ind = risco.Indicadores;
        var capital = request.Capital ?? padrao;
        if (ind is not null)
        {
            var rp = regras.Premio(risco.Lambda);
            var ajustes = await AjustesAsync(regras, request, parcela, geo, ct);
            var basePadrao = PremioCalculator.Calcular(padrao, ind.PerdaEsperada, ind.DesvioPadrao, rp, ajustes);
            premio = PremioCalculator.Calcular(capital, ind.PerdaEsperada, ind.DesvioPadrao, rp, ajustes);
            if (basePadrao.AcimaDaTaxaMaxima)
            {
                // (a) A taxa não depende do capital: baixa-se o capital até o prémio comercial caber em 12 % do capital-padrão.
                var reduzido = Math.Floor(padrao * rp.TaxaMaximaPct / basePadrao.TaxaComercialPct);
                var pa = PremioCalculator.Calcular(reduzido, ind.PerdaEsperada, ind.DesvioPadrao, rp, ajustes);
                alternativas.Add(new(AlternativaPremio.CapitalReduzido, AlternativaPremio.CapitalReduzido.GetDescription(),
                    $"Segura {reduzido.ToValor()} Kz em vez de {padrao.ToValor()} Kz. Os limites de chuva ficam iguais; paga menos e recebe menos.",
                    reduzido, CondicoesApolice.LimitesDe(tabela, ind.NormalMm, reduzido), pa.PremioComercial, pa.APagar, Taxa(pa, padrao)));
                // (b) Limites de seca mais baixos, de 5 em 5 pontos, até a taxa caber.
                if (Reduzir(regras, risco, padrao, rp, ajustes) is { } b)
                {
                    alternativas.Add(new(AlternativaPremio.LimitesReduzidos, AlternativaPremio.LimitesReduzidos.GetDescription(),
                        $"Mantém o capital, mas a seca ligeira só conta abaixo de {b.Tabela.Seca.First().LimitePct:0.##} % da normal (em vez de {tabela.Seca.First().LimitePct:0.##} %). Recebe menos vezes.",
                        padrao, CondicoesApolice.LimitesDe(b.Tabela, ind.NormalMm, padrao), b.Premio.PremioComercial, b.Premio.APagar, b.Premio.TaxaComercialPct));
                    if (request.Alternativa == AlternativaPremio.LimitesReduzidos)
                        (tabela, ind, premio) = (b.Tabela, b.Indicadores, PremioCalculator.Calcular(capital, b.Indicadores.PerdaEsperada, b.Indicadores.DesvioPadrao, rp, ajustes));
                }
                if (request.Alternativa == AlternativaPremio.CapitalReduzido)
                {
                    capital = Math.Min(capital, reduzido);
                    premio = PremioCalculator.Calcular(capital, ind.PerdaEsperada, ind.DesvioPadrao, rp, ajustes);
                }
            }
            if (request.Alternativa != AlternativaPremio.Nenhuma && alternativas.All(a => a.Codigo != request.Alternativa))
                throw new ValidacaoException(AlternativaInvalida, "alternativa", "Esta alternativa só existe quando o prémio passa o máximo e ela o resolve.");
            if (capital < padrao) explicacao += $"; capital escolhido: {capital.ToValor()} Kz";
        }

        // A.4
        factos = await ComCapitalAsync(factos, regras, risco, ini, provincia, Celula(geo), capital, premio is null ? 0m : Taxa(premio, padrao), null, ct);
        var condicoes = CondicoesSubscricao.Avaliar(factos);
        var falhas = CondicoesSubscricao.Falhas(condicoes).Select(c => c.Mensagem).ToList();
        if (produto is null) falhas.Add($"Não há produto publicado para {cultura.Cultura.GetDescription()}.");
        var usados = regras.Usados(cultura.Cultura, provincia);

        var agricultor = await agricultores.GetByIdAsync(fazenda.AgricultorId, ct);
        var limites = ind is null ? [] : CondicoesApolice.LimitesDe(tabela, ind.NormalMm, capital);
        CondicoesApolice? digital = ind is null || premio is null || produto is null || agricultor is null ? null : new(
            new(agricultor.Id, agricultor.Nome, agricultor.Nif),
            new(parcela.Id, parcela.Nome, fazenda.Nome, provincia, geo.Latitude, geo.Longitude, geo.GeoJson, parcela.AreaHectares, geo.AreaHa, area.Hectares, Celula(geo)),
            cultura.Cultura, campanha, ini, fim, referencia, ind.NormalMm, $"média {regras.NormalInicio}–{regras.NormalFim}", limites, request.Alternativa,
            capital, explicacao, premio, ind.PerdaEsperada, ind.DesvioPadrao, ind.Frequencia, risco.FontePrincipal,
            risco.Confirmacao.Fonte ?? "indisponível", risco.Confirmacao.Estado, Contingencia, new(produto.Id, produto.Versao, risco.VersaoParametros, risco.VersaoDados));

        var resposta = new CotacaoResponse(falhas.Count == 0, falhas, condicoes, parcela.Id, cultura.Cultura, cultura.Cultura.GetDescription(),
            cultura.ParcelaCulturaId, cultura.PercentagemArea, area.Hectares, area, campanha,
            produto is null ? null : new(produto.Id, produto.Nome, produto.Versao),
            new(ini, fim, campanha, ini.AddDays(-regras.FechoDias), definicao.Nota), ToResponse(referencia, risco), ind is null ? null : ToResponse(ind, risco),
            ind is null ? null : Arredondamento.Mm(ind.NormalMm), limites, capital, padrao, explicacao, premio, request.Alternativa, alternativas,
            AvisoRiscoBase(referencia), RegrasParametro.Avisos(usados));
        return new(resposta, cultura, produto, digital, usados);
    }

    public async Task<IReadOnlyList<CondicaoSubscricao>> ReverAsync(Proposta p, bool aceites, bool pago, CancellationToken ct)
    {
        var parcela = await parcelas.GetByIdAsync(p.ParcelaId, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        var fazenda = await fazendas.GetByIdAsync(parcela.FazendaId, ct) ?? throw new NotFoundException("Fazenda não encontrada.");
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        var factos = (await MedirAsync(parcela, fazenda, ct)) with { CondicoesAceites = aceites, PremioPago = pago };
        if (factos.Provincia is not { } provincia || regras.Periodo(p.Cultura, provincia) is not { } definicao || regras.CustoPorHa(p.Cultura) is not { } custo
            || CondicoesApolice.Ler(p.CondicoesJson) is not { } c || Geometria(parcela, fazenda) is not { } geo)
            return CondicoesSubscricao.Avaliar(factos with { TemParametros = false });
        var referencia = await referencias.EscolherAsync(geo.Latitude, geo.Longitude, provincia, regras, ct);
        var risco = await calculoRisco.CalcularAsync(referencia, p.Cultura, definicao.Periodo, regras, ct);
        var padrao = custo * c.Parcela.AreaSeguradaHa;
        // O preço é o da proposta; o resto volta a medir-se hoje.
        factos = await ComCapitalAsync(factos, regras, risco, c.PeriodoInicio, provincia, Celula(geo), p.Capital, Taxa(c.Premio, padrao), p.Id, ct);
        return CondicoesSubscricao.Avaliar(factos);
    }

    /// <summary>Regras de contingência (A.7) que ficam escritas na apólice.</summary>
    internal static readonly IReadOnlyList<string> Contingencia =
    [
        "Até 10 % de dias em falta e nenhuma falha acima de 5 dias seguidos: completa-se com a estimativa de satélite calibrada. Acima de 25 % de dias preenchidos, decide um Operador.",
        "Valores negativos, acima de 300 mm num dia ou incoerentes com as estações vizinhas ficam em quarentena até o INAMET confirmar.",
        "Sem dados consolidados até 10 dias depois do fim do período, espera-se até 30 dias; depois usa-se a fonte de confirmação, com validação de um Operador.",
        "Se as duas fontes derem níveis diferentes e o índice diferir 10 pontos ou mais, não há pagamento automático: prevalece a fonte principal validada pelo INAMET.",
        "A decisão usa os dados da data de decisão; revisões posteriores não alteram indemnizações pagas, salvo erro material ou fraude.",
        "Os dados de satélite de vegetação nunca alteram a indemnização."
    ];

    /// <summary>O que se marcou no mapa; sem isso, as coordenadas GPS da fazenda contam como ponto. Nulo sem nenhum dos dois.</summary>
    internal static GeometriaParcela? Geometria(Parcela p, Fazenda f) =>
        p.GeometriaGeoJson is { } g ? GeometriaParcela.Ler(g)
        : f.Localizacao is { Latitude: { } lat, Longitude: { } lon } ? GeometriaParcela.DePonto(lat, lon) : null;

    private static string Celula(GeometriaParcela g) => Models.FonteChuva.Celula(g.Latitude, g.Longitude, ReferenciaService.PassoCelula).Codigo;
    private static decimal Taxa(DecomposicaoPremio p, decimal capitalPadrao) =>
        capitalPadrao <= 0 ? 0m : Math.Round((p.PremioComercial + p.ValorAjustes) / capitalPadrao * 100m, 2, MidpointRounding.AwayFromZero);

    private async Task<FactosSubscricao> MedirAsync(Parcela parcela, Fazenda fazenda, CancellationToken ct)
    {
        var agricultor = await agricultores.GetByIdAsync(fazenda.AgricultorId, ct);
        var geo = Geometria(parcela, fazenda);
        var provincia = geo is null ? null : camadas.ProvinciaEm(geo.Latitude, geo.Longitude);
        var mascara = geo is null ? null : camadas.AreaAgricola(geo.Latitude, geo.Longitude);
        return new FactosSubscricao
        {
            ClienteIdentificado = !string.IsNullOrWhiteSpace(agricultor?.Nome) && !string.IsNullOrWhiteSpace(agricultor.Nif),
            TemLocalizacao = geo is not null, TemPoligono = geo?.EhPoligono ?? false,
            Provincia = provincia is { } p && CatalogoProvincias.Suportada(p) ? p : null,
            NaMascaraAgricola = mascara is not null, MascaraSoProvincia = mascara?.SoProvincia ?? false,
            AreaDeclaradaHa = parcela.AreaHectares, AreaMedidaHa = geo?.AreaHa ?? mascara?.AreaHa
        };
    }

    private async Task<FactosSubscricao> ComCapitalAsync(FactosSubscricao f, RegrasSeguro regras, ResultadoRisco risco, DateOnly inicio, Provincia provincia,
        string celula, decimal capital, decimal taxa, Guid? propostaId, CancellationToken ct)
    {
        var acumulado = await riscos.AcumulacaoAsync(inicio, propostaId, ct);
        return f with
        {
            TemParametros = true, ToleranciaAreaPct = regras.V(CodigosParametros.AreaToleranciaPct), EstadoRisco = risco.Estado, NotaRisco = risco.Nota,
            Hoje = data.Hoje, PeriodoInicio = inicio, FechoDias = regras.FechoDias, VendaSuspensa = regras.Ligado(CodigosParametros.VendaSuspensa),
            Capital = capital, TaxaComercialPct = taxa, TaxaMaximaPct = regras.V(CodigosParametros.TaxaComercialMaxPct),
            AcumuladoCelula = acumulado.Where(a => a.CelulaCodigo == celula).Sum(a => a.Capital), LimiteCelula = regras.V(CodigosParametros.AcumulacaoCelulaAoa),
            AcumuladoRegiao = acumulado.Where(a => a.Provincia == provincia).Sum(a => a.Capital), LimiteRegiao = regras.V(CodigosParametros.AcumulacaoRegiaoAoa)
        };
    }

    private static (TabelaIndice Tabela, IndicadoresRisco Indicadores, DecomposicaoPremio Premio)? Reduzir(RegrasSeguro regras, ResultadoRisco risco,
        decimal capital, RegrasPremio rp, IReadOnlyList<AjustePremio> ajustes)
    {
        for (var pontos = PrimeiraReducaoSeca; pontos < regras.Tabela.Seca.Last().LimitePct; pontos += PassoReducaoSeca)
        {
            var tabela = regras.Tabela.ComSecaReduzida(pontos);
            var ind = RiscoCalculator.Calcular(risco.Serie, tabela, regras.NormalInicio, regras.NormalFim)!;
            var premio = PremioCalculator.Calcular(capital, ind.PerdaEsperada, ind.DesvioPadrao, rp, ajustes);
            if (!premio.AcimaDaTaxaMaxima) return (tabela, ind, premio);
        }
        return null;
    }

    /// <summary>Ajustes de subscrição ligados pelo Gestor e que se aplicam a esta parcela. Vazio por omissão.</summary>
    private async Task<IReadOnlyList<AjustePremio>> AjustesAsync(RegrasSeguro r, CreateCotacaoRequest request, Parcela parcela, GeometriaParcela geo, CancellationToken ct)
    {
        var l = new List<AjustePremio>();
        if (r.Ligado(CodigosParametros.AjusteAguaActivo) && request.FonteAgua)
            l.Add(new("AGUA", "fonte de água declarada", r.V(CodigosParametros.AjusteAguaFactor)));
        if (r.Ligado(CodigosParametros.AjusteAptidaoActivo) && camadas.AptidaoMilho(geo.Latitude, geo.Longitude) is "Muito boa")
            l.Add(new("APTIDAO", "aptidão do solo muito boa (GGPEN)", r.V(CodigosParametros.AjusteAptidaoFactor)));
        if (r.Ligado(CodigosParametros.AjusteNdviActivo)
            && (await dadosQualidade.ListIndicesAsync(parcela.Id, null, null, null, ct)).MaxBy(i => i.Data) is { } ndvi && ndvi.Valor >= r.V(CodigosParametros.AjusteNdviMinimo))
            l.Add(new("NDVI", $"vigor da vegetação (NDVI {ndvi.Valor:0.00} a {ndvi.Data.ToData()})", r.V(CodigosParametros.AjusteNdviFactor)));
        return l;
    }

    private async Task<ProdutoSeguro?> ProdutoAsync(Guid? id, Cultura cultura, Provincia provincia, CancellationToken ct)
    {
        if (id is not { } pid) return await produtos.GetActiveByCulturaRegiaoAsync(cultura, CatalogoProvincias.Obter(provincia).RegiaoCodigo, ct);
        var p = await produtos.GetByIdAsync(pid, ct) ?? throw new NotFoundException("Produto não encontrado.");
        if (!p.Activo)
            throw new ValidacaoException(ProdutoInvalido, "produtoId", $"A versão {p.Versao} de {p.Nome} já não está publicada.");
        if (p.Cultura != cultura)
            throw new ValidacaoException(ProdutoInvalido, "produtoId", $"O produto {p.Nome} é de {p.Cultura.GetDescription()}, não de {cultura.GetDescription()}.");
        return p;
    }

    /// <summary>
    /// Qual das culturas da parcela se segura: a indicada (id ou cultura), senão a principal. A percentagem é a da campanha mais recente
    /// registada; parcelas antigas sem culturas registadas contam a 100 %.
    /// </summary>
    private async Task<CulturaSegurada> EscolherCulturaAsync(Parcela parcela, CreateCotacaoRequest request, CancellationToken ct)
    {
        var itens = (await parcelaCulturas.ListByParcelasAsync([parcela.Id], null, ct)).OrderByDescending(i => i.Campanha, StringComparer.Ordinal).ToList();
        if (request.ParcelaCulturaId is { } id && id != Guid.Empty)
        {
            var pc = itens.FirstOrDefault(i => i.Id == id) ?? throw new NotFoundException("Esta cultura não pertence a esta parcela.");
            return new(pc.Id, pc.Cultura, pc.PercentagemArea);
        }
        var cultura = request.Cultura ?? parcela.Cultura;
        if (itens.FirstOrDefault(i => i.Cultura == cultura) is { } item) return new(item.Id, item.Cultura, item.PercentagemArea);
        if (request.Cultura is not null && (itens.Count > 0 || cultura != parcela.Cultura))
            throw new DomainException($"A parcela não tem {cultura.GetDescription()}. Acrescente-a às culturas da parcela.");
        return new(null, cultura, 100m);
    }

    private static CotacaoInterna SemCondicoes(IReadOnlyList<CondicaoSubscricao> condicoes, Parcela parcela, CulturaSegurada cultura, AreaResponse area, CreateCotacaoRequest request) =>
        new(new CotacaoResponse(false, CondicoesSubscricao.Falhas(condicoes).Select(c => c.Mensagem).ToList(), condicoes, parcela.Id, cultura.Cultura,
            cultura.Cultura.GetDescription(), cultura.ParcelaCulturaId, cultura.PercentagemArea, area.Hectares, area, null, null, null, null, null, null, [],
            0m, 0m, null, null, request.Alternativa, [], AvisoRiscoBase(null), []), cultura, null, null, []);

    internal static ReferenciaResponse ToResponse(ReferenciaClima r, ResultadoRisco risco) =>
        new(r.Codigo, r.Nome, r.Tipo, r.Latitude, r.Longitude, r.DistanciaKm, r.Virtual, r.Motivo, "sugerido pelo sistema", risco.FontePrincipal,
            risco.Confirmacao.Texto, risco.Confirmacao.Estado);

    internal static RiscoResponse ToResponse(IndicadoresRisco i, ResultadoRisco r) =>
        new(i.PerdaEsperada, i.DesvioPadrao, i.Frequencia, i.AnosComPagamento, i.AnosTotal, i.PiorAno.Ano, i.PiorAno.Mm, i.PiorAno.Taxa, Frase(i),
            r.Lambda, r.LambdaMotivo, r.SerieCompletada, r.Estado, r.Estado.GetDescription(), i.PercentisMm, i.Anos);

    internal static string Frase(IndicadoresRisco i) => i.AnosComPagamento == 0
        ? $"Em {i.AnosTotal} anos, nunca teria recebido nada: a chuva ficou sempre dentro do normal."
        : $"Em {i.AnosComPagamento} de {i.AnosTotal} anos teria recebido algo; o pior ano foi {i.PiorAno.Ano}.";

    internal static string AvisoRiscoBase(ReferenciaClima? r) =>
        $"Este seguro paga conforme a chuva medida {(r is null ? "numa estação ou por satélite" : r.EhEstacao ? $"na {r.Nome}, a {r.DistanciaKm:0.#} km" : "pelo satélite CHIRPS numa área de cerca de 5 km à volta da lavra")}, " +
        "e não a chuva que cai exactamente na sua lavra. Por isso pode ter perdas e não receber, ou receber sem ter perdas.";
}
