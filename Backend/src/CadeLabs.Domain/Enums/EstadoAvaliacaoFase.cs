using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum EstadoAvaliacaoFase
{
    [Description("Em observação")] EmObservacao = 1,
    [Description("Fechada")] Fechada = 2,
    [Description("Suspensa por dados insuficientes")] SuspensaDadosInsuficientes = 3
}
