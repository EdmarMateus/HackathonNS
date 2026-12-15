using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum MotivoRevogacaoSessao
{
    /// <summary>Substituída por outra na renovação (rotação). Os access tokens já emitidos valem até expirar.</summary>
    [Description("Rodada")] Rodada = 1,
    [Description("Saída")] Saida = 2,
    [Description("Palavra-passe alterada")] PalavraPasseAlterada = 3,
    [Description("Utilizador bloqueado ou desactivado")] UtilizadorInactivo = 4,
    /// <summary>Um refresh já usado voltou a aparecer: a família inteira é revogada.</summary>
    [Description("Refresh reutilizado")] Reutilizacao = 5
}
