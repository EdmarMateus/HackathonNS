using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>Versão publicada de um conjunto de dados (ex.: CHIRPS v3 preliminar). Única por fonte e versão.</summary>
public class VersaoConjuntoDados : BaseEntity
{
    public Guid FonteDadosId { get; set; }
    public string Versao { get; set; } = string.Empty;
    public EstadoVersao Estado { get; set; } = EstadoVersao.Preliminar;
    public DateTime? PublicadaEm { get; set; }
}
