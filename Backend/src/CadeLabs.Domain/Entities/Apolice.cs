using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class Apolice : BaseEntity, IComReferencia
{
    /// <summary>Referência legível (A1), atribuída na gravação; única.</summary>
    public string? Referencia { get; set; }

    public string Numero { get; set; } = string.Empty;
    public Guid ParcelaId { get; set; }
    /// <summary>Nulo quando a apólice é recusada por não haver produto.</summary>
    public Guid? ProdutoId { get; set; }
    /// <summary>Estação ou célula da grelha de onde vem a chuva. Nulo quando a apólice é recusada por não haver fonte.</summary>
    public Guid? EstacaoId { get; set; }
    /// <summary>Cultura segurada na parcela (consórcio). Nulo nas apólices antigas (= cultura da parcela).</summary>
    public Guid? ParcelaCulturaId { get; set; }
    public Cultura? Cultura { get; set; }
    /// <summary>Tipo da fonte de chuva (EstacaoId aponta para a estação ou para a célula da grelha).</summary>
    public TipoFonteChuva? FonteTipo { get; set; }
    public double? DistanciaFonteKm { get; set; }
    /// <summary>A lavra não tinha GPS: a distância foi medida a partir do centro da província.</summary>
    public bool LocalizacaoAproximada { get; set; }
    /// <summary>Região climática da fonte de chuva escolhida.</summary>
    public string? RegiaoCodigo { get; set; }
    public decimal Capital { get; set; }
    public DateOnly DataSementeira { get; set; }
    public EstadoApolice Estado { get; set; }
    public string? MotivoRecusa { get; set; }
    public decimal PremioPuro { get; set; }
    public decimal Margem { get; set; }
    public decimal Imposto { get; set; }
    public decimal PremioTotal { get; set; }
    public DateTime DataAdesao { get; set; } = DateTime.UtcNow;
    public DateTime? DataActivacao { get; set; }
    /// <summary>
    /// Fotografia das regras na emissão: versão do produto e código, versão, estado e valor de cada parâmetro usado (JSON).
    /// Recalcular a apólice usa isto, nunca os valores em vigor.
    /// </summary>
    public string SnapshotRegrasJson { get; set; } = "{}";
    /// <summary>Proposta que deu origem à apólice (P4). Nulo nas apólices criadas pelo fluxo antigo. Único: emitir duas vezes é impossível.</summary>
    public Guid? PropostaId { get; set; }
}
