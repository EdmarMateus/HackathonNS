using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Seguranca;

/// <summary>Recursos pedidos por id que pertencem a um agricultor.</summary>
public enum RecursoProtegido
{
    Agricultor = 1,
    Fazenda = 2,
    Parcela = 3,
    Apolice = 4,
    /// <summary>A explicação é da apólice (mesmo id).</summary>
    Explicacao = 5,
    /// <summary>Indemnização: a ordem de pagamento ao agricultor.</summary>
    Indemnizacao = 6,
    Caso = 7,
    Notificacao = 8
}

/// <summary>
/// Autorização por objecto, num único sítio (P13a): o Cliente só chega aos recursos do seu AgricultorId; os outros dão
/// 404 (não 403, para não revelar que existem). Gestor e Operador vêem tudo. O Inspector só as missões atribuídas.
/// TODO(P13c): missões do Inspector; até lá o Inspector não chega a nenhum recurso por id.
/// TODO(P13b): propostas, cotações guardadas e eventos por agricultor ainda não existem como recursos com id.
/// </summary>
public interface IAcessoDadosService
{
    /// <summary>Lança NotFoundException se o actor não puder ver o recurso (ou se não existir).</summary>
    Task ExigirAsync(RecursoProtegido recurso, Guid id, CancellationToken ct);
}

public class AcessoDadosService(
    IActorContext actor,
    IApoliceRepository apolices,
    IParcelaRepository parcelas,
    IFazendaRepository fazendas,
    IIndemnizacaoRepository indemnizacoes,
    ICasoRepository casos,
    INotificacaoRepository notificacoes) : IAcessoDadosService
{
    public async Task ExigirAsync(RecursoProtegido recurso, Guid id, CancellationToken ct)
    {
        switch (actor.Perfil)
        {
            case PerfilActor.Sistema or PerfilActor.Gestor or PerfilActor.Operador or PerfilActor.FuncionarioNossa:
                return;
            case PerfilActor.Agricultor:
                if (!EscopoCliente.PodeVer(actor, await DonoAsync(recurso, id, ct)))
                    throw NaoEncontrado(recurso);
                return;
            default: // Inspector: só missões atribuídas (ainda sem recursos).
                throw NaoEncontrado(recurso);
        }
    }

    /// <summary>AgricultorId dono do recurso; null se o recurso não existir.</summary>
    private async Task<Guid?> DonoAsync(RecursoProtegido recurso, Guid id, CancellationToken ct) => recurso switch
    {
        RecursoProtegido.Agricultor => id,
        RecursoProtegido.Fazenda => (await fazendas.GetByIdAsync(id, ct))?.AgricultorId,
        RecursoProtegido.Parcela => await (await parcelas.GetByIdAsync(id, ct) is { } p
            ? DonoAsync(RecursoProtegido.Fazenda, p.FazendaId, ct) : Task.FromResult<Guid?>(null)),
        RecursoProtegido.Apolice or RecursoProtegido.Explicacao => await apolices.GetAgricultorIdAsync(id, ct),
        RecursoProtegido.Indemnizacao => await (await indemnizacoes.GetByIdAsync(id, ct) is { } i
            ? apolices.GetAgricultorIdAsync(i.ApoliceId, ct) : Task.FromResult<Guid?>(null)),
        RecursoProtegido.Caso => (await casos.GetByIdAsync(id, ct))?.AgricultorId,
        RecursoProtegido.Notificacao => (await notificacoes.GetByIdAsync(id, ct))?.AgricultorId,
        _ => null
    };

    private static NotFoundException NaoEncontrado(RecursoProtegido recurso) => new(recurso switch
    {
        RecursoProtegido.Agricultor => "Agricultor não encontrado.",
        RecursoProtegido.Fazenda => "Fazenda não encontrada.",
        RecursoProtegido.Parcela => "Parcela não encontrada.",
        RecursoProtegido.Apolice or RecursoProtegido.Explicacao => "Apólice não encontrada.",
        RecursoProtegido.Indemnizacao => "Indemnização não encontrada.",
        RecursoProtegido.Caso => "Processo não encontrado.",
        RecursoProtegido.Notificacao => "Notificação não encontrada.",
        _ => "Recurso não encontrado."
    });
}
