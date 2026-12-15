using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Quem forneceu o valor de um parâmetro actuarial.</summary>
public enum OrigemParametro
{
    [Description("NOSSA")] NOSSA = 1,
    [Description("INAMET")] INAMET = 2,
    [Description("Backtest")] Backtest = 3,
    [Description("Literatura")] Literatura = 4,
    [Description("Equipa CADE Labs")] EquipaCadeLabs = 5
}

/// <summary>Tipo de entidade que usou uma versão de um parâmetro (LigacaoParametro).</summary>
public enum TipoEntidadeParametro
{
    [Description("Produto")] Produto = 1,
    [Description("Simulação")] Simulacao = 2,
    [Description("Apólice")] Apolice = 3,
    [Description("Evento")] Evento = 4
}
