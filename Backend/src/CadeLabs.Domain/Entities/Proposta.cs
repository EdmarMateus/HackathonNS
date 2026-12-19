using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Proposta de seguro (P4): cotação fixada (capital, prémio, produto, fonte) até expirar. Aceitar condições não confirma cobrança;
/// a apólice só é emitida com o prémio Confirmado, e uma proposta dá no máximo uma apólice.
/// </summary>
public class Proposta : BaseEntity, IComReferencia
{
    /// <summary>Referência legível (A1), atribuída na gravação; única.</summary>
    public string? Referencia { get; set; }

    public Guid ParcelaId { get; set; }
    public Guid? ParcelaCulturaId { get; set; }
    public Cultura Cultura { get; set; }
    public string Campanha { get; set; } = string.Empty;
    public Guid ProdutoId { get; set; }
    public int ProdutoVersao { get; set; }
    public Guid? EstacaoId { get; set; }
    public TipoFonteChuva? FonteTipo { get; set; }
    public double? DistanciaFonteKm { get; set; }
    public bool LocalizacaoAproximada { get; set; }
    public string? RegiaoCodigo { get; set; }
    public DateOnly DataSementeira { get; set; }
    public decimal Capital { get; set; }
    public decimal PremioPuro { get; set; }
    public decimal Margem { get; set; }
    public decimal Imposto { get; set; }
    public decimal PremioTotal { get; set; }
    /// <summary>Passos do cálculo do prémio (JSON), para explicar sem recalcular.</summary>
    public string PremioPassosJson { get; set; } = "[]";
    public EstadoProposta Estado { get; set; } = EstadoProposta.Cotada;
    public DateOnly CotadaEm { get; set; }
    /// <summary>Último dia em que a proposta pode ser aceite, paga e emitida.</summary>
    public DateOnly ExpiraEm { get; set; }
    public string? MotivoRecusa { get; set; }
    public Guid? ApoliceId { get; set; }
    public string SnapshotRegrasJson { get; set; } = "{}";
    public string CriadaPor { get; set; } = string.Empty;

    // Anexo A: condições fixadas na cotação e gravadas na apólice.
    public DateOnly? PeriodoInicio { get; set; }
    public DateOnly? PeriodoFim { get; set; }
    /// <summary>Normal do período (mm), a que decide os eventos desta apólice.</summary>
    public decimal? NormalMm { get; set; }
    /// <summary>Célula de 0,05° onde está a parcela (limite de acumulação).</summary>
    public string? CelulaCodigo { get; set; }
    /// <summary>Província onde está a parcela, pelas coordenadas (limite de acumulação).</summary>
    public Provincia? ProvinciaRisco { get; set; }
    /// <summary>Conteúdo de A.4 (CondicoesApolice em JSON). "{}" nos registos anteriores ao Anexo A.</summary>
    public string CondicoesJson { get; set; } = "{}";
}

/// <summary>Aceitação das condições de uma proposta: quem, quando e que texto (hash). Não é um pagamento.</summary>
public class AceitacaoCondicoes : BaseEntity
{
    public Guid PropostaId { get; set; }
    public string TextoCondicoes { get; set; } = string.Empty;
    public string HashCondicoes { get; set; } = string.Empty;
    public string AceitePor { get; set; } = string.Empty;
    public DateTime AceiteEm { get; set; }
}

/// <summary>Pagamento do prémio de uma proposta. Simulado: só confirma por POST /pagamentos-premio/{id}/simular-confirmacao.</summary>
public class PagamentoPremio : BaseEntity
{
    public Guid PropostaId { get; set; }
    public decimal Valor { get; set; }
    public EstadoPagamentoPremio Estado { get; set; } = EstadoPagamentoPremio.Pendente;
    public string Referencia { get; set; } = string.Empty;
    public bool Simulado { get; set; } = true;
    public DateTime PedidoEm { get; set; }
    public DateTime? ConfirmadoEm { get; set; }
    public string? ConfirmadoPor { get; set; }
    /// <summary>Referência de pagamento de 9 dígitos (A6), única e simulada; null nos pagamentos anteriores ao A6 até ao preenchimento.</summary>
    public string? ReferenciaPagamento { get; set; }
    /// <summary>Método com que foi pago (simulação); null enquanto pendente.</summary>
    public MetodoPagamento? Metodo { get; set; }
}
