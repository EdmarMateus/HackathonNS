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
            // [DEMO] Três níveis: limite em % da normal, percentil e frequência que o justificam, % do capital e probabilidade.
            decimal[] limite = [70m, 50m, 30m], percentil = [30m, 15m, 5m], frequencia = [3m, 7m, 20m], capital = [25m, 50m, 100m], prob = [30m, 15m, 5m];
            foreach (var n in CodigosParametros.Niveis)
            {
                var i = n - 1;
                l.Add(Ilustrativo(CodigosParametros.NivelLimitePctNormal(n), $"Nível {n}: chuva acumulada abaixo desta percentagem da normal.", limite[i], "% da normal", 0m, 100m));
                l.Add(Ilustrativo(CodigosParametros.NivelPercentil(n), $"Nível {n}: percentil da série histórica que justifica o limite.", percentil[i], "percentil", 0m, 100m));
                l.Add(Ilustrativo(CodigosParametros.NivelFrequenciaAnos(n), $"Nível {n}: acontece em média uma vez em N anos.", frequencia[i], "anos", 1m, 1000m));
                l.Add(Ilustrativo(CodigosParametros.NivelCapitalPct(n), $"Nível {n}: percentagem do capital paga.", capital[i], "% do capital", 0m, 100m));
                l.Add(Ilustrativo(CodigosParametros.NivelProbabilidadePct(n), $"Nível {n}: probabilidade anual de chegar a este nível.", prob[i], "%", 0m, 100m));
            }
            l.AddRange(
            [
                Ilustrativo(CodigosParametros.CarregamentoTotalPct, "Carregamento total sobre o prémio puro (soma das parcelas).", 28m, "%", 0m, 200m),
                Ilustrativo(CodigosParametros.CarregamentoAdministrativoPct, "Parcela do carregamento: custos administrativos.", 8m, "%", 0m, 100m),
                Ilustrativo(CodigosParametros.CarregamentoAquisicaoPct, "Parcela do carregamento: custos de aquisição.", 7m, "%", 0m, 100m),
                Ilustrativo(CodigosParametros.CarregamentoMargemPct, "Parcela do carregamento: margem.", 5m, "%", 0m, 100m),
                Ilustrativo(CodigosParametros.CarregamentoReservaIncertezaPct, "Parcela do carregamento: reserva para a incerteza.", 5m, "%", 0m, 100m),
                Ilustrativo(CodigosParametros.CarregamentoResseguroPct, "Parcela do carregamento: resseguro.", 3m, "%", 0m, 100m),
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

    /// <summary>
    /// [DEMO] Gatilho e saída do produto de excesso de chuva (escopo Produto). Ilustrativos: 130 % e 160 % da normal são exemplos,
    /// não medidos; a NOSSA confirma ou o backtest calibra.
    /// </summary>
    public static IReadOnlyList<ParametroActuarial> Excesso(Guid produtoId) =>
    [
        PorProduto(Ilustrativo(CodigosParametros.ExcessoGatilhoPctNormal,
            "Excesso de chuva: acima desta percentagem da normal começa a pagar.", 130m, "% da normal", 100m, 1000m), produtoId),
        PorProduto(Ilustrativo(CodigosParametros.ExcessoSaidaPctNormal,
            "Excesso de chuva: a partir desta percentagem da normal paga o capital todo.", 160m, "% da normal", 100m, 1000m), produtoId)
    ];

    private static ParametroActuarial PorProduto(ParametroActuarial p, Guid produtoId)
    {
        p.Escopo = EscopoParametro.Produto;
        p.EscopoId = produtoId.ToString();
        return p;
    }

    /// <summary>Insere os parâmetros de excesso que faltam (idempotente, nunca altera um valor gravado).</summary>
    public static async Task SeedExcessoAsync(AppDbContext context, Guid produtoId, CancellationToken ct)
    {
        var existentes = await context.ParametrosActuariais.Select(p => p.Codigo).ToListAsync(ct);
        foreach (var p in Excesso(produtoId).Where(p => !existentes.Contains(p.Codigo)))
            context.ParametrosActuariais.Add(p);
        await context.SaveChangesAsync(ct);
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
        foreach (var p in Iniciais.Concat(Catalogo).Concat(Cobertura).Concat(FechoDados).Where(p => !existentes.Contains(p.Codigo)))
            context.ParametrosActuariais.Add(p);
        await context.SaveChangesAsync(ct);
    }
}
