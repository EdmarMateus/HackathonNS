using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Evento de sinistro (P6): a decisão de uma janela de observação de uma apólice. Único por ChaveIdempotencia
/// (apólice + janela + versão da regra): gerar outra vez devolve o existente. As entradas do cálculo ficam em EntradasJson.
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
    /// <summary>De onde vieram a chuva e a normal: "manual" (indicadas no pedido, demonstração) ou "pentadas" (pêntadas + climatologia + consenso).</summary>
    public string OrigemDados { get; set; } = OrigensDadosEvento.Manual;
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
}
