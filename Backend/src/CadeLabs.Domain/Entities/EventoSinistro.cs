using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Evento de sinistro (Anexo A.5 e A.6): a decisão de um nível de seca ou de excesso numa campanha. Único por ChaveIdempotencia
/// (apólice + campanha + tipo + nível): gerar outra vez devolve o existente. As entradas do cálculo ficam em EntradasJson e a série
/// que as produziu em EvidenciaJson.
/// Não confundir com EventoRecebido (dados recebidos do INAMET/GGPEN).
/// </summary>
public class EventoSinistro : BaseEntity, IComReferencia
{
    /// <summary>Referência legível (A1), atribuída na gravação; única.</summary>
    public string? Referencia { get; set; }

    public Guid ApoliceId { get; set; }
    public DateOnly JanelaInicio { get; set; }
    public DateOnly JanelaFim { get; set; }
    /// <summary>Versão da regra: versão do produto contratada.</summary>
    public int VersaoRegra { get; set; }
    public string ChaveIdempotencia { get; set; } = string.Empty;
    public EstadoEventoSinistro Estado { get; set; } = EstadoEventoSinistro.Avaliacao;
    public string Fonte { get; set; } = string.Empty;
    public string? FonteVersao { get; set; }
    public DateOnly? MedidoEm { get; set; }
    /// <summary>De onde vieram a chuva e a normal: "serie" (série diária gravada) ou "demonstracao" (série fictícia de um cenário). "manual" e "pentadas" só em eventos antigos.</summary>
    public string OrigemDados { get; set; } = OrigensDadosEvento.Manual;
    public string? Campanha { get; set; }
    /// <summary>Seca ou excesso; nulo quando a campanha acabou sem evento.</summary>
    public TipoEventoIndice? Tipo { get; set; }
    public decimal? IndicePct { get; set; }
    /// <summary>Evidência (A.6): série diária usada, fonte, versão, data de extracção e confirmação.</summary>
    public string EvidenciaJson { get; set; } = "{}";
    /// <summary>SHA-256 do conjunto de dados que está em EvidenciaJson.</summary>
    public string? HashDados { get; set; }
    public DateTime? ExtraidoEm { get; set; }
    /// <summary>Incoerência com o NDVI ou com um alerta do GGPEN (A.5). Só avisa: nunca muda o valor.</summary>
    public string? AlertaRiscoBase { get; set; }
    public decimal ChuvaMm { get; set; }
    public decimal NormalMm { get; set; }
    public int? Nivel { get; set; }
    public decimal ValorCalculado { get; set; }
    public bool Limitrofe { get; set; }
    public string EntradasJson { get; set; } = "{}";
    public string PassosJson { get; set; } = "[]";
    public string MotivosJson { get; set; } = "[]";
    /// <summary>Ordem de pagamento emitida (simulação). O pagamento só conta como recebido depois da confirmação (PagoEm).</summary>
    public DateTime? OrdemPagamentoEm { get; set; }
    public DateTime? PagoEm { get; set; }
    public string? ReferenciaPagamento { get; set; }
    /// <summary>Estado de consenso entre fontes na janela (A8, filtro); null nos eventos anteriores ao preenchimento.</summary>
    public EstadoConsensoJanela? Consenso { get; set; }
}

/// <summary>Pedido repetido de um evento que já existia (A.5): ignorado, fica só este registo.</summary>
public class PedidoDuplicado : BaseEntity
{
    public Guid EventoSinistroId { get; set; }
    public Guid ApoliceId { get; set; }
    public string Chave { get; set; } = string.Empty;
    public string PedidoPor { get; set; } = string.Empty;
    public DateTime RecebidoEm { get; set; }
}

/// <summary>Decisão do Operador sobre um evento (aprovar ou rejeitar), sempre com motivo.</summary>
public class DecisaoOperador : BaseEntity
{
    public Guid EventoSinistroId { get; set; }
    public bool Aprovar { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string Operador { get; set; } = string.Empty;
    public EstadoEventoSinistro EstadoAntes { get; set; }
    public EstadoEventoSinistro EstadoDepois { get; set; }
    public DateTime DecididoEm { get; set; }
}

/// <summary>Valores de <see cref="EventoSinistro.OrigemDados"/>.</summary>
public static class OrigensDadosEvento
{
    public const string Manual = "manual";
    public const string Pentadas = "pentadas";
    public const string Serie = "serie";
    public const string Demonstracao = "demonstracao";
}
