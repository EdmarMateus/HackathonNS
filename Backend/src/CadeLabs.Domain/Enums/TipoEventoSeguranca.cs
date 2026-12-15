using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Eventos da auditoria de segurança (contas, sessões e chaves).</summary>
public enum TipoEventoSeguranca
{
    [Description("Entrada com sucesso")] EntradaComSucesso = 1,
    /// <summary>Credenciais erradas, conta inactiva ou tentativa durante um bloqueio.</summary>
    [Description("Entrada falhada")] EntradaFalhada = 2,
    [Description("Bloqueio temporário")] BloqueioTemporario = 3,
    [Description("Refresh reutilizado")] RefreshReutilizado = 4,
    [Description("Conta criada")] ContaCriada = 5,
    [Description("Estado da conta alterado")] EstadoContaAlterado = 6,
    [Description("Palavra-passe alterada")] PalavraPasseAlterada = 7,
    [Description("Saída")] Saida = 8,
    [Description("Chave de assinatura rodada")] ChaveAssinaturaRodada = 9
}
