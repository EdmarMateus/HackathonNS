using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>
/// Parâmetros actuariais iniciais. Idempotente: só insere os códigos que faltam e nunca altera um valor já gravado
/// (uma alteração faz-se por PUT /api/v1/parametros/{codigo}, com motivo e auditoria).
/// </summary>
public static class ParametrosActuariaisSeed
{
    private const string Origem = "Proposta CADE Labs (P1d), sem calibração";
    private const string Pendente =
        " Valor de partida escolhido para o hackathon, não medido: a NOSSA confirma ou corrige antes de uso real (estado Provisório).";

    public static IReadOnlyList<ParametroActuarial> Iniciais =>
    [
        Gate(CodigosParametros.GateViesMaxMm, "Viés médio máximo, em valor absoluto, de uma fonte face à referência, para sair de sombra.",
            3.0m, "mm/pêntada", "Cerca de 10% de uma pêntada húmida típica de 30 mm."),
        Gate(CodigosParametros.GateEamMaxMm, "Erro absoluto médio máximo de uma fonte face à referência, para sair de sombra.",
            10.0m, "mm/pêntada", "Da ordem do erro publicado de produtos de satélite contra estações em pêntadas; a medir em Angola."),
        Gate(CodigosParametros.GateCorrelacaoMin, "Correlação de Pearson mínima entre a fonte e a referência, por pêntada.",
            0.70m, "adimensional", "Concordância forte na variação de pêntada para pêntada."),
        Gate(CodigosParametros.GateCompletudeMinPct, "Completude mínima: percentagem de pares local × pêntada com as duas fontes.",
            80m, "%", "Com menos de 80% de pares, as estatísticas dependem demasiado de quais pêntadas faltam."),
        Gate(CodigosParametros.GatePentadasMin, "Número mínimo de pares local × pêntada comparados (N).",
            36m, "pêntadas", "Uma estação chuvosa (cerca de 6 meses) num local.")
    ];

    private const string PorConfirmar = " Por confirmar com a NOSSA (estado Provisório).";

    /// <summary>Mínimos da cobertura por província (P1g). Provisórios: valores de partida, por confirmar com a NOSSA.</summary>
    public static IReadOnlyList<ParametroActuarial> Cobertura =>
    [
        Provisorio(CodigosParametros.CoberturaSerieAnosMin, "Anos de série mínimos de uma estação validada para a província contar como estação parcial.",
            10m, "anos", 1m, 100m, "Dez anos dão uma normal grosseira por pêntada; a normal da OMM usa 30."),
        Provisorio(CodigosParametros.CoberturaCompletudeMinPct, "Completude mínima da série dessa estação (dias com valor ÷ dias do período).",
            80m, "%", 0m, 100m, "O mesmo limiar do gate de homologação das fontes."),
        Provisorio(CodigosParametros.CoberturaRaioEstacaoKm, "Distância máxima da lavra à estação mais próxima que conta para a cobertura.",
            50m, "km", 1m, 500m, "A chuva de uma estação representa mal uma lavra a mais de algumas dezenas de quilómetros."),
        Provisorio(CodigosParametros.CoberturaSuspeitosMaxPct, "Percentagem de observações Suspeito acima da qual a estação junta um alerta de qualidade.",
            5m, "%", 0m, 100m, "Alguns zeros suspeitos são normais; muitos indicam falta codificada como zero."),
        Provisorio(CodigosParametros.CoberturaMinimaProduto, "Estado de cobertura mínimo para vender (1 Sem dados, 2 Só grelha, 3 Estação parcial, 4 Calibrada).",
            3m, "nível", 1m, 4m, "Estação parcial para a demonstração: só se vende onde há uma estação validada com série."),
        Provisorio(CodigosParametros.CoberturaAceitaSoGrelha, "Vender também onde só há grelha (1 = sim, 0 = não), mesmo que o mínimo peça estação.",
            0m, "sim/não", 0m, 1m, "Não por omissão: com só grelha o resultado é Preliminar e o risco de base é alto.")
    ];

    private static ParametroActuarial Provisorio(string codigo, string descricao, decimal valor, string unidade, decimal min, decimal max, string razao)
    {
        var p = Gate(codigo, descricao, valor, unidade, razao);
        p.Justificacao = razao + PorConfirmar;
        p.ValorMin = min;
        p.ValorMax = max;
        return p;
    }

    private static ParametroActuarial Gate(string codigo, string descricao, decimal valor, string unidade, string razao) => new()
    {
        Codigo = codigo,
        Descricao = descricao,
        Valor = valor,
        Unidade = unidade,
        Escopo = EscopoParametro.Global,
        Estado = EstadoParametro.Provisorio,
        Origem = Origem,
        Justificacao = razao + Pendente,
        Versao = 1,
        ValidoDe = new DateOnly(2026, 1, 1)
    };

    private const string PorEscrever = "Por escrever: valor de exemplo para a demonstração, sem fonte. A NOSSA fornece o oficial (com referência) ou sai do backtest (com método e período).";

    /// <summary>
    /// Catálogo do P3a: todos os números do produto, Ilustrativos e com a justificação por escrever.
    /// Os valores são só de exemplo [DEMO]; ValorMin/ValorMax são os limites aceites na importação.
    /// </summary>
    public static IReadOnlyList<ParametroActuarial> Catalogo
    {
        get
        {
            var l = new List<ParametroActuarial>
            {
                Ilustrativo(CodigosParametros.NormalAnoInicio, "Primeiro ano do período de referência da normal climatológica.", 1991m, "ano", 1900m, 2100m),
                Ilustrativo(CodigosParametros.NormalAnoFim, "Último ano do período de referência da normal climatológica.", 2020m, "ano", 1900m, 2100m),
                Ilustrativo(CodigosParametros.NormalPercentil, "Estatística da normal, em percentil (50 = mediana).", 50m, "percentil", 0m, 100m),
            };
            l.AddRange(
            [
                Ilustrativo(CodigosParametros.CapitalMinAoa, "Capital seguro mínimo por apólice.", 50_000m, "AOA", 0m, null),
                Ilustrativo(CodigosParametros.CapitalMaxAoa, "Capital seguro máximo por apólice.", 10_000_000m, "AOA", 0m, null),
                Ilustrativo(CodigosParametros.CotacaoValidadeDias, "Dias em que uma cotação se mantém válida.", 15m, "dias", 1m, 365m),
                Ilustrativo(CodigosParametros.DadosCompletudeMinPct, "Percentagem mínima de dias com leitura para decidir uma fase.", 80m, "%", 0m, 100m),
                Ilustrativo(CodigosParametros.DadosAtrasoMaxDias, "Atraso máximo dos dados antes de o caso passar a dados insuficientes.", 10m, "dias", 0m, 365m),
                Ilustrativo(CodigosParametros.ChuvaTetoDiarioMm, "Chuva diária máxima contada (acima disto conta o teto).", 150m, "mm", 0m, 1000m),
                Ilustrativo(CodigosParametros.FontesToleranciaMm, "Diferença máxima entre fontes antes de pedir revisão.", 10m, "mm", 0m, 1000m),
                Ilustrativo(CodigosParametros.MargemErroFonteMm, "Margem de erro de uma fonte numa região (valor por omissão).", 5m, "mm", 0m, 1000m),
                Ilustrativo(CodigosParametros.AprovacaoAutomaticaLimiarAoa, "Indemnizações acima deste valor precisam de autorização de um funcionário.", 1_000_000m, "AOA", 0m, null),
                Ilustrativo(CodigosParametros.VegetacaoAnomaliaLimiar, "Anomalia de vegetação (NDVI face à normal) a partir da qual se sinaliza o caso.", -0.15m, "adimensional", -1m, 1m)
            ]);
            return l;
        }
    }

    private static ParametroActuarial Ilustrativo(string codigo, string descricao, decimal valor, string unidade, decimal? min, decimal? max) => new()
    {
        Codigo = codigo,
        Descricao = descricao,
        Valor = valor,
        Unidade = unidade,
        Escopo = EscopoParametro.Global,
        Estado = EstadoParametro.Ilustrativo,
        OrigemTipo = OrigemParametro.EquipaCadeLabs,
        Origem = "Exemplo CADE Labs (P3a) [DEMO]",
        Justificacao = PorEscrever,
        Versao = 1,
        ValidoDe = new DateOnly(2026, 1, 1),
        ValorMin = min,
        ValorMax = max
    };

    /// <summary>Parâmetros do Anexo A (A.1 a A.5). Valores do anexo, estado Provisório até a NOSSA os validar.</summary>
    public static IReadOnlyList<ParametroActuarial> AnexoA
    {
        get
        {
            const string calibrar = " A calibrar com o INAMET e os serviços agrícolas da província.";
            var l = new List<ParametroActuarial>();
            void P(string codigo, string descricao, decimal valor, string unidade, decimal? min, decimal? max, string seccao, string nota = "")
            {
                var p = Ilustrativo(codigo, descricao, valor, unidade, min, max);
                p.Estado = EstadoParametro.Provisorio;
                p.Origem = $"Anexo A ({seccao})";
                p.Justificacao = $"Valor do Anexo A, secção {seccao}.{nota}";
                l.Add(p);
            }
            void Periodo(Provincia prov, string nome, decimal ini, decimal fim, string nota)
            {
                P(CodigosParametros.PeriodoInicio(Cultura.Milho, prov), $"Milho, {nome}: primeiro dia do período de cobertura (MMDD).", ini, "MMDD", 101m, 1231m, "A.1", nota);
                P(CodigosParametros.PeriodoFim(Cultura.Milho, prov), $"Milho, {nome}: último dia do período de cobertura (MMDD).", fim, "MMDD", 101m, 1231m, "A.1", nota);
            }
            Periodo(Provincia.Huila, "Huíla", 1101m, 331m, "");
            Periodo(Provincia.CuanzaSul, "Cuanza-Sul", 1101m, 331m, calibrar);
            Periodo(Provincia.IcoloEBengo, "Icolo e Bengo", 1115m, 415m, calibrar);
            P(CodigosParametros.CustoProducaoHa(Cultura.Milho), "Milho: custo de produção por hectare (dá o capital seguro).", 250_000m, "AOA/ha", 1m, null, "A.3");

            P(CodigosParametros.LambdaPadrao, "λ: peso do desvio-padrão no prémio de risco.", 0.30m, "adimensional", 0m, 2m, "A.3");
            P(CodigosParametros.LambdaPrudente, "λ com série curta ou completada por satélite.", 0.40m, "adimensional", 0m, 2m, "A.2 e A.3");
            P(CodigosParametros.LambdaAnosMin, "Anos de série abaixo dos quais se usa o λ prudente.", 30m, "anos", 1m, 100m, "A.3");
            P(CodigosParametros.EncargoGestaoPct, "Encargos de gestão, sobre o prémio comercial.", 10m, "%", 0m, 50m, "A.3");
            P(CodigosParametros.EncargoDistribuicaoPct, "Encargos de distribuição, sobre o prémio comercial.", 10m, "%", 0m, 50m, "A.3");
            P(CodigosParametros.EncargoMargemPct, "Margem, sobre o prémio comercial.", 5m, "%", 0m, 50m, "A.3");
            P(CodigosParametros.TaxaComercialMaxPct, "Taxa comercial máxima (prémio comercial ÷ capital) nas condições-padrão.", 12m, "%", 0m, 100m, "A.3");
            P(CodigosParametros.PremioMinimoAoa, "Prémio mínimo por apólice.", 5_000m, "AOA", 0m, null, "A.3", " O anexo diz \"a definir\": 5 000 Kz é um valor de partida.");
            P(CodigosParametros.ImpostosPct, "Impostos e taxas sobre o prémio comercial.", 0m, "%", 0m, 100m, "A.3", " Conforme legislação: a NOSSA indica a percentagem.");

            P(CodigosParametros.ReferenciaRaioKm, "Distância máxima entre a parcela e a estação de referência.", 20m, "km", 1m, 200m, "A.1");
            P(CodigosParametros.ReferenciaDifAltitudeM, "Diferença máxima de altitude entre a parcela e a estação (aproxima a mesma zona agroecológica).", 300m, "m", 0m, 3000m, "A.1",
                " Sem camada de zonas agroecológicas: ver docs/PRESSUPOSTOS.md.");
            P(CodigosParametros.SerieAnoInicio, "Primeiro ano da série do cálculo de risco.", 1991m, "ano", 1900m, 2100m, "A.2");
            P(CodigosParametros.SerieAnoFim, "Último ano da série do cálculo de risco.", 2025m, "ano", 1900m, 2100m, "A.2");
            P(CodigosParametros.RiscoAnosMin, "Anos completos mínimos para calcular o risco só com a estação.", 20m, "anos", 5m, 100m, "A.2");
            P(CodigosParametros.RiscoFaltasMaxPct, "Dias em falta acima dos quais se completa a série com satélite.", 10m, "%", 0m, 100m, "A.2");
            P(CodigosParametros.RiscoDiferencaPeMaxPct, "Diferença de perda esperada entre fontes acima da qual a localização vai a revisão técnica.", 30m, "%", 0m, 1000m, "A.2");

            P(CodigosParametros.AreaToleranciaPct, "Quanto a área declarada pode passar a área medida no mapa.", 20m, "%", 0m, 100m, "A.4");
            P(CodigosParametros.VendaFechoDias, "Dias antes do início da cobertura em que a venda fecha.", 15m, "dias", 0m, 365m, "A.4");
            P(CodigosParametros.VendaSuspensa, "Vendas suspensas pela NOSSA (1 = sim, 0 = não), por exemplo com previsão sazonal desfavorável.", 0m, "sim/não", 0m, 1m, "A.4");
            P(CodigosParametros.AcumulacaoCelulaAoa, "Capital máximo por célula de 0,05° e período.", 50_000_000m, "AOA", 0m, null, "A.4");
            P(CodigosParametros.AcumulacaoRegiaoAoa, "Capital máximo por província e período.", 500_000_000m, "AOA", 0m, null, "A.4");

            decimal[] seca = [75m, 60m, 45m], excesso = [140m, 160m, 180m], paga = [25m, 50m, 100m];
            string[] grau = ["ligeiro", "moderado", "severo"];
            foreach (var g in CodigosParametros.Graus)
            {
                P(CodigosParametros.SecaLimitePct(g), $"Seca, nível {grau[g - 1]}: índice abaixo desta % da normal.", seca[g - 1], "% da normal", 1m, 100m, "A.5");
                P(CodigosParametros.SecaIndemnizacaoPct(g), $"Seca, nível {grau[g - 1]}: % do capital pago.", paga[g - 1], "% do capital", 1m, 100m, "A.5");
                P(CodigosParametros.ExcessoLimitePct(g), $"Excesso de chuva, nível {grau[g - 1]}: índice acima desta % da normal.", excesso[g - 1], "% da normal", 100m, 1000m, "A.5");
                P(CodigosParametros.ExcessoIndemnizacaoPct(g), $"Excesso de chuva, nível {grau[g - 1]}: % do capital pago.", paga[g - 1], "% do capital", 1m, 100m, "A.5");
            }

            P(CodigosParametros.EventoConsolidacaoDias, "Dias até os dados de um dia se considerarem consolidados; a seca determina-se este número de dias depois do fim do período.", 10m, "dias", 0m, 60m, "A.5");
            P(CodigosParametros.EventoEsperaMaxDias, "Dias depois do fim do período em que se espera pela fonte principal; a seguir usa-se a de confirmação, com validação do Operador.", 30m, "dias", 1m, 180m, "A.7");
            P(CodigosParametros.IndiceFaltasMaxPct, "Dias em falta na fonte principal acima dos quais o evento vai ao Operador.", 10m, "%", 0m, 100m, "A.7");
            P(CodigosParametros.IndiceFalhaMaxDias, "Dias seguidos em falta na fonte principal acima dos quais o evento vai ao Operador.", 5m, "dias", 0m, 60m, "A.7");
            P(CodigosParametros.IndicePreenchimentoMaxPct, "Dias preenchidos com satélite calibrado acima dos quais o evento vai ao Operador.", 25m, "%", 0m, 100m, "A.7");
            P(CodigosParametros.IndiceDiferencaFontesPp, "Diferença entre o índice das duas fontes a partir da qual há conflito (se o nível também for diferente).", 10m, "pontos percentuais", 0m, 100m, "A.6 e A.7");
            P(CodigosParametros.PagamentoPrazoDiasUteis, "Prazo-alvo do pagamento depois da aprovação.", 5m, "dias úteis", 1m, 60m, "A.6");

            const string ajuste = " Fora do anexo (inovação): desligado e neutro por omissão; nunca altera a indemnização.";
            P(CodigosParametros.AjusteAguaActivo, "Ajuste por fonte de água declarada ligado (1 = sim, 0 = não).", 0m, "sim/não", 0m, 1m, "A.3", ajuste);
            P(CodigosParametros.AjusteAguaFactor, "Factor sobre o prémio comercial quando há fonte de água declarada.", 1.00m, "factor", 0.5m, 2m, "A.3", ajuste);
            P(CodigosParametros.AjusteAptidaoActivo, "Ajuste por aptidão do solo (GGPEN) ligado (1 = sim, 0 = não).", 0m, "sim/não", 0m, 1m, "A.3", ajuste);
            P(CodigosParametros.AjusteAptidaoFactor, "Factor sobre o prémio comercial quando a aptidão é \"Muito boa\".", 1.00m, "factor", 0.5m, 2m, "A.3", ajuste);
            P(CodigosParametros.AjusteNdviActivo, "Ajuste por vigor da vegetação (NDVI) ligado (1 = sim, 0 = não).", 0m, "sim/não", 0m, 1m, "A.3", ajuste);
            P(CodigosParametros.AjusteNdviFactor, "Factor sobre o prémio comercial quando o último NDVI da parcela chega ao mínimo.", 1.00m, "factor", 0.5m, 2m, "A.3", ajuste);
            P(CodigosParametros.AjusteNdviMinimo, "NDVI mínimo da parcela para o ajuste de vigor.", 0.50m, "adimensional", -1m, 1m, "A.3", ajuste);
            return l;
        }
    }

    /// <summary>
    /// Fecho dos dados: limiares de qualidade, frescura, calibração e NDVI. Ilustrativos (a NOSSA não deu números): a lista
    /// "a confirmar com a NOSSA" está em docs/FECHO-DADOS.md.
    /// </summary>
    public static IReadOnlyList<ParametroActuarial> FechoDados =>
    [
        Ilustrativo(CodigosParametros.QualidadeMaxDiarioMm, "Chuva diária acima da qual a observação fica suspeita (não rejeitada).", 300m, "mm", 50m, 2000m),
        Ilustrativo(CodigosParametros.QualidadeZerosSeguidosMax, "Dias seguidos com 0 na época das chuvas a partir dos quais os zeros ficam suspeitos.", 30m, "dias", 5m, 365m),
        Ilustrativo(CodigosParametros.QualidadeRepetidosMax, "Dias seguidos com o mesmo valor (não zero) a partir dos quais ficam suspeitos.", 7m, "dias", 3m, 365m),
        Ilustrativo(CodigosParametros.QualidadePentadasAceitaSuspeita, "Observações suspeitas entram nas pêntadas (1 = sim, 0 = não).", 0m, "sim/não", 0m, 1m),
        Ilustrativo(CodigosParametros.QualidadeCompletudeDegradadaPct, "Completude abaixo da qual a estação ou fonte fica degradada.", 95m, "%", 0m, 100m),
        Ilustrativo(CodigosParametros.FrescuraDegradadaDias, "Dias sem dados novos a partir dos quais a estação ou fonte fica degradada.", 5m, "dias", 0m, 365m),
        Ilustrativo(CodigosParametros.FrescuraJanelaDias, "Janela em que se mede a completude para a saúde dos dados.", 30m, "dias", 5m, 366m),
        Ilustrativo(CodigosParametros.CalibracaoAnosMin, "Anos de série abaixo dos quais o backtest devolve amostra pequena.", 10m, "anos", 2m, 100m),
        Ilustrativo(CodigosParametros.CalibracaoParesMin, "Pares mínimos para a calibração de uma fonte numa região.", 30m, "pares", 5m, 100000m),
        Ilustrativo(CodigosParametros.CalibracaoPentadaSecaMm, "Pêntada seca (mm) para a concordância na detecção de eventos entre fontes.", 5m, "mm", 0m, 100m),
        Ilustrativo(CodigosParametros.NdviPodeSuspenderPagamento, "Um NDVI anómalo pode suspender um pagamento (1 = sim, 0 = não).", 0m, "sim/não", 0m, 1m)
    ];

    // TODO(P3a): margens de erro por fonte e região (escopo Regiao) quando houver backtest por região; hoje só o valor global.

    public static async Task SeedAsync(AppDbContext context, CancellationToken ct)
    {
        var existentes = await context.ParametrosActuariais.Select(p => p.Codigo).ToListAsync(ct);
        foreach (var p in Iniciais.Concat(Catalogo).Concat(AnexoA).Concat(Cobertura).Concat(FechoDados).Where(p => !existentes.Contains(p.Codigo)))
            context.ParametrosActuariais.Add(p);
        // Motores antigos: os códigos que já ninguém lê saem de vigor (a linha e as versões ficam, para as apólices antigas).
        var retirados = CodigosParametros.Retirados;
        foreach (var p in await context.ParametrosActuariais.Where(p => retirados.Contains(p.Codigo) && p.ValidoAte == null).ToListAsync(ct))
            p.ValidoAte = p.ValidoDe > ForaDeVigor ? p.ValidoDe : ForaDeVigor;
        await context.SaveChangesAsync(ct);
    }

    /// <summary>Último dia em vigor dos parâmetros dos motores antigos (a troca para o Anexo A foi a 19/12/2026).</summary>
    private static readonly DateOnly ForaDeVigor = new(2026, 12, 18);
}
