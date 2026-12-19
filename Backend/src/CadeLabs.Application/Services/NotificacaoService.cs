using CadeLabs.Application.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class NotificacaoService(
    INotificacaoRepository repository,
    IParcelaRepository parcelaRepository,
    IFazendaRepository fazendaRepository,
    IClock clock,
    IUnitOfWork unitOfWork,
    IAcessoDadosService acesso) : INotificacaoService
{
    public async Task<IReadOnlyList<NotificacaoResponse>> ListAsync(Guid agricultorId, DateTime? desde, CancellationToken ct) =>
        (await repository.ListAsync(agricultorId, desde?.ToUniversalTime(), ct)).Select(ToResponse).ToList();

    public async Task<NotificacaoResponse> MarcarLidaAsync(Guid id, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Notificacao, id, ct);
        var notificacao = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Notificação não encontrada.");
        notificacao.Lida = true;
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(notificacao);
    }

    public Task<bool> NotificarAsync(Apolice apolice, TipoNotificacao tipo, string titulo, string mensagem, CancellationToken ct) =>
        NotificarAsync(apolice, tipo, titulo, mensagem, null, ct);

    public async Task<bool> NotificarAsync(
        Apolice apolice, TipoNotificacao tipo, string titulo, string mensagem, DateTime? criadaEm, CancellationToken ct)
    {
        var parcela = await parcelaRepository.GetByIdAsync(apolice.ParcelaId, ct)
            ?? throw new NotFoundException("Parcela não encontrada.");
        var fazenda = await fazendaRepository.GetByIdAsync(parcela.FazendaId, ct)
            ?? throw new NotFoundException("Fazenda não encontrada.");

        if (Domain.Regras.MarcaDemo.EhApolice(apolice.Numero)) titulo = $"{Domain.Regras.MarcaDemo.Aviso} {titulo}";
        if (await repository.ExistsAsync(fazenda.AgricultorId, apolice.Id, tipo, titulo, ct))
            return false;

        await repository.AddAsync(new Notificacao
        {
            AgricultorId = fazenda.AgricultorId,
            ApoliceId = apolice.Id,
            Tipo = tipo,
            Titulo = Cortar(titulo, MaxTitulo),
            Mensagem = Cortar(mensagem, MaxMensagem),
            CriadaEm = criadaEm ?? clock.AgoraUtc
        }, ct);
        return true;
    }

    public async Task NotificarAgricultorAsync(Guid agricultorId, Guid? apoliceId, TipoNotificacao tipo, string titulo, string mensagem, CancellationToken ct) =>
        await repository.AddAsync(new Notificacao
        {
            AgricultorId = agricultorId,
            ApoliceId = apoliceId,
            Tipo = tipo,
            Titulo = Cortar(titulo, MaxTitulo),
            Mensagem = Cortar(mensagem, MaxMensagem),
            CriadaEm = clock.AgoraUtc
        }, ct);

    private const int MaxTitulo = 150;
    private const int MaxMensagem = 1000;

    private static string Cortar(string texto, int max) => texto.Length <= max ? texto : texto[..(max - 1)] + "…";

    private static NotificacaoResponse ToResponse(Notificacao n) =>
        new(n.Id, n.AgricultorId, n.ApoliceId, n.Tipo, n.Tipo.GetDescription(), n.Titulo, n.Mensagem, n.Lida, n.CriadaEm);
}
