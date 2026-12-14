using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Sistema que enviou a leitura no fluxo antigo (observacoes_chuva). Não confundir com a entidade FonteDados.</summary>
public enum OrigemDados
{
    [Description("INAMET")] Inamet = 1,
    [Description("GGPEN")] Ggpen = 2,
    [Description("Simulada")] Simulada = 3
}
