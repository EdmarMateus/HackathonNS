using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Trabalhos;

namespace CadeLabs.Application.Interfaces;

/// <summary>Um ficheiro tal como chegou no pedido: caminho (com a pasta, se houver) e conteúdo. Um .zip é aberto pelo serviço.</summary>
public record FicheiroRecebidoPacote(string Caminho, byte[] Conteudo);

/// <summary>
/// Importação de um pacote de ficheiros (uma pasta por província, um ficheiro por estação). Cada ficheiro passa pelo
/// onboarding (lote próprio, original imutável com hash, relatório próprio); o pacote junta o resumo. Validar e aceitar
/// correm como trabalhos em segundo plano. Um ficheiro com erro nunca bloqueia os outros.
/// </summary>
public interface IPacoteImportacaoService
{
    /// <summary>Guarda os ficheiros (um lote por ficheiro) e enfileira a validação. O mesmo pacote devolve o mesmo (Novo = false).</summary>
    Task<PacoteResponse> ReceberAsync(string nome, IReadOnlyList<FicheiroRecebidoPacote> ficheiros, Guid? fonteId, CancellationToken ct);
    /// <summary>Pacote com o resumo e o estado do último trabalho (progresso).</summary>
    Task<PacoteResponse> ResumoAsync(Guid id, CancellationToken ct);
    /// <summary>Enfileira a aceitação dos ficheiros validados.</summary>
    Task<PacoteResponse> AceitarAsync(Guid id, CancellationToken ct);

    /// <summary>Executado pelo trabalho ValidarPacote.</summary>
    Task<object> ExecutarValidacaoAsync(Guid id, IProgressoTrabalho progresso, CancellationToken ct);
    /// <summary>Executado pelo trabalho AceitarPacote.</summary>
    Task<object> ExecutarAceitacaoAsync(Guid id, Guid trabalhoId, IProgressoTrabalho progresso, CancellationToken ct);
}
