using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>Onde a chuva foi medida ou estimada: uma estação ou o centro de uma célula de grelha. Código único.</summary>
public class LocalObservacao : BaseEntity
{
    public TipoLocalObservacao Tipo { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    /// <summary>Metros acima do nível do mar; nulo se desconhecida.</summary>
    public double? Altitude { get; set; }
    /// <summary>
    /// Região de chuva usada nas comparações por região. Nulo se ainda não atribuída.
    /// [A CONFIRMAR] com os polígonos do INAMET: hoje vem da província do seed ou da capital de província mais próxima.
    /// </summary>
    public RegiaoClimatica? Regiao { get; set; }
    /// <summary>Província declarada pela fonte (tabela de estações do mapeamento). Nula se não declarada.</summary>
    public Provincia? Provincia { get; set; }
    /// <summary>Estações novas chegam PorValidar até alguém confirmar onde estão. As do seed estão validadas.</summary>
    public EstadoLocalObservacao Estado { get; set; } = EstadoLocalObservacao.Validado;
    /// <summary>Estação que passou a representar esta (estado Fundida). Nulo nos outros estados.</summary>
    public Guid? FundidaEmId { get; set; }
    /// <summary>Motivo da última mudança de estado (PUT /estacoes/{id}/estado).</summary>
    public string? MotivoEstado { get; set; }
    /// <summary>
    /// Estação virtual (ex.: "Calulo (Virtual Station)"): série estimada, não medida. Marcada na importação, nunca apagada;
    /// não conta como estação medida para a cobertura (fecho dos dados, D4).
    /// </summary>
    public bool Virtual { get; set; }
    /// <summary>Importação por ficheiro (F3): município ou outra região dentro da província, como foi escrito no formulário.</summary>
    public string? Municipio { get; set; }
    /// <summary>Município sem acentos, em maiúsculas e sem espaços a mais: com a província, identifica o local do formulário.</summary>
    public string? MunicipioNormalizado { get; set; }
    /// <summary>De onde vêm as coordenadas. CentroideProvincia = aproximadas (não decidem distâncias até alguém as confirmar).</summary>
    public OrigemCoordenadas? OrigemCoordenadas { get; set; }
}
