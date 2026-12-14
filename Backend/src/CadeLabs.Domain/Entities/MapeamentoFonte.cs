using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Como se lêem os ficheiros de uma fonte: separador, codificação, colunas, datas, fuso, início do dia, unidade,
/// códigos de falta, tabela de estações, granularidade e acumulação (ConfigJson). Nada disto vive no código.
/// Nunca se altera: uma correcção cria a versão seguinte. Única por fonte + versão.
/// </summary>
public class MapeamentoFonte : BaseEntity
{
    public Guid FonteDadosId { get; set; }
    public int Versao { get; set; }
    public FormatoMapeamento Formato { get; set; }
    public string ConfigJson { get; set; } = "{}";
    public EstadoMapeamento Estado { get; set; } = EstadoMapeamento.Rascunho;
    public string CriadoPor { get; set; } = string.Empty;
}
