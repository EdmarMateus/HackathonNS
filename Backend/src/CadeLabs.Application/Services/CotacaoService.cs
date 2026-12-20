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
    private const string AjusteAgua = "AGUA";
    private const decimal PassoReducaoSeca = 5m, PrimeiraReducaoSeca = 10m;

    public async Task<CotacaoResponse> CreateAsync(CreateCotacaoRequest request, CancellationToken ct) => (await CotarAsync(request, ct)).Resposta;

    public async Task<CotacaoInterna> CotarAsync(CreateCotacaoRequest request, CancellationToken ct)
    {
        var parcela = await parcelas.GetByIdAsync(request.ParcelaId, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        var fazenda = await fazendas.GetByIdAsync(parcela.FazendaId, ct) ?? throw new NotFoundException("Fazenda não encontrada.");
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        var cultura = await EscolherCulturaAsync(parcela, request, ct);
        var factos = await MedirAsync(parcela, fazenda, cultura.Cultura, regras, ct);
        // A.1: conta a área validada, a menor entre a declarada e a medida no mapa.
        var area = AreaMapper.Fraccao(AreaValidada(factos), parcela.AreaUnidade, cultura.PercentagemArea);

        if (CondicoesSubscricao.Falhas(CondicoesSubscricao.Avaliar(factos)).Any(c => c.Codigo is CondicoesSubscricao.Cultura or CondicoesSubscricao.Aptidao or CondicoesSubscricao.Vegetacao)
            || factos.Provincia is not { } provincia || regras.Periodo(cultura.Cultura, provincia) is not { } definicao || regras.CustoPorHa(cultura.Cultura) is not { } custo)
            return SemCondicoes(CondicoesSubscricao.Avaliar(factos), factos, parcela, cultura, area, request);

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
        var explicacao = $"{area.Hectares.ToArea()} ha (área validada) × {custo.ToValor()} Kz/ha (custo de produção) = {padrao.ToValor()} Kz";
        var alternativas = new List<AlternativaResponse>();
        IReadOnlyList<SugestaoPremioResponse> sugestoes = [];
        DecomposicaoPremio? premio = null;
        var tabela = regras.Tabela;
        var ind = risco.Indicadores;
        var capital = request.Capital ?? padrao;
        if (ind is not null)
        {
            var rp = regras.Premio(risco.Lambda);
            var ajustes = await AjustesAsync(regras, request, parcela, cultura.Cultura, geo, ct);
            var basePadrao = PremioCalculator.Calcular(padrao, ind.PerdaEsperada, ind.DesvioPadrao, rp, ajustes);
            premio = PremioCalculator.Calcular(capital, ind.PerdaEsperada, ind.DesvioPadrao, rp, ajustes);
            if (basePadrao.AcimaDaTaxaMaxima)
            {
                var normal = ind.NormalMm;
                var ind0 = ind;
                // (a) Sem o excesso de chuva: PE, σ e prémio recalculados só com a seca. Se a taxa continuar acima do máximo mostra-se, mas não se vende.
                var soSeca = regras.Tabela.SoSeca();
                var indSeca = RiscoCalculator.Calcular(risco.Serie, soSeca, regras.NormalInicio, regras.NormalFim)!;
                var premioSeca = PremioCalculator.Calcular(padrao, indSeca.PerdaEsperada, indSeca.DesvioPadrao, rp, ajustes);
                alternativas.Add(new(AlternativaPremio.SoSeca, AlternativaPremio.SoSeca.GetDescription(),
                    "Mantém o capital e os limites de seca, mas deixa de receber quando chove demais.",
                    padrao, CondicoesApolice.LimitesDe(soSeca, normal, padrao), premioSeca.PremioComercial, premioSeca.APagar, Taxa(premioSeca, padrao))
                {
                    Vendavel = !premioSeca.AcimaDaTaxaMaxima, PoupancaAoa = basePadrao.APagar - premioSeca.APagar, AnosComPagamento = indSeca.AnosComPagamento, EmTroca = EmTroca(ind0, indSeca,
                        "O preço não baixa: nos anos passados nunca choveu o bastante para o excesso pagar, por isso essa parte já não pesava na conta.")
                });
                if (request.Alternativa == AlternativaPremio.SoSeca)
                    (tabela, ind, premio) = (soSeca, indSeca, PremioCalculator.Calcular(capital, indSeca.PerdaEsperada, indSeca.DesvioPadrao, rp, ajustes));
                // (b) Limites de seca mais baixos, de 5 em 5 pontos, até a taxa caber.
                if (Reduzir(regras, risco, padrao, rp, ajustes) is { } b)
                {
                    alternativas.Add(new(AlternativaPremio.LimitesReduzidos, AlternativaPremio.LimitesReduzidos.GetDescription(),
                        $"Mantém o capital, mas a seca ligeira só conta abaixo de {b.Tabela.Seca.First().LimitePct:0.##} % da normal (em vez de {regras.Tabela.Seca.First().LimitePct:0.##} %). Recebe menos vezes.",
                        padrao, CondicoesApolice.LimitesDe(b.Tabela, normal, padrao), b.Premio.PremioComercial, b.Premio.APagar, Taxa(b.Premio, padrao))
                        { PoupancaAoa = basePadrao.APagar - b.Premio.APagar, AnosComPagamento = b.Indicadores.AnosComPagamento, EmTroca = EmTroca(ind0, b.Indicadores, "Nos anos passados teria recebido o mesmo número de vezes.") });
                    if (request.Alternativa == AlternativaPremio.LimitesReduzidos)
                        (tabela, ind, premio) = (b.Tabela, b.Indicadores, PremioCalculator.Calcular(capital, b.Indicadores.PerdaEsperada, b.Indicadores.DesvioPadrao, rp, ajustes));
                }
            }
            // Sugere-se, entre as que se vendem, a que teria pago em mais anos; com igual número, a mais barata.
            var sugerida = alternativas.Where(a => a.Vendavel).OrderByDescending(a => a.AnosComPagamento).ThenBy(a => a.APagar).FirstOrDefault();
            alternativas = [.. alternativas.Select(a => a with { Sugerida = a == sugerida })];
            sugestoes = Sugestoes(regras, risco, ind, capital, premio, rp, ajustes, parcela, request.FonteAgua);
            if (request.Alternativa != AlternativaPremio.Nenhuma && alternativas.All(a => a.Codigo != request.Alternativa))
                throw new ValidacaoException(AlternativaInvalida, "alternativa", "Esta alternativa só existe quando o prémio passa o máximo e ela o resolve.");
            if (capital < padrao) explicacao += $"; capital escolhido: {capital.ToValor()} Kz";
        }

        // A.4
        factos = await ComCapitalAsync(factos, regras, risco, ini, provincia, Celula(geo), capital, premio is null ? 0m : Taxa(premio, capital), null, ct);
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
            FonteConfirmacao, risco.Confirmacao.Estado, Contingencia, new(produto.Id, produto.Versao, risco.VersaoParametros, risco.VersaoDados))
        {
            FonteComparacao = risco.Confirmacao.Fonte, Terreno = factos.Terreno
        };

        var resposta = new CotacaoResponse(falhas.Count == 0, falhas, condicoes, parcela.Id, cultura.Cultura, cultura.Cultura.GetDescription(),
            cultura.ParcelaCulturaId, cultura.PercentagemArea, area.Hectares, area, campanha,
            produto is null ? null : new(produto.Id, produto.Nome, produto.Versao),
            new(ini, fim, campanha, ini.AddDays(-regras.FechoDias), definicao.Nota), ToResponse(referencia, risco), ind is null ? null : ToResponse(ind, risco),
            ind is null ? null : Arredondamento.Mm(ind.NormalMm), limites, capital, padrao, explicacao, premio, request.Alternativa, alternativas,
            AvisoRiscoBase(referencia), RegrasParametro.Avisos(usados))
        {
            AreaDeclaradaHa = factos.AreaDeclaradaHa, AreaMedidaHa = factos.AreaMedidaHa, Terreno = factos.Terreno,
            SinalGgpn = SinalGgpnCalculator.PorDeterminar(camadas.Agroclima(geo.Latitude, geo.Longitude), "A campanha ainda não começou: não há evento do INAMET para confirmar."),
            ComoPagarMenos = sugestoes
        };
        return new(resposta, cultura, produto, digital, usados);
    }

    public async Task<IReadOnlyList<CondicaoSubscricao>> ReverAsync(Proposta p, bool aceites, bool pago, CancellationToken ct)
    {
        var parcela = await parcelas.GetByIdAsync(p.ParcelaId, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        var fazenda = await fazendas.GetByIdAsync(parcela.FazendaId, ct) ?? throw new NotFoundException("Fazenda não encontrada.");
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        var factos = (await MedirAsync(parcela, fazenda, p.Cultura, regras, ct)) with { CondicoesAceites = aceites, PremioPago = pago };
        if (factos.Provincia is not { } provincia || regras.Periodo(p.Cultura, provincia) is not { } definicao || regras.CustoPorHa(p.Cultura) is not { } custo
            || CondicoesApolice.Ler(p.CondicoesJson) is not { } c || Geometria(parcela, fazenda) is not { } geo)
            return CondicoesSubscricao.Avaliar(factos with { TemParametros = false });
        var referencia = await referencias.EscolherAsync(geo.Latitude, geo.Longitude, provincia, regras, ct);
        var risco = await calculoRisco.CalcularAsync(referencia, p.Cultura, definicao.Periodo, regras, ct);
        var padrao = custo * c.Parcela.AreaSeguradaHa;
        // O preço é o da proposta; o resto volta a medir-se hoje. As propostas antigas de "capital mais baixo" mediam-se pelo capital-padrão.
        factos = await ComCapitalAsync(factos, regras, risco, c.PeriodoInicio, provincia, Celula(geo), p.Capital,
            Taxa(c.Premio, c.Alternativa == AlternativaPremio.CapitalReduzido ? padrao : p.Capital), p.Id, ct);
        // O tecto da taxa também é o da proposta: baixá-lo hoje não pode anular um preço já dado ao cliente.
        return CondicoesSubscricao.Avaliar(factos with { TaxaMaximaPct = c.Premio.TaxaMaximaPct });
    }

    /// <summary>Regras de contingência (A.7) que ficam escritas na apólice.</summary>
    internal static readonly IReadOnlyList<string> Contingencia =
    [
        "Até 10 % de dias em falta e nenhuma falha acima de 5 dias seguidos: completa-se com a estimativa de satélite calibrada. Acima de 25 % de dias preenchidos, decide um Operador.",
        "Valores negativos, acima de 300 mm num dia ou incoerentes com as estações vizinhas ficam em quarentena até o INAMET confirmar.",
        "Sem dados consolidados até 10 dias depois do fim do período, espera-se até 30 dias; depois usa-se o CHIRPS em substituição do INAMET, com validação de um Operador.",
        "Se o CHIRPS der outro nível e o índice diferir 10 pontos ou mais do INAMET, não há pagamento automático: prevalece a fonte principal validada pelo INAMET.",
        "Se o GGPN (SPI-3, chuva em % do normal e NDVI) não concordar com o evento medido pelo INAMET, um Operador analisa o caso antes da decisão.",
        "A decisão usa os dados da data de decisão; revisões posteriores não alteram indemnizações pagas, salvo erro material ou fraude.",
        "Os dados do GGPN nunca alteram o valor da indemnização."
    ];

    /// <summary>Papel do GGPN (A.5): confirma o evento e o terreno; não muda o valor.</summary>
    internal const string FonteConfirmacao = "GGPN (SPI-3, chuva em % do normal e NDVI)";

    /// <summary>O que se marcou no mapa; sem isso, as coordenadas GPS da fazenda contam como ponto. Nulo sem nenhum dos dois.</summary>
    internal static GeometriaParcela? Geometria(Parcela p, Fazenda f) =>
        p.GeometriaGeoJson is { } g ? GeometriaParcela.Ler(g)
        : f.Localizacao is { Latitude: { } lat, Longitude: { } lon } ? GeometriaParcela.DePonto(lat, lon) : null;

    private static string Celula(GeometriaParcela g) => Models.FonteChuva.Celula(g.Latitude, g.Longitude, ReferenciaService.PassoCelula).Codigo;
    /// <summary>Taxa real: o que se paga pelo risco, em % do capital seguro.</summary>
    private static decimal Taxa(DecomposicaoPremio p, decimal capital) =>
        capital <= 0 ? 0m : Math.Round((p.PremioComercial + p.ValorAjustes) / capital * 100m, 2, MidpointRounding.AwayFromZero);

    private static decimal AreaValidada(FactosSubscricao f) => f.AreaMedidaHa is { } m && m < f.AreaDeclaradaHa ? m : f.AreaDeclaradaHa;

    private async Task<FactosSubscricao> MedirAsync(Parcela parcela, Fazenda fazenda, Cultura cultura, RegrasSeguro regras, CancellationToken ct)
    {
        var agricultor = await agricultores.GetByIdAsync(fazenda.AgricultorId, ct);
        var geo = Geometria(parcela, fazenda);
        var provincia = geo is null ? null : camadas.ProvinciaEm(geo.Latitude, geo.Longitude);
        return new FactosSubscricao
        {
            ClienteIdentificado = !string.IsNullOrWhiteSpace(agricultor?.Nome) && !string.IsNullOrWhiteSpace(agricultor.Nif),
            TemLocalizacao = geo is not null, TemPoligono = geo?.EhPoligono ?? false,
            Provincia = provincia is { } p && CatalogoProvincias.Suportada(p) ? p : null,
            CulturaNome = cultura.GetDescription(), CulturaActiva = CatalogoCulturas.Suportada(cultura),
            PctSoloAptoProvincia = provincia is { } q ? camadas.PctSoloApto(cultura, q) : 0m, AptidaoProvinciaMinPct = regras.AptidaoProvinciaMinPct,
            Terreno = geo is null || provincia is null ? null : TerrenoCalculator.Medir(geo, cultura, camadas),
            AptidaoMinPct = regras.AptidaoParcelaMinPct, NdviMinimo = regras.NdviMinimo,
            AreaDeclaradaHa = parcela.AreaHectares, AreaMedidaHa = geo?.AreaHa
        };
    }

    private async Task<FactosSubscricao> ComCapitalAsync(FactosSubscricao f, RegrasSeguro regras, ResultadoRisco risco, DateOnly inicio, Provincia provincia,
        string celula, decimal capital, decimal taxa, Guid? propostaId, CancellationToken ct)
    {
        var acumulado = await riscos.AcumulacaoAsync(inicio, propostaId, ct);
        return f with
        {
            TemParametros = true, ToleranciaAreaPct = regras.V(CodigosParametros.AreaToleranciaPct), EstadoRisco = risco.Estado, NotaRisco = risco.Nota,
            TemSegundaFonte = risco.Confirmacao.Estado != EstadoConfirmacao.Indisponivel,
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

    /// <summary>O que se perde com a alternativa, medido nos mesmos anos passados; <paramref name="igual"/> quando nada muda.</summary>
    private static string EmTroca(IndicadoresRisco padrao, IndicadoresRisco alternativa, string igual) =>
        alternativa.PerdaEsperada == padrao.PerdaEsperada ? igual
        : alternativa.AnosComPagamento == padrao.AnosComPagamento ? "Nos anos passados teria recebido as mesmas vezes, mas menos dinheiro em algumas."
        : $"Nos {padrao.AnosTotal} anos passados teria recebido {Vezes(alternativa.AnosComPagamento)}, em vez de {Vezes(padrao.AnosComPagamento)}. Nos outros anos maus ficava sem receber.";

    private static string Vezes(int n) => n == 1 ? "1 vez" : $"{n} vezes";

    /// <summary>Formas de baixar o valor a pagar e o que cada uma custa. Não muda nenhuma regra: só explica a conta.</summary>
    private static IReadOnlyList<SugestaoPremioResponse> Sugestoes(RegrasSeguro regras, ResultadoRisco risco, IndicadoresRisco ind, decimal capital,
        DecomposicaoPremio premio, RegrasPremio rp, IReadOnlyList<AjustePremio> ajustes, Parcela parcela, bool comAgua)
    {
        var l = new List<SugestaoPremioResponse>();
        var metade = PremioCalculator.Calcular(Arredondamento.Aoa(capital / 2m), ind.PerdaEsperada, ind.DesvioPadrao, rp, ajustes);
        if (metade.APagar < premio.APagar)
            l.Add(new("Segurar só uma parte", $"Se segurar metade ({metade.Capital.ToValor()} Kz), paga {metade.APagar.ToValor()} Kz. Se houver seca, também recebe metade. "
                + $"A percentagem do prémio não muda{(premio.AcimaDaTaxaMaxima ? ", por isso só isto não chega para o seguro se poder vender" : "")}.", metade.APagar));

        var agua = parcela.FonteAgua is { } f && f != TipoFonteAgua.SoChuva ? f.GetDescription().ToLowerInvariant() : null;
        var desconto = ajustes.FirstOrDefault(a => a.Codigo == AjusteAgua);
        l.Add(desconto is not null ? new("Água perto da lavra", $"Já entrou na conta: o prémio foi multiplicado por {desconto.Factor.ToFraccao()}.", null)
            : agua is not null || comAgua ? new("Água perto da lavra", $"Indicou que tem água perto{(agua is null ? "" : $" ({agua})")}. Serve para regar quando a chuva falhar, mas hoje não baixa o prémio: o seguro paga pela chuva medida e a NOSSA ainda não definiu um desconto.", null)
            : new("Água perto da lavra", "Se tiver rio, poço ou furo perto, indique-o na parcela. Ajuda a salvar a colheita, mas hoje ainda não baixa o prémio.", null));

        // Com outra fonte de chuva mais segura, o λ desce do prudente para o normal (A.3).
        var lambda = regras.V(CodigosParametros.LambdaPadrao);
        if (risco.Lambda > lambda)
        {
            var medida = PremioCalculator.Calcular(capital, ind.PerdaEsperada, ind.DesvioPadrao, regras.Premio(lambda), ajustes);
            l.Add(new("Onde se mede a chuva", $"O prémio leva uma margem maior porque {risco.LambdaMotivo}. Com uma estação medida a menos de {regras.V(CodigosParametros.ReferenciaRaioKm):0} km, "
                + $"na mesma zona e com a mesma chuva, seria cerca de {medida.APagar.ToValor()} Kz. Não depende de si: muda quando o INAMET tiver uma estação perto.", null));
        }
        return l;
    }

    /// <summary>Ajustes de subscrição ligados pelo Gestor e que se aplicam a esta parcela. Vazio por omissão.</summary>
    private async Task<IReadOnlyList<AjustePremio>> AjustesAsync(RegrasSeguro r, CreateCotacaoRequest request, Parcela parcela, Cultura cultura, GeometriaParcela geo, CancellationToken ct)
    {
        var l = new List<AjustePremio>();
        if (r.Ligado(CodigosParametros.AjusteAguaActivo) && request.FonteAgua)
            l.Add(new(AjusteAgua, "fonte de água declarada", r.V(CodigosParametros.AjusteAguaFactor)));
        if (r.Ligado(CodigosParametros.AjusteAptidaoActivo) && camadas.Aptidao(cultura, geo.Latitude, geo.Longitude)?.Classe is "Muito boa")
            l.Add(new("APTIDAO", "aptidão do solo muito boa (GGPN)", r.V(CodigosParametros.AjusteAptidaoFactor)));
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

    private static CotacaoInterna SemCondicoes(IReadOnlyList<CondicaoSubscricao> condicoes, FactosSubscricao factos, Parcela parcela, CulturaSegurada cultura, AreaResponse area, CreateCotacaoRequest request) =>
        new(new CotacaoResponse(false, CondicoesSubscricao.Falhas(condicoes).Select(c => c.Mensagem).ToList(), condicoes, parcela.Id, cultura.Cultura,
            cultura.Cultura.GetDescription(), cultura.ParcelaCulturaId, cultura.PercentagemArea, area.Hectares, area, null, null, null, null, null, null, [],
            0m, 0m, null, null, request.Alternativa, [], AvisoRiscoBase(null), [])
            { AreaDeclaradaHa = factos.AreaDeclaradaHa, AreaMedidaHa = factos.AreaMedidaHa, Terreno = factos.Terreno }, cultura, null, null, []);

    internal static ReferenciaResponse ToResponse(ReferenciaClima r, ResultadoRisco risco) =>
        new(r.Codigo, r.Nome, r.Tipo, r.Latitude, r.Longitude, r.DistanciaKm, r.Virtual, r.Motivo, "sugerido pelo sistema", risco.FontePrincipal,
            FonteConfirmacao, risco.Confirmacao.Estado) { ComparacaoHistorica = risco.Confirmacao.Texto };

    internal static RiscoResponse ToResponse(IndicadoresRisco i, ResultadoRisco r) =>
        new(i.PerdaEsperada, i.DesvioPadrao, i.Frequencia, i.AnosComPagamento, i.AnosTotal, i.PiorAno.Ano, i.PiorAno.Mm, i.PiorAno.Taxa, Frase(i),
            r.Lambda, r.LambdaMotivo, r.SerieCompletada, r.Estado, r.Estado.GetDescription(), i.PercentisMm, i.Anos)
            { AnosExcluidos = r.Serie.Where(a => a.Mm is null).Select(a => a.Ano).ToList() };

    internal static string Frase(IndicadoresRisco i) => i.AnosComPagamento == 0
        ? $"Em {i.AnosTotal} anos com dados, nunca teria recebido nada: a chuva ficou sempre dentro do normal."
        : $"Em {i.AnosComPagamento} de {i.AnosTotal} anos com dados teria recebido algo; o pior ano foi {i.PiorAno.Ano}.";

    internal static string AvisoRiscoBase(ReferenciaClima? r) =>
        $"Este seguro paga conforme a chuva medida {(r is null ? "numa estação ou por satélite" : r.EhEstacao ? $"na {r.Nome}, a {r.DistanciaKm:0.#} km" : "pelo satélite CHIRPS (não há estação INAMET perto) numa área de cerca de 5 km à volta da lavra")}, " +
        "e não a chuva que cai exactamente na sua lavra. Por isso pode ter perdas e não receber, ou receber sem ter perdas.";
}
