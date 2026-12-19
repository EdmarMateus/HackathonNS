using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>Avisos do Inspector: missão atribuída ou cancelada, resposta do agricultor à visita e revisão do relatório.</summary>
public interface IAvisosInspectorService
{
    /// <summary>Só acrescenta: vai na mesma gravação da acção que o originou.</summary>
    Task AvisarAsync(Missao missao, string titulo, string mensagem, CancellationToken ct);
    /// <summary>Avisa a equipa da NOSSA sobre uma missão (também sem gravar).</summary>
    Task AvisarEquipaAsync(Missao missao, string titulo, string mensagem, CancellationToken ct);
    Task<IReadOnlyList<NotificacaoEquipaResponse>> ListarAsync(bool soPorLer, CancellationToken ct);
    Task<NotificacaoEquipaResponse> MarcarLidaAsync(Guid id, CancellationToken ct);
}

public class AvisosInspectorService(INotificacaoEquipaRepository avisos, IActorContext actor, IClock clock, IUnitOfWork unitOfWork) : IAvisosInspectorService
{
    private const int Limite = 50;

    public Task AvisarAsync(Missao missao, string titulo, string mensagem, CancellationToken ct) =>
        avisos.AddAsync(Novo(missao, missao.InspectorId, titulo, mensagem), ct);

    public Task AvisarEquipaAsync(Missao missao, string titulo, string mensagem, CancellationToken ct) =>
        avisos.AddAsync(Novo(missao, null, titulo, mensagem), ct);

    public async Task<IReadOnlyList<NotificacaoEquipaResponse>> ListarAsync(bool soPorLer, CancellationToken ct) =>
        (await avisos.ListAsync(InspectorActual(), soPorLer, Limite, ct)).Select(ToResponse).ToList();

    public async Task<NotificacaoEquipaResponse> MarcarLidaAsync(Guid id, CancellationToken ct)
    {
        var aviso = await avisos.GetByIdAsync(id, ct);
        if (aviso is null || aviso.InspectorId != InspectorActual()) throw new NotFoundException("Notificação não encontrada.");
        if (!aviso.Lida)
        {
            aviso.Lida = true;
            await unitOfWork.SaveChangesAsync(ct);
        }
        return ToResponse(aviso);
    }

    internal static NotificacaoEquipaResponse ToResponse(NotificacaoEquipa n) =>
        new(n.Id, n.Titulo, n.Mensagem, n.PropostaId, n.Lida, n.CriadaEm, n.MissaoId);

    private NotificacaoEquipa Novo(Missao m, Guid? inspector, string titulo, string mensagem) => new()
    {
        Titulo = Cortar(titulo, 150), Mensagem = Cortar(mensagem, 1000), MissaoId = m.Id, PropostaId = m.PropostaId, InspectorId = inspector,
        CriadaEm = clock.AgoraUtc, CreatedAt = clock.AgoraUtc
    };

    private Guid InspectorActual() => actor.Perfil == PerfilActor.Inspector && Guid.TryParse(actor.Sub, out var id) ? id
        : throw new NotFoundException("Notificação não encontrada.");

    private static string Cortar(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
