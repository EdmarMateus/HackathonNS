using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Índice de vegetação recebido do GGPEN (fecho dos dados, D8): evidência de impacto, mostrada na explicação e no painel.
/// Não activa nem bloqueia pagamentos (NDVI_PODE_SUSPENDER_PAGAMENTO, por omissão 0). Único por IdExterno.
/// </summary>
public class IndiceVegetacao : BaseEntity
{
    /// <summary>Identificador do GGPEN (idempotência: repetir não duplica).</summary>
    public string IdExterno { get; set; } = string.Empty;
    /// <summary>"NDVI" (por agora o único aceite).</summary>
    public string Indice { get; set; } = "NDVI";
    public DateOnly Data { get; set; }
    public decimal Valor { get; set; }
    /// <summary>Anomalia face à média do mesmo período (opcional, como o GGPEN a enviar).</summary>
    public decimal? Anomalia { get; set; }
    public int ResolucaoMetros { get; set; }
    public Provincia? Provincia { get; set; }
    public Guid? ParcelaId { get; set; }
    public string Fonte { get; set; } = Catalogos.CatalogoFontes.Ggpen;
    public DateTime RecebidoEm { get; set; }
}

/// <summary>
/// Área agrícola delimitada pelo GGPEN (uso e ocupação do solo), como rectângulo envolvente. Serve para avisar
/// PARCELA_FORA_DE_AREA_AGRICOLA (nunca bloqueia). Única por IdExterno.
/// </summary>
public class AreaAgricola : BaseEntity
{
    public string IdExterno { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public Provincia Provincia { get; set; }
    /// <summary>Classe de uso do solo (ex.: "cultivo de sequeiro", "regadio").</summary>
    public string UsoSolo { get; set; } = string.Empty;
    public double LatitudeMin { get; set; }
    public double LatitudeMax { get; set; }
    public double LongitudeMin { get; set; }
    public double LongitudeMax { get; set; }
    public string Fonte { get; set; } = Catalogos.CatalogoFontes.Ggpen;
    public DateTime RecebidoEm { get; set; }
}

/// <summary>Temperatura diária enviada pelo INAMET (opcional): guardada e consultável, não entra no cálculo.</summary>
public class TemperaturaObservada : BaseEntity
{
    public Guid EstacaoId { get; set; }
    public DateOnly Data { get; set; }
    public decimal? MinimaC { get; set; }
    public decimal? MaximaC { get; set; }
    public DateTime RecebidaEm { get; set; }
}
