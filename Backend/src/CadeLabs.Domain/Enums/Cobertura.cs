using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>
/// Estado de cobertura de dados de uma zona, sempre calculado (nunca escrito à mão). Ordenado: cada estado inclui o anterior.
/// SemDados: nem estação nem grelha. SoGrelha: só células de satélite (CHIRPS, simuladas ou reais), resultado Preliminar.
/// EstacaoParcial: pelo menos uma estação validada com série e completude acima dos mínimos.
/// Calibrada: além disso, calibração e margem de erro Homologadas na região (hoje nenhuma, TODO(P11b)).
/// </summary>
public enum EstadoCobertura
{
    [Description("Sem dados")] SemDados = 1,
    [Description("Só grelha de satélite")] SoGrelha = 2,
    [Description("Estação com série (parcial)")] EstacaoParcial = 3,
    [Description("Calibrada")] Calibrada = 4
}

/// <summary>Nível de uma zona geográfica. Só Provincia por agora; Municipio fica para o TODO(P1g).</summary>
public enum NivelZona
{
    [Description("Província")] Provincia = 1
}
