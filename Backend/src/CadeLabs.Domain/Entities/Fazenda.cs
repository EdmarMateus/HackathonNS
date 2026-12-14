using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Domain.Entities;

public class Fazenda : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public Localizacao Localizacao { get; set; } = new();
    /// <summary>Sempre em hectares (4 casas). É o valor que o prémio, o capital e o simulador usam.</summary>
    public decimal AreaHectares { get; set; }
    /// <summary>Unidade em que a área foi introduzida (só para mostrar). Registos antigos: ha.</summary>
    public UnidadeArea AreaUnidade { get; set; } = UnidadeArea.Ha;
    /// <summary>Valor tal como foi introduzido, na <see cref="AreaUnidade"/>. Nulo nos registos antigos (= AreaHectares).</summary>
    public decimal? AreaValorOriginal { get; set; }
    public Guid AgricultorId { get; set; }
}
