namespace CadeLabs.Application.Seguranca;

/// <summary>Contadores de curta duração (memória do processo) para limites por conta e bloqueios de emails sem conta.</summary>
public interface IContadoresTentativas
{
    /// <summary>Soma 1 e devolve o total; a contagem expira na validade indicada desde a primeira.</summary>
    int Incrementar(string chave, TimeSpan validade);
    DateTime? Bloqueio(string chave);
    void Bloquear(string chave, DateTime ate);
}
