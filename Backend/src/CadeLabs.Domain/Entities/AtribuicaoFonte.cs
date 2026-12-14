using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Que fonte serve cada província (e região), com que papel e prioridade (1 = primeira).
/// Também guarda o mapa província → região climática, que vem do seed e está a validar com o INAMET.
/// </summary>
public class AtribuicaoFonte : BaseEntity
{
    public RegiaoClimatica RegiaoClimatica { get; set; }
    public Provincia Provincia { get; set; }
    public Guid FonteDadosId { get; set; }
    public PapelFonte Papel { get; set; }
    public int Prioridade { get; set; }
    /// <summary>Falso enquanto o INAMET não confirmar que a província pertence a esta região.</summary>
    public bool RegiaoValidada { get; set; }
    /// <summary>Margem de erro (linha gravada) usada na última decisão que tirou a fonte de sombra. Nula se nunca passou pelo gate.</summary>
    public Guid? MargemErroFonteId { get; set; }
}
