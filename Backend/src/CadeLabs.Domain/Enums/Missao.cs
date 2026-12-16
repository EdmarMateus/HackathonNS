using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum TipoMissao
{
    [Description("Vistoria de parcela")] VistoriaDeParcela = 1,
    [Description("Verificação de evento")] VerificacaoDeEvento = 2
}

/// <summary>Atribuida → EmCurso → Concluida; Atribuida ou EmCurso → Cancelada. Outras transições: 409.</summary>
public enum EstadoMissao
{
    [Description("Atribuída")] Atribuida = 1,
    [Description("Em curso")] EmCurso = 2,
    [Description("Concluída")] Concluida = 3,
    [Description("Cancelada")] Cancelada = 4
}
