using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum EstadoApolice
{
    [Description("Cotada")] Cotada = 1,
    [Description("A aguardar pagamento")] AguardaPagamento = 2,
    [Description("Activa")] Activa = 3,
    [Description("Recusada")] Recusada = 4,
    [Description("Encerrada")] Encerrada = 5,
    /// <summary>De uma cultura ou de um modelo que já não existe (antes do Anexo A). Fica no histórico, sem cobertura nem acompanhamento.</summary>
    [Description("Arquivada (modelo anterior)")] Arquivada = 6
}
