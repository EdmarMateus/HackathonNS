using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum EstadoIndemnizacao
{
    [Description("Calculada")] Calculada = 1,
    [Description("Paga (simulação)")] PagaSimulada = 2,
    [Description("Sem direito")] SemDireito = 3
}
