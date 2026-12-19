using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class Parcela : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    /// <summary>Cultura principal (campo antigo). As culturas por campanha estão em <see cref="ParcelaCultura"/>.</summary>
    public Cultura Cultura { get; set; }
    /// <summary>Sempre em hectares (4 casas). É o valor que o prémio, o capital e o simulador usam.</summary>
    public decimal AreaHectares { get; set; }
    /// <summary>Unidade em que a área foi introduzida (só para mostrar). Registos antigos: ha.</summary>
    public UnidadeArea AreaUnidade { get; set; } = UnidadeArea.Ha;
    /// <summary>Valor tal como foi introduzido, na <see cref="AreaUnidade"/>. Nulo nos registos antigos (= AreaHectares).</summary>
    public decimal? AreaValorOriginal { get; set; }
    public Guid FazendaId { get; set; }

    /// <summary>Ponto ou polígono marcado no mapa (GeoJSON, WGS84). Nulo enquanto não for marcado.</summary>
    public string? GeometriaGeoJson { get; set; }
    /// <summary>Centro da geometria.</summary>
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    /// <summary>Área medida no polígono, em hectares. Nula num ponto.</summary>
    public decimal? AreaMedidaHa { get; set; }

    /// <summary>Província onde a geometria cai (limites do piloto), não a escrita na fazenda.</summary>
    public Provincia? Provincia { get; set; }
    public string? Municipio { get; set; }

    /// <summary>Localização de referência (A.1) escolhida quando a parcela foi marcada. A cotação volta a escolhê-la com os dados do dia.</summary>
    public string? ReferenciaCodigo { get; set; }
    public string? ReferenciaNome { get; set; }
    /// <summary>Estação do INAMET (true) ou célula de satélite CHIRPS (false).</summary>
    public bool? ReferenciaEstacao { get; set; }
    public bool? ReferenciaVirtual { get; set; }
    public double? ReferenciaDistanciaKm { get; set; }
    public string? ReferenciaMotivo { get; set; }

    /// <summary>Declarada pelo agricultor; informativa.</summary>
    public TipoFonteAgua? FonteAgua { get; set; }
    public bool? FonteAguaTodoOAno { get; set; }
}
