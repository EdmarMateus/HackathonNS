namespace CadeLabs.Domain.Interfaces;

public interface IDemoRepository
{
    /// <summary>
    /// Apaga agricultores "[DEMO]" (todos, ou só os dos e-mails indicados) e tudo o que depende deles:
    /// notificações, indemnizações, avaliações, apólices, parcelas e fazendas. Devolve quantos agricultores apagou.
    /// </summary>
    Task<int> RemoverAgricultoresDemoAsync(IReadOnlyCollection<string>? emails, CancellationToken ct);
}
