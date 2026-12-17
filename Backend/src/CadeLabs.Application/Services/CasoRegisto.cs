using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class CasoRegisto(
    ICasoRepository repository,
    IApoliceRepository apoliceRepository,
    IAuditoriaService auditoria,
    IClock clock) : ICasoRegisto
{
    public const string AutorMotor = "Motor paramétrico";

    public async Task<Caso> AbrirAsync(Guid agricultorId, Guid? apoliceId, TipoCaso tipo, PrioridadeCaso prioridade, OrigemCaso origem,
        string assunto, string descricao, string autor, PerfilActor perfil, CancellationToken ct)
    {
        var sequencia = await repository.ProximaSequenciaAsync(ct);
        var caso = new Caso
        {
            Sequencia = sequencia,
            Numero = $"PR-{sequencia:0000}",
            Referencia = $"PR-{sequencia:0000}",
            Tipo = tipo,
            Estado = EstadoCaso.Aberto,
            Prioridade = prioridade,
            Origem = origem,
            AgricultorId = agricultorId,
            ApoliceId = apoliceId,
            Assunto = assunto,
            Descricao = descricao,
            CreatedAt = clock.AgoraUtc
        };
        await repository.AddAsync(caso, ct);
        await AdicionarEventoAsync(caso, autor, perfil, TipoEventoCaso.Criacao, $"Processo {caso.Numero} aberto: {assunto}", true, ct);

        var detalhe = $"{caso.Numero} ({tipo}) aberto: {assunto}";
        if (origem == OrigemCaso.Sistema)
            await auditoria.RegistarSistemaAsync(AccoesAuditoria.CriarCaso, EntidadesAuditoria.Caso, caso.Id, detalhe, ct);
        else
            await auditoria.RegistarAsync(AccoesAuditoria.CriarCaso, EntidadesAuditoria.Caso, caso.Id, detalhe, ct);
        return caso;
    }

    public async Task<Caso?> AbrirAutomaticoAsync(Apolice apolice, TipoCaso tipo, PrioridadeCaso prioridade, string assunto, string descricao, CancellationToken ct)
    {
        if ((await repository.ListAbertosByApoliceAsync(apolice.Id, ct)).Any(c => c.Tipo == tipo))
            return null;
        var agricultorId = await apoliceRepository.GetAgricultorIdAsync(apolice.Id, ct)
            ?? throw new NotFoundException("Agricultor da apólice não encontrado.");
        return await AbrirAsync(agricultorId, apolice.Id, tipo, prioridade, OrigemCaso.Sistema, assunto, descricao,
            AutorMotor, PerfilActor.Sistema, ct);
    }

    public async Task AdicionarEventoAsync(Caso caso, string autor, PerfilActor perfil, TipoEventoCaso tipo, string texto, bool visivelAgricultor, CancellationToken ct)
    {
        await repository.AddEventoAsync(new CasoEvento
        {
            CasoId = caso.Id,
            Em = clock.AgoraUtc,
            Autor = autor.Length > 150 ? autor[..150] : autor,
            Perfil = perfil,
            Tipo = tipo,
            Texto = texto.Length > 4000 ? texto[..4000] : texto,
            VisivelAgricultor = visivelAgricultor
        }, ct);
        caso.UpdatedAt = clock.AgoraUtc;
    }

    public async Task<int> JuntarEvidenciaGgpenAsync(Guid apoliceId, string texto, string motivoPrioridade, CancellationToken ct)
    {
        var casos = await repository.ListAbertosByApoliceAsync(apoliceId, ct);
        foreach (var caso in casos)
        {
            await AdicionarEventoAsync(caso, "GGPEN (alerta externo)", PerfilActor.Sistema, TipoEventoCaso.Sistema, texto, false, ct);
            if (caso.Prioridade < PrioridadeCaso.Alta)
            {
                caso.Prioridade = PrioridadeCaso.Alta;
                caso.MotivoPrioridade = motivoPrioridade.Length > 500 ? motivoPrioridade[..500] : motivoPrioridade;
                await auditoria.RegistarSistemaAsync(AccoesAuditoria.PrioridadeCaso, EntidadesAuditoria.Caso, caso.Id,
                    $"{caso.Numero}: prioridade subiu para Alta ({caso.MotivoPrioridade}). O valor calculado não muda.", ct);
            }
        }
        return casos.Count;
    }

    public async Task AnotarCasosDaApoliceAsync(Guid apoliceId, TipoCaso? tipo, string texto, bool visivelAgricultor, EstadoCaso? novoEstado, CancellationToken ct)
    {
        foreach (var caso in (await repository.ListAbertosByApoliceAsync(apoliceId, ct)).Where(c => tipo is null || c.Tipo == tipo))
        {
            await AdicionarEventoAsync(caso, AutorMotor, PerfilActor.Sistema, TipoEventoCaso.Sistema, texto, visivelAgricultor, ct);
            if (novoEstado is not null)
                caso.Estado = novoEstado.Value;
        }
    }
}
