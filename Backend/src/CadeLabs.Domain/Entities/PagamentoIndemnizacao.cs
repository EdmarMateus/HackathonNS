using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Pagamento de uma indemnização (A7, PAY-…): nasce quando um evento de sinistro fica Aprovado e segue as etapas
/// Calculada → Reservada (autorizada) → Enviada (ordem de pagamento) → Recebida. Guarda quem criou, quem decidiu o evento e quem
/// autorizou, para a separação de funções. O valor vem do evento e nunca muda aqui.
/// </summary>
public class PagamentoIndemnizacao : BaseEntity, IComReferencia
{
    public string? Referencia { get; set; }
    public Guid EventoSinistroId { get; set; }
    public Guid ApoliceId { get; set; }
    public decimal Valor { get; set; }
    public EstadoPagamentoIndemnizacao Estado { get; set; } = EstadoPagamentoIndemnizacao.AAutorizar;
    /// <summary>Chuva observada na janela (mm) e limite (mm) usados no cálculo, copiados do evento.</summary>
    public decimal ValorObservado { get; set; }
    public decimal Limite { get; set; }
    public string RegraAplicada { get; set; } = string.Empty;
    public int VersaoProduto { get; set; }
    /// <summary>Nome e identificador (sub) de quem criou o pagamento; "Sistema" quando nasce da aprovação automática.</summary>
    public string CriadoPor { get; set; } = string.Empty;
    public string? CriadoPorSub { get; set; }
    /// <summary>Quem decidiu o evento em revisão (Operador); null na aprovação automática.</summary>
    public string? DecididoPor { get; set; }
    public string? DecididoPorSub { get; set; }
    public string? AutorizadoPor { get; set; }
    public string? AutorizadoPorSub { get; set; }
    public DateTime? AutorizadoEm { get; set; }
    public DateTime? EnviadoEm { get; set; }
    /// <summary>Prazo-alvo do pagamento (Anexo A.6), em dias úteis desde a aprovação.</summary>
    public DateOnly? PrazoEm { get; set; }
    /// <summary>Conta para onde foi a ordem, mascarada.</summary>
    public string? ContaDestino { get; set; }
    public DateTime? RecebidoEm { get; set; }
    public string? RejeitadoPor { get; set; }
    public DateTime? RejeitadoEm { get; set; }
    public string? MotivoRejeicao { get; set; }
    /// <summary>Motivo da excepção (ex.: evento suspenso por falta de dados mínimos).</summary>
    public string? MotivoExcepcao { get; set; }
}
