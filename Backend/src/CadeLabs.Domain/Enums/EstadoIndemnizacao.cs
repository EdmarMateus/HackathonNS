using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum EstadoIndemnizacao
{
    /// <summary>Estado legado (antes da autorização): tratado como "a aguardar autorização".</summary>
    [Description("Calculada")] Calculada = 1,
    [Description("Paga (simulação)")] PagaSimulada = 2,
    [Description("Sem direito")] SemDireito = 3,
    [Description("A aguardar autorização")] AguardaAutorizacao = 4,
    [Description("Autorizada")] Autorizada = 5,
    [Description("Suspensa")] Suspensa = 6
}
