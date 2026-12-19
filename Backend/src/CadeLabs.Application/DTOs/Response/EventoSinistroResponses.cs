using CadeLabs.Application.Calculators;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.DTOs.Response;

public record DecisaoOperadorResponse(bool Aprovar, string Motivo, string Operador, EstadoEventoSinistro EstadoAntes,
    EstadoEventoSinistro EstadoDepois, DateTime DecididoEm);

public record EventoSinistroResponse(
    Guid Id,
    Guid ApoliceId,
    DateOnly JanelaInicio,
    DateOnly JanelaFim,
    int VersaoRegra,
    string ChaveIdempotencia,
    EstadoEventoSinistro Estado,
    string EstadoNome,
    string Fonte,
    string? FonteVersao,
    DateOnly? MedidoEm,
    decimal ChuvaMm,
    decimal NormalMm,
    int? Nivel,
    decimal ValorCalculado,
    bool Limitrofe,
    IReadOnlyList<string> Passos,
    IReadOnlyList<string> Motivos,
    IReadOnlyList<DecisaoOperadorResponse> Decisoes,
    DateTime? PagoEm,
    string? ReferenciaPagamento,
    bool Duplicado = false)
{
    /// <summary>Referência legível (A1): PROP-AAAA-NNNN, AGP-AAAA-NNNNN, EVT-NNN, PR-NNNN, PAY-NNN, MS-NNN.</summary>
    public string? Referencia { get; init; }
    public IReadOnlyList<string> Avisos { get; init; } = [];
    /// <summary>I = chuva ÷ normal × 100 (A.5).</summary>
    public decimal? IndicePct { get; init; }
    /// <summary>Limite e regra aplicada, em texto (ex.: "Seca severa: menos de 45 % da normal paga 100 % do capital.").</summary>
    public string? Regra { get; init; }
    /// <summary>Ordem de pagamento emitida (simulação); só é "recebido" quando PagoEm estiver preenchido.</summary>
    public DateTime? OrdemPagamentoEm { get; init; }
    /// <summary>"serie" (série diária gravada) ou "demonstracao" (série fictícia de um cenário); "manual" e "pentadas" só em eventos antigos.</summary>
    public string OrigemDados { get; init; } = "manual";
    public string? Campanha { get; init; }
    public TipoEventoIndice? Tipo { get; init; }
    public string? NivelNome { get; init; }
    public EstadoConsensoJanela? Consenso { get; init; }
    /// <summary>As condições da aprovação automática (A.6), com o resultado de cada uma. Vazia nos eventos antigos.</summary>
    public IReadOnlyList<CondicaoPagamento> Condicoes { get; init; } = [];
    /// <summary>O GGPN concorda com o nível do INAMET? Se não, o caso vai ao Operador. Nunca muda o valor.</summary>
    public SinalGgpn? SinalGgpn { get; init; }
    /// <summary>As fontes de chuva lado a lado: principal e comparação (CHIRPS).</summary>
    public IReadOnlyList<FonteComparadaResponse> Fontes { get; init; } = [];
    public QualidadeIndice? Qualidade { get; init; }
    /// <summary>Já pago nesta campanha pelo mesmo tipo de evento: foi descontado.</summary>
    public decimal JaPago { get; init; }
    /// <summary>SHA-256 do conjunto de dados gravado na evidência.</summary>
    public string? HashDados { get; init; }
    public DateTime? ExtraidoEm { get; init; }
    /// <summary>Prazo-alvo do pagamento.</summary>
    public DateOnly? PrazoPagamento { get; init; }
    /// <summary>Incoerência com o NDVI ou o GGPEN: só avisa, não muda o valor.</summary>
    public string? AlertaRiscoBase { get; init; }
    /// <summary>Fecho T7: o que o utilizador actual pode fazer agora (por estado, perfil e propriedade).</summary>
    public IReadOnlyList<AccaoDisponivelResponse> ProximasAccoes { get; init; } = [];
}

/// <summary>Recálculo a partir das entradas guardadas: tem de dar o mesmo valor.</summary>
public record RecalculoEventoResponse(Guid EventoId, decimal ValorGuardado, decimal ValorRecalculado, bool Igual,
    EstadoEventoSinistro EstadoRecalculado, IReadOnlyList<string> Passos)
{
    /// <summary>Índice e chuva voltados a somar a partir da série gravada na evidência.</summary>
    public decimal? IndicePct { get; init; }
    public string? HashGravado { get; init; }
    public string? HashRecalculado { get; init; }
}

public record FonteComparadaResponse(string Papel, string Fonte, decimal? IndicePct, string? Nivel);

/// <summary>Pedido de um evento que já existia: ignorado e registado.</summary>
public record PedidoDuplicadoResponse(Guid Id, Guid EventoId, string? EventoReferencia, Guid ApoliceId, string ApoliceNumero, string Chave, string PedidoPor, DateTime RecebidoEm);

public record RiscoBaseResponse(Guid EventoId, string? EventoReferencia, Guid ApoliceId, string ApoliceNumero, string? Campanha, decimal? IndicePct, string? NivelNome, string Alerta, DateTime CriadoEm);

public record LeituraQuarentenaResponse(Guid Id, Guid EstacaoId, string EstacaoNome, DateOnly Data, decimal Milimetros, DateTime RecebidoEm, bool EstacaoVirtual = false);

/// <summary>Um dia do gráfico: índice acumulado até esse dia. Nulo a partir do primeiro dia sem valor.</summary>
public record PontoIndiceResponse(DateOnly Data, decimal? Mm, decimal IndicePct, decimal? ConfirmacaoPct, OrigemDia Origem);

/// <summary>Índice da campanha de uma apólice (A.5): provisório até haver um evento; não gera pagamento.</summary>
public record IndiceApoliceResponse(Guid ApoliceId, string Campanha, DateOnly Inicio, DateOnly Fim, FaseIndice Fase, string FaseNome, bool Provisorio, string Frase,
    decimal? IndicePct, string? Nivel, decimal NormalMm, IReadOnlyList<LimiteApolice> Limites, IReadOnlyList<PontoIndiceResponse> Serie, string Fonte,
    string? FonteConfirmacao, decimal? ConfirmacaoPct, QualidadeIndice Qualidade, DateOnly DeterminacaoEm, bool Demonstracao, string? Nota)
{
    public SinalGgpn? SinalGgpn { get; init; }
}
