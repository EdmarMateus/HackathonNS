using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Risco que o produto cobre. Decide a regra do evento de sinistro (níveis de seca ou gatilho/saída de excesso).</summary>
public enum RiscoCoberto
{
    /// <summary>Falta de chuva: paga quando a chuva acumulada fica abaixo dos limites dos níveis.</summary>
    [Description("Seca")] Seca = 1,
    /// <summary>Chuva a mais: paga quando a chuva acumulada passa o gatilho (% da normal); paga tudo na saída.</summary>
    [Description("Excesso de chuva")] ExcessoChuva = 2
}
