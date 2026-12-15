using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Que versão de cada parâmetro foi usada por um produto, simulação, apólice ou evento. Permite refazer o cálculo antigo
/// com os mesmos números depois de o parâmetro mudar. Sem chave estrangeira: a entidade pode ser de qualquer tabela.
/// </summary>
public class LigacaoParametro : BaseEntity
{
    public TipoEntidadeParametro EntidadeTipo { get; set; }
    public Guid EntidadeId { get; set; }
    public string ParametroCodigo { get; set; } = string.Empty;
    public int VersaoParametro { get; set; }
    public EstadoParametro EstadoNaAltura { get; set; }
    /// <summary>Motivo registado para usar um parâmetro que não é Oficial nem Calibrado (obrigatório ao publicar um produto).</summary>
    public string? MotivoNaoOficial { get; set; }
}
