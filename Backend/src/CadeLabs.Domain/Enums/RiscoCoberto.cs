using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Risco que o produto cobre. A regra é sempre a tabela de A.5; Seca e ExcessoChuva sozinhos são de produtos antigos.</summary>
public enum RiscoCoberto
{
    /// <summary>Falta de chuva: paga quando a chuva acumulada fica abaixo dos limites dos níveis.</summary>
    [Description("Seca")] Seca = 1,
    /// <summary>Chuva a mais: paga quando a chuva acumulada passa o gatilho (% da normal); paga tudo na saída.</summary>
    [Description("Excesso de chuva")] ExcessoChuva = 2,
    /// <summary>Os dois, pela tabela única do índice (Anexo A.5).</summary>
    [Description("Seca e excesso de chuva")] SecaEExcesso = 3
}
