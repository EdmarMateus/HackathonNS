using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

/// <summary>Casos (processos PR-0001…): abertos pelo motor, pelo agricultor ou por um funcionário; decididos pelo funcionário.</summary>
public class CasoService(
    ICasoRepository repository,
    ICasoRegisto casoRegisto,
    IAgricultorRepository agricultorRepository,
    IApoliceRepository apoliceRepository,
    IIndemnizacaoRepository indemnizacaoRepository,
    IIndemnizacaoService indemnizacaoService,
    IEventoRecebidoRepository eventoRepository,
    IParcelaRepository parcelaRepository,
    IFazendaRepository fazendaRepository,
    IExplicacaoService explicacaoService,
    IEventoSinistroService eventosSinistro,
    INotificacaoService notificacaoService,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    IAcessoDadosService acesso,
    IAccoesDisponiveis? accoes = null,
    IMissaoRepository? missoes = null) : ICasoService
{
    public async Task<CasoDetalheResponse> CriarAsync(CreateCasoRequest request, CancellationToken ct)
    {
        var assunto = request.Assunto?.Trim() ?? string.Empty;
        var descricao = request.Descricao?.Trim() ?? string.Empty;
        if (assunto.Length is < 3 or > 200)
            throw new DomainException("Indique o assunto (3 a 200 caracteres).");
        if (descricao.Length is < 3 or > 4000)
            throw new DomainException("Descreva o pedido (3 a 4000 caracteres).");
        if (actor.Perfil == PerfilActor.Inspector)
            throw new AccaoNaoPermitidaException("O inspector não abre processos; trabalha nas missões que lhe são atribuídas.");

        await acesso.ExigirAsync(RecursoProtegido.Agricultor, request.AgricultorId, ct); // o Cliente só abre processos seus
        var agricultor = await agricultorRepository.GetByIdAsync(request.AgricultorId, ct)
            ?? throw new NotFoundException("Agricultor não encontrado.");
        if (request.ApoliceId is { } apoliceId)
        {
            _ = await apoliceRepository.GetByIdAsync(apoliceId, ct) ?? throw new NotFoundException("Apólice não encontrada.");
            if (await apoliceRepository.GetAgricultorIdAsync(apoliceId, ct) != agricultor.Id)
                throw new DomainException("Essa apólice não pertence a este agricultor.");
        }

        var origem = actor.Perfil == PerfilActor.Agricultor ? OrigemCaso.Agricultor
            : actor.Perfil.EhFuncionarioNossa() ? OrigemCaso.Funcionario : OrigemCaso.Sistema;
        var tipo = origem == OrigemCaso.Agricultor ? TipoCaso.Reclamacao : TipoCaso.Outro;

        var caso = await casoRegisto.AbrirAsync(agricultor.Id, request.ApoliceId, tipo, PrioridadeCaso.Normal, origem,
            assunto, descricao, actor.Nome, actor.Perfil, ct);
        // A9: assunto do catálogo, submissão e prazo de resposta.
        if (request.AssuntoCodigo is { } codigo && Enum.IsDefined(codigo)) caso.AssuntoCodigo = codigo.ToString();
        caso.SubmetidoEm = clock.AgoraUtc;
        caso.PrazoResposta = CasoFluxoService.Prazo(clock.AgoraUtc, caso.Prioridade);
        await casoRegisto.AdicionarEventoAsync(caso, actor.Nome, actor.Perfil, TipoEventoCaso.Mensagem, descricao, true, ct);
        await notificacaoService.NotificarAgricultorAsync(agricultor.Id, request.ApoliceId, TipoNotificacao.Caso,
            $"Pedido recebido: {caso.Numero}",
            $"Recebemos o seu pedido \"{assunto}\". O número do processo é {caso.Numero}. Vamos responder aqui.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetAsync(caso.Id, ct);
    }

    public async Task<IReadOnlyList<CasoResumoResponse>> ListAsync(EstadoCaso? estado, TipoCaso? tipo, PrioridadeCaso? prioridade, Guid? agricultorId, CancellationToken ct) =>
        (await repository.ListAsync(estado, tipo, prioridade, agricultorId, ct))
            .Where(r => r.Caso.Estado != EstadoCaso.Rascunho || (actor.Perfil == PerfilActor.Agricultor && actor.AgricultorId == r.Caso.AgricultorId))
            .Select(r => new CasoResumoResponse(r.Caso.Id, r.Caso.Numero, r.Caso.Tipo, r.Caso.Tipo.GetDescription(), r.Caso.Estado,
                r.Caso.Estado.GetDescription(), r.Caso.Prioridade, r.Caso.Origem, r.Caso.Assunto,
                new PessoaRefResponse(r.Caso.AgricultorId, r.AgricultorNome), r.Caso.ApoliceId, r.NumeroApolice, r.Caso.CreatedAt,
                r.Caso.MotivoPrioridade) { Referencia = r.Caso.Referencia ?? r.Caso.Numero })
            .ToList();

    public async Task<CasoDetalheResponse> GetAsync(Guid id, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Caso, id, ct);
        var resumo = await repository.GetResumoAsync(id, ct) ?? throw new NotFoundException("Processo não encontrado.");
        var caso = resumo.Caso;
        if (caso.Estado == EstadoCaso.Rascunho && actor.Perfil != PerfilActor.Agricultor)
            throw new NotFoundException("Processo não encontrado."); // A9: rascunho invisível ao staff

        ApoliceResponse? apolice = null;
        AcompanhamentoResponse? acompanhamento = null;
        IndemnizacaoResponse? indemnizacao = null;
        IReadOnlyList<EventoResponse> eventos = [];
        EstadoApolice? estadoApolice = null;

        if (caso.ApoliceId is { } apoliceId)
        {
            var explicacao = await explicacaoService.GetAsync(apoliceId, ct);
            apolice = explicacao.Apolice;
            acompanhamento = explicacao.Acompanhamento;
            indemnizacao = explicacao.Indemnizacao;
            estadoApolice = explicacao.Apolice.Estado;

            var entidade = await apoliceRepository.GetByIdAsync(apoliceId, ct);
            var parcela = entidade is null ? null : await parcelaRepository.GetByIdAsync(entidade.ParcelaId, ct);
            var fazenda = parcela is null ? null : await fazendaRepository.GetByIdAsync(parcela.FazendaId, ct);
            if (fazenda is not null && entidade is not null)
                eventos = (await eventoRepository.ListByProvinciaAsync(fazenda.Localizacao.Provincia,
                        clock.ParaUtc(entidade.DataSementeira, TimeOnly.MinValue), 20, ct))
                    .Select(EventoProcessor.ToResponse).ToList();
        }

        var agricultorVe = actor.Perfil == PerfilActor.Agricultor;
        var linha = (await repository.ListEventosAsync(caso.Id, ct))
            .Where(e => !agricultorVe || e.VisivelAgricultor)
            .Select(e => new CasoEventoResponse(e.Id, e.Autor, e.Perfil, e.Texto, e.VisivelAgricultor, e.Tipo, e.Em))
            .ToList();

        var decisoes = agricultorVe
            ? []
            : RegrasCaso.DecisoesPossiveis(caso.Estado, caso.Tipo, indemnizacao?.Estado, estadoApolice)
                .Select(d => new DecisaoPossivelResponse(d, d.GetDescription(), RegrasCaso.ExigemMotivo.Contains(d)))
                .ToList();

        var missao = missoes is null ? null : await missoes.GetPorCasoAsync(caso.Id, ct);
        return new CasoDetalheResponse(caso.Id, caso.Numero, caso.Tipo, caso.Tipo.GetDescription(), caso.Estado, caso.Estado.GetDescription(),
            caso.Prioridade, caso.Origem, caso.Assunto, caso.Descricao, new PessoaRefResponse(caso.AgricultorId, resumo.AgricultorNome),
            caso.ApoliceId, resumo.NumeroApolice, caso.CreatedAt,
            new ContextoCasoResponse(apolice, acompanhamento, indemnizacao, eventos), linha, decisoes,
            caso.MotivoPrioridade, eventos.Where(e => e.Fonte == OrigemDados.Ggpen).ToList())
        {
            ProximasAccoes = caso.Estado == EstadoCaso.Rascunho ? [] : accoes?.DoCaso(caso.Id, caso.Estado) ?? [],
            Referencia = caso.Referencia ?? caso.Numero,
            PrazoResposta = caso.PrazoResposta, AssuntoCodigo = caso.AssuntoCodigo, Classificacao = caso.Classificacao,
            TriadoEm = caso.TriadoEm, MissaoId = missao?.Id,
            Etapas = CasoFluxoService.Etapas(caso, missao)
        };
    }

    public async Task<CasoDetalheResponse> AdicionarMensagemAsync(Guid id, MensagemCasoRequest request, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Caso, id, ct);
        var caso = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Processo não encontrado.");
        if (caso.Estado == EstadoCaso.Rascunho) // A9: um rascunho só se edita e submete; ao staff não existe
            throw actor.Perfil == PerfilActor.Agricultor
                ? new ConflitoException(CasoFluxoService.EstadoInvalido, "O processo está em rascunho: submeta-o primeiro.")
                : new NotFoundException("Processo não encontrado.");
        var texto = request.Texto?.Trim() ?? string.Empty;
        if (texto.Length is < 1 or > 4000)
            throw new DomainException("Escreva a mensagem (até 4000 caracteres).");
        if (caso.Estado == EstadoCaso.Concluido)
            throw new DomainException($"O processo {caso.Numero} está concluído. Abra um novo pedido se precisar.");

        var doAgricultor = actor.Perfil == PerfilActor.Agricultor;
        var visivel = doAgricultor || request.VisivelAgricultor;
        await casoRegisto.AdicionarEventoAsync(caso, actor.Nome, actor.Perfil, TipoEventoCaso.Mensagem, texto, visivel, ct);

        if (doAgricultor && caso.Estado == EstadoCaso.AguardaInformacao)
            caso.Estado = EstadoCaso.EmAnalise;
        else if (!doAgricultor && caso.Estado == EstadoCaso.Aberto)
            caso.Estado = EstadoCaso.EmAnalise;

        if (!doAgricultor && visivel)
            await notificacaoService.NotificarAgricultorAsync(caso.AgricultorId, caso.ApoliceId, TipoNotificacao.Caso,
                $"Nova mensagem no processo {caso.Numero}", texto, ct);

        await auditoria.RegistarAsync(AccoesAuditoria.MensagemCaso, EntidadesAuditoria.Caso, caso.Id,
            $"Mensagem no {caso.Numero} ({(visivel ? "visível ao agricultor" : "interna")}).", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetAsync(caso.Id, ct);
    }

    public async Task<CasoDetalheResponse> DecidirAsync(Guid id, DecisaoCasoRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "decidir processos");
        var caso = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Processo não encontrado.");
        if (caso.Estado == EstadoCaso.Rascunho) // A9: um rascunho só se edita e submete; ao staff não existe
            throw actor.Perfil == PerfilActor.Agricultor
                ? new ConflitoException(CasoFluxoService.EstadoInvalido, "O processo está em rascunho: submeta-o primeiro.")
                : new NotFoundException("Processo não encontrado.");
        if (!Enum.IsDefined(request.Tipo))
            throw new DomainException("Decisão desconhecida.");
        var motivo = request.Motivo?.Trim() ?? string.Empty;
        if (RegrasCaso.ExigemMotivo.Contains(request.Tipo) && motivo.Length < 3)
            throw new DomainException($"A decisão \"{request.Tipo.GetDescription()}\" exige um motivo.");
        if (motivo.Length > 1000)
            throw new DomainException("O motivo tem no máximo 1000 caracteres.");

        var apolice = caso.ApoliceId is { } aid ? await apoliceRepository.GetByIdAsync(aid, ct) : null;
        var indemnizacao = apolice is null ? null : await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct);
        var possiveis = RegrasCaso.DecisoesPossiveis(caso.Estado, caso.Tipo, indemnizacao?.Estado, apolice?.Estado);
        if (!possiveis.Contains(request.Tipo))
            throw new DomainException($"Neste momento não se pode \"{request.Tipo.GetDescription().ToLowerInvariant()}\" no {caso.Numero}. " +
                                      $"Possíveis: {string.Join(", ", possiveis.Select(p => p.GetDescription()))}.");

        string resultado;
        switch (request.Tipo)
        {
            case TipoDecisaoCaso.AutorizarPagamento:
                await indemnizacaoService.AutorizarAsync(indemnizacao!.Id, ct); // grava, notifica e anota casos do tipo "acima do limite"
                resultado = $"Pagamento de {indemnizacao.ValorCalculado.ToValor()} AOA autorizado.";
                break;
            case TipoDecisaoCaso.SuspenderPagamento:
                await indemnizacaoService.SuspenderAsync(indemnizacao!.Id, motivo, ct);
                resultado = "Pagamento suspenso.";
                break;
            case TipoDecisaoCaso.RetomarPagamento:
                await indemnizacaoService.RetomarAsync(indemnizacao!.Id, ct);
                resultado = "Pagamento retomado.";
                break;
            case TipoDecisaoCaso.ReprocessarAvaliacao:
                if ((await eventosSinistro.ListAsync(apolice!.Id, null, 1, ct)).FirstOrDefault() is not { } evento)
                    throw new DomainException($"A apólice {apolice.Numero} ainda não tem evento: não há cálculo para repetir.");
                var recalculo = await eventosSinistro.RecalcularAsync(evento.Id, ct);
                resultado = $"Evento {evento.Referencia} recalculado a partir das entradas guardadas: {recalculo.ValorRecalculado.ToValor()} AOA" +
                            (recalculo.Igual ? " (igual ao valor gravado)." : $" (o valor gravado é {recalculo.ValorGuardado.ToValor()} AOA).");
                await auditoria.RegistarAsync(AccoesAuditoria.ReprocessarAvaliacao, EntidadesAuditoria.Apolice, apolice.Id, resultado, ct);
                break;
            case TipoDecisaoCaso.PedirInformacao:
                await notificacaoService.NotificarAgricultorAsync(caso.AgricultorId, caso.ApoliceId, TipoNotificacao.Caso,
                    $"Precisamos de informação ({caso.Numero})", $"{motivo} Responda no processo {caso.Numero}.", ct);
                resultado = "Pedido de informação enviado ao agricultor.";
                break;
            case TipoDecisaoCaso.Encerrar:
                await notificacaoService.NotificarAgricultorAsync(caso.AgricultorId, caso.ApoliceId, TipoNotificacao.Caso,
                    $"Processo {caso.Numero} encerrado", motivo, ct);
                resultado = "Processo encerrado.";
                break;
            default:
                throw new DomainException("Decisão desconhecida.");
        }

        var indemnizacaoDepois = apolice is null ? null : await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct);
        caso.Estado = RegrasCaso.EstadoDepois(request.Tipo, indemnizacaoDepois?.Estado, apolice?.Estado);
        var texto = $"{request.Tipo.GetDescription()}. {resultado}" + (motivo.Length > 0 ? $" Motivo: {motivo}" : "");
        await casoRegisto.AdicionarEventoAsync(caso, actor.Nome, actor.Perfil, TipoEventoCaso.Decisao, texto,
            request.Tipo != TipoDecisaoCaso.ReprocessarAvaliacao, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.DecisaoCaso, EntidadesAuditoria.Caso, caso.Id, $"{caso.Numero}: {texto}", ct);

        await unitOfWork.SaveChangesAsync(ct);
        return await GetAsync(caso.Id, ct);
    }
}
