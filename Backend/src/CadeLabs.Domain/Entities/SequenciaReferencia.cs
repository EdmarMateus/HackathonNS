namespace CadeLabs.Domain.Entities;

/// <summary>Último número atribuído por tipo de recurso e ano (ano 0 nos tipos sem ano na referência).</summary>
public class SequenciaReferencia
{
    public string Tipo { get; set; } = string.Empty;
    public int Ano { get; set; }
    public long Valor { get; set; }
}
