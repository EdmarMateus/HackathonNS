using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

/// <summary>Autorização e pagamento (simulado) das indemnizações. O valor calculado nunca é alterado aqui.</summary>
public class IndemnizacaoService(
    IIndemnizacaoRepository repository,
    IApoliceRepository apoliceRepository,
    INotificacaoService notificacaoService,
    ICasoRegisto casoRegisto,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork) : IIndemnizacaoService
{
    public async Task<IReadOnlyList<IndemnizacaoListaResponse>> ListAsync(EstadoIndemnizacao? estado, Guid? apoliceId, Guid? agricultorId, CancellationToken ct) =>
        (await repository.ListAsync(estado, apoliceId, agricultorId, ct)).Select(ToLista).ToList();

    public async Task<IndemnizacaoListaResponse> AutorizarAsync(Guid id, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "autorizar pagamentos");
        var (indemnizacao, apolice, agricultorId) = await CarregarAsync(id, ct);
        if (!RegrasIndemnizacao.PodeAutorizar(indemnizacao.Estado))
            throw new DomainException($"Só se autoriza uma indemnização a aguardar autorização. Estado actual: {indemnizacao.Estado.GetDescription()}.");

        indemnizacao.Estado = EstadoIndemnizacao.Autorizada;
        indemnizacao.AutorizadoPor = actor.Nome;
        indemnizacao.AutorizadoEm = clock.AgoraUtc;

        await auditoria.RegistarAsync(AccoesAuditoria.AutorizarIndemnizacao, EntidadesAuditoria.Indemnizacao, indemnizacao.Id,
            $"Indemnização de {indemnizacao.ValorCalculado.ToValor()} AOA da apólice {apolice.Numero} autorizada.", ct);
        await notificacaoService.NotificarAgricultorAsync(agricultorId, apolice.Id, TipoNotificacao.Indemnizacao,
            $"Pagamento autorizado: {indemnizacao.ValorCalculado.ToValor()} AOA",
            $"A indemnização de {indemnizacao.ValorCalculado.ToValor()} AOA da apólice {apolice.Numero} foi autorizada. O pagamento segue em breve.", ct);
        await casoRegisto.AnotarCasosDaApoliceAsync(apolice.Id, TipoCaso.IndemnizacaoAcimaDoLimite,
            $"Pagamento de {indemnizacao.ValorCalculado.ToValor()} AOA autorizado por {actor.Nome}.", true, EstadoCaso.Decidido, ct);

        await unitOfWork.SaveChangesAsync(ct);
        return await GetListaAsync(indemnizacao.Id, ct);
    }

    public async Task<IndemnizacaoListaResponse> ConfirmarPagamentoSimuladoAsync(Guid id, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "confirmar pagamentos");
        var (indemnizacao, apolice, agricultorId) = await CarregarAsync(id, ct);
        if (indemnizacao.Estado == EstadoIndemnizacao.PagaSimulada)
            return await GetListaAsync(indemnizacao.Id, ct); // idempotente
        if (!RegrasIndemnizacao.PodeConfirmarPagamento(indemnizacao.Estado))
            throw new DomainException(indemnizacao.Estado == EstadoIndemnizacao.SemDireito
                ? "Esta apólice não tem direito a indemnização: não há nada a pagar."
                : $"Só se paga uma indemnização autorizada. Estado actual: {indemnizacao.Estado.GetDescription()}.");

        indemnizacao.Estado = EstadoIndemnizacao.PagaSimulada;
        indemnizacao.PagoEm = clock.AgoraUtc;

        await auditoria.RegistarAsync(AccoesAuditoria.ConfirmarPagamentoSimulado, EntidadesAuditoria.Indemnizacao, indemnizacao.Id,
            $"Pagamento simulado de {indemnizacao.ValorCalculado.ToValor()} AOA da apólice {apolice.Numero}.", ct);
        await notificacaoService.NotificarAgricultorAsync(agricultorId, apolice.Id, TipoNotificacao.Indemnizacao,
            $"Recebeu {indemnizacao.ValorCalculado.ToValor()} AOA (pagamento simulado)",
            $"Recebeu {indemnizacao.ValorCalculado.ToValor()} AOA (pagamento simulado) da apólice {apolice.Numero}. {indemnizacao.Explicacao}", ct);
        await casoRegisto.AnotarCasosDaApoliceAsync(apolice.Id, null,
            $"Pagamento de {indemnizacao.ValorCalculado.ToValor()} AOA feito (simulação).", true, null, ct);

        await unitOfWork.SaveChangesAsync(ct);
        return await GetListaAsync(indemnizacao.Id, ct);
    }

    public async Task<IndemnizacaoListaResponse> SuspenderEGravarAsync(Guid id, string? motivo, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "suspender pagamentos");
        var texto = motivo?.Trim();
        if (string.IsNullOrEmpty(texto) || texto.Length < 5)
            throw new DomainException("Indique o motivo da suspensão (o que falta), com pelo menos 5 caracteres. O agricultor vai lê-lo.");
        await SuspenderAsync(id, texto, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetListaAsync(id, ct);
    }

    public async Task<IndemnizacaoListaResponse> RetomarEGravarAsync(Guid id, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "retomar pagamentos");
        await RetomarAsync(id, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetListaAsync(id, ct);
    }

    public async Task SuspenderAsync(Guid id, string motivo, CancellationToken ct)
    {
        var (indemnizacao, apolice, agricultorId) = await CarregarAsync(id, ct);
        if (!RegrasIndemnizacao.PodeSuspender(indemnizacao.Estado))
            throw new DomainException($"Não se pode suspender uma indemnização no estado {indemnizacao.Estado.GetDescription()}.");

        indemnizacao.Estado = EstadoIndemnizacao.Suspensa;
        await auditoria.RegistarAsync(AccoesAuditoria.SuspenderIndemnizacao, EntidadesAuditoria.Indemnizacao, indemnizacao.Id,
            $"Pagamento de {indemnizacao.ValorCalculado.ToValor()} AOA da apólice {apolice.Numero} suspenso. Motivo: {motivo}", ct);
        await notificacaoService.NotificarAgricultorAsync(agricultorId, apolice.Id, TipoNotificacao.Indemnizacao,
            "Pagamento em espera",
            $"O pagamento de {indemnizacao.ValorCalculado.ToValor()} AOA da apólice {apolice.Numero} está em espera. " +
            $"O que falta: {motivo} Vamos avisar quando estiver resolvido.", ct);
    }

    public async Task RetomarAsync(Guid id, CancellationToken ct)
    {
        var (indemnizacao, apolice, agricultorId) = await CarregarAsync(id, ct);
        if (!RegrasIndemnizacao.PodeRetomar(indemnizacao.Estado))
            throw new DomainException($"Só se retoma um pagamento suspenso. Estado actual: {indemnizacao.Estado.GetDescription()}.");

        indemnizacao.Estado = RegrasIndemnizacao.EstadoAoRetomar(indemnizacao.AutorizadoEm);
        await auditoria.RegistarAsync(AccoesAuditoria.RetomarIndemnizacao, EntidadesAuditoria.Indemnizacao, indemnizacao.Id,
            $"Pagamento da apólice {apolice.Numero} retomado → {indemnizacao.Estado.GetDescription()}.", ct);
        await notificacaoService.NotificarAgricultorAsync(agricultorId, apolice.Id, TipoNotificacao.Indemnizacao,
            "Pagamento retomado",
            indemnizacao.Estado == EstadoIndemnizacao.Autorizada
                ? $"O pagamento de {indemnizacao.ValorCalculado.ToValor()} AOA já não está em espera. Segue em breve."
                : $"O pagamento de {indemnizacao.ValorCalculado.ToValor()} AOA já não está em espera e aguarda a autorização final.", ct);
    }

    private async Task<(Indemnizacao Indemnizacao, Apolice Apolice, Guid AgricultorId)> CarregarAsync(Guid id, CancellationToken ct)
    {
        var indemnizacao = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Indemnização não encontrada.");
        var apolice = await apoliceRepository.GetByIdAsync(indemnizacao.ApoliceId, ct) ?? throw new NotFoundException("Apólice não encontrada.");
        var agricultorId = await apoliceRepository.GetAgricultorIdAsync(apolice.Id, ct) ?? throw new NotFoundException("Agricultor não encontrado.");
        return (indemnizacao, apolice, agricultorId);
    }

    private async Task<IndemnizacaoListaResponse> GetListaAsync(Guid id, CancellationToken ct)
    {
        var indemnizacao = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Indemnização não encontrada.");
        var lista = await repository.ListAsync(null, indemnizacao.ApoliceId, null, ct);
        return ToLista(lista.First(x => x.Indemnizacao.Id == id) with { Indemnizacao = indemnizacao });
    }

    internal static IndemnizacaoListaResponse ToLista(IndemnizacaoResumo r) =>
        new(r.Indemnizacao.Id, new ApoliceRefResponse(r.ApoliceId, r.NumeroApolice), new PessoaRefResponse(r.AgricultorId, r.AgricultorNome),
            r.Indemnizacao.ValorCalculado, r.Indemnizacao.Estado, r.Indemnizacao.Estado.GetDescription(), r.Indemnizacao.AutorizadoPor,
            r.Indemnizacao.AutorizadoEm, r.Indemnizacao.PagoEm, r.Indemnizacao.Explicacao, r.Indemnizacao.CalculadaEm);

    internal static IndemnizacaoResponse ToResponse(Indemnizacao i) =>
        new(i.Id, i.ValorCalculado, i.Estado, i.Estado.GetDescription(), i.Explicacao, i.CalculadaEm, i.AutorizadoPor, i.AutorizadoEm, i.PagoEm);
}
