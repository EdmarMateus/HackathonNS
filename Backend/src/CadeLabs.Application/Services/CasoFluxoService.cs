using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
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

/// <summary>A9: rascunho, submissão, triagem e missão de campo de um caso; etapas calculadas.</summary>
public interface ICasoFluxoService
{
    Task<CasoDetalheResponse> CriarRascunhoAsync(CreateCasoRequest request, CancellationToken ct);
    Task<CasoDetalheResponse> EditarRascunhoAsync(Guid id, UpdateCasoRequest request, CancellationToken ct);
    Task<CasoDetalheResponse> SubmeterAsync(Guid id, CancellationToken ct);
    Task<CasoDetalheResponse> TriarAsync(Guid id, TriagemCasoRequest request, CancellationToken ct);
    Task<MissaoResponse> AtribuirMissaoAsync(Guid id, AtribuirMissaoCasoRequest request, CancellationToken ct);
}

public class CasoFluxoService(
    ICasoRepository repository,
    ICasoRegisto casoRegisto,
    ICasoService casos,
    IAgricultorRepository agricultores,
    IApoliceRepository apolices,
    IParcelaRepository parcelas,
    IFazendaRepository fazendas,
    IMissaoService missaoService,
    IMissaoRepository missaoRepository,
    INotificacaoService notificacoes,
    IAuditoriaService auditoria,
    IAcessoDadosService acesso,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork) : ICasoFluxoService
{
    public const string NaoERascunho = "CASO_NAO_E_RASCUNHO";
    public const string EstadoInvalido = "CASO_ESTADO_INVALIDO";

    /// <summary>Prazo de resposta a partir da submissão e da prioridade (<see cref="RegrasPaineis.DiasPrazoCaso"/>).</summary>
    public static DateTime Prazo(DateTime desde, PrioridadeCaso p) => desde.AddDays(RegrasPaineis.DiasPrazoCaso(p));

    public async Task<CasoDetalheResponse> CriarRascunhoAsync(CreateCasoRequest request, CancellationToken ct)
    {
        if (actor.Perfil != PerfilActor.Agricultor)
            throw new ValidacaoException("RASCUNHO_SO_CLIENTE", "rascunho", "Só o agricultor guarda pedidos em rascunho; o staff abre o caso directamente.");
        await acesso.ExigirAsync(RecursoProtegido.Agricultor, request.AgricultorId, ct);
        var agricultor = await agricultores.GetByIdAsync(request.AgricultorId, ct) ?? throw new NotFoundException("Agricultor não encontrado.");
        await ValidarApoliceAsync(request.ApoliceId, agricultor.Id, ct);
        var (assunto, descricao) = Textos(request.Assunto, request.Descricao, request.AssuntoCodigo, false);
        var sequencia = await repository.ProximaSequenciaAsync(ct);
        var caso = new Caso
        {
            Sequencia = sequencia, Numero = $"PR-{sequencia:0000}", Referencia = $"PR-{sequencia:0000}", Tipo = TipoCaso.Reclamacao,
            Estado = EstadoCaso.Rascunho, Prioridade = PrioridadeCaso.Normal, Origem = OrigemCaso.Agricultor, AgricultorId = agricultor.Id,
            ApoliceId = request.ApoliceId, Assunto = assunto, Descricao = descricao, AssuntoCodigo = request.AssuntoCodigo?.ToString(),
            CreatedAt = clock.AgoraUtc
        };
        await repository.AddAsync(caso, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.EditarCaso, EntidadesAuditoria.Caso, caso.Id, $"{caso.Numero} guardado em rascunho.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await casos.GetAsync(caso.Id, ct);
    }

    public async Task<CasoDetalheResponse> EditarRascunhoAsync(Guid id, UpdateCasoRequest request, CancellationToken ct)
    {
        var caso = await RascunhoDoDonoAsync(id, ct);
        await ValidarApoliceAsync(request.ApoliceId, caso.AgricultorId, ct);
        if (request.AssuntoCodigo is { } codigo && !Enum.IsDefined(codigo))
            throw new ValidacaoException("ASSUNTO_INVALIDO", "assuntoCodigo", "Assunto desconhecido (ver assuntoCaso em /catalogos).");
        if (request.Assunto is not null) caso.Assunto = Cortar(request.Assunto.Trim(), 200);
        if (request.Descricao is not null) caso.Descricao = Cortar(request.Descricao.Trim(), 4000);
        if (request.AssuntoCodigo is not null) caso.AssuntoCodigo = request.AssuntoCodigo.ToString();
        if (request.ApoliceId is not null) caso.ApoliceId = request.ApoliceId;
        caso.UpdatedAt = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.EditarCaso, EntidadesAuditoria.Caso, caso.Id, $"Rascunho {caso.Numero} editado.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await casos.GetAsync(caso.Id, ct);
    }

    public async Task<CasoDetalheResponse> SubmeterAsync(Guid id, CancellationToken ct)
    {
        var caso = await RascunhoDoDonoAsync(id, ct);
        var (assunto, descricao) = Textos(caso.Assunto, caso.Descricao,
            Enum.TryParse<AssuntoCaso>(caso.AssuntoCodigo, out var a) ? a : null, true);
        caso.Assunto = assunto;
        caso.Descricao = descricao;
        caso.Estado = EstadoCaso.Aberto;
        caso.SubmetidoEm = clock.AgoraUtc;
        caso.PrazoResposta = Prazo(clock.AgoraUtc, caso.Prioridade);
        await casoRegisto.AdicionarEventoAsync(caso, actor.Nome, actor.Perfil, TipoEventoCaso.Criacao, $"Processo {caso.Numero} aberto: {assunto}", true, ct);
        await casoRegisto.AdicionarEventoAsync(caso, actor.Nome, actor.Perfil, TipoEventoCaso.Mensagem, descricao, true, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.SubmeterCaso, EntidadesAuditoria.Caso, caso.Id, $"{caso.Numero} submetido: {assunto}", ct);
        await notificacoes.NotificarAgricultorAsync(caso.AgricultorId, caso.ApoliceId, TipoNotificacao.Caso, $"Pedido recebido: {caso.Numero}",
            $"Recebemos o seu pedido \"{assunto}\". O número do processo é {caso.Numero}. Vamos responder até {caso.PrazoResposta:yyyy-MM-dd}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await casos.GetAsync(caso.Id, ct);
    }

    public async Task<CasoDetalheResponse> TriarAsync(Guid id, TriagemCasoRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "triar processos");
        var classificacao = request.Classificacao?.Trim() ?? "";
        if (classificacao.Length is < 3 or > 200)
            throw new ValidacaoException("TRIAGEM_INVALIDA", "classificacao", "Indique a classificação (3 a 200 caracteres).");
        if (request.Prioridade is { } pr && !Enum.IsDefined(pr))
            throw new ValidacaoException("TRIAGEM_INVALIDA", "prioridade", "Prioridade: Baixa, Normal ou Alta.");
        var caso = await VisivelAoStaffAsync(id, ct);
        if (caso.Estado is not (EstadoCaso.Aberto or EstadoCaso.EmAnalise or EstadoCaso.AguardaInformacao))
            throw new ConflitoException(EstadoInvalido, $"Um processo {caso.Estado.GetDescription()} não se tria.");
        var antes = caso.Estado;
        caso.Classificacao = classificacao;
        if (request.Prioridade is { } p) caso.Prioridade = p;
        caso.TriadoEm = clock.AgoraUtc;
        caso.TriadoPor = Cortar(actor.Nome, 150);
        caso.PrazoResposta = Prazo(caso.SubmetidoEm ?? caso.CreatedAt, caso.Prioridade);
        if (caso.Estado == EstadoCaso.Aberto) caso.Estado = EstadoCaso.EmAnalise;
        var nota = request.Nota?.Trim();
        await casoRegisto.AdicionarEventoAsync(caso, actor.Nome, actor.Perfil, TipoEventoCaso.Sistema,
            $"Triagem: {classificacao} (prioridade {caso.Prioridade.GetDescription()}).{(string.IsNullOrEmpty(nota) ? "" : $" {Cortar(nota, 1000)}")}", false, ct);
        await casoRegisto.AdicionarEventoAsync(caso, actor.Nome, actor.Perfil, TipoEventoCaso.Sistema,
            "O seu pedido foi analisado e está a ser tratado.", true, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.TriarCaso, EntidadesAuditoria.Caso, caso.Id,
            $"Estado: {antes} → {caso.Estado}. Classificação: {classificacao}; prioridade {caso.Prioridade}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await casos.GetAsync(caso.Id, ct);
    }

    public async Task<MissaoResponse> AtribuirMissaoAsync(Guid id, AtribuirMissaoCasoRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "atribuir missões");
        var objectivo = request.Objectivo?.Trim() ?? "";
        if (objectivo.Length is < 5 or > 1000)
            throw new ValidacaoException("MISSAO_INVALIDA", "objectivo", "Indique o objectivo da missão (5 a 1000 caracteres).");
        var caso = await VisivelAoStaffAsync(id, ct);
        if (caso.Estado is EstadoCaso.Concluido or EstadoCaso.Rascunho)
            throw new ConflitoException(EstadoInvalido, $"Um processo {caso.Estado.GetDescription()} não recebe missões.");
        var parcelaId = request.ParcelaId;
        if (parcelaId is null && caso.ApoliceId is { } apId)
            parcelaId = (await apolices.GetByIdAsync(apId, ct))?.ParcelaId;
        if (parcelaId is not { } pid)
            throw new ValidacaoException("MISSAO_INVALIDA", "parcelaId", "O processo não tem apólice: indique a parcela a visitar.");
        var parcela = await parcelas.GetByIdAsync(pid, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        if ((await fazendas.GetByIdAsync(parcela.FazendaId, ct))?.AgricultorId != caso.AgricultorId)
            throw new ValidacaoException("MISSAO_INVALIDA", "parcelaId", "Essa parcela não é do agricultor deste processo.");

        var criada = await missaoService.CriarAsync(new CriarMissaoRequest(TipoMissao.VistoriaDeParcela, pid, null, request.InspectorId,
            request.Prazo, $"Processo {caso.Numero}: {objectivo}"), ct);
        var missao = await missaoRepository.GetByIdAsync(criada.Id, ct) ?? throw new NotFoundException("Missão não encontrada.");
        missao.CasoId = caso.Id;
        missao.Objectivo = objectivo;
        await casoRegisto.AdicionarEventoAsync(caso, actor.Nome, actor.Perfil, TipoEventoCaso.Sistema,
            $"Missão de campo {missao.Referencia} atribuída, prazo {request.Prazo:yyyy-MM-dd}.", false, ct);
        await casoRegisto.AdicionarEventoAsync(caso, actor.Nome, actor.Perfil, TipoEventoCaso.Sistema,
            "Vamos visitar a sua parcela. O inspector vai propor uma data para a visita.", true, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.AtribuirMissaoCaso, EntidadesAuditoria.Caso, caso.Id,
            $"Missão {missao.Id} atribuída ao inspector {request.InspectorId} (prazo {request.Prazo:yyyy-MM-dd}).", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await missaoService.GetAsync(missao.Id, ct);
    }

    /// <summary>
    /// Etapas do caso para o ecrã (A9): Pedido recebido, Triagem concluída, Missão de campo, Relatório e decisão — cada uma com um texto
    /// para o Cliente e outro para o staff. Função pura.
    /// </summary>
    public static IReadOnlyList<EtapaResponse> Etapas(Caso c, Missao? missao)
    {
        var decidido = c.Estado is EstadoCaso.Decidido or EstadoCaso.Concluido;
        var submetido = c.Estado != EstadoCaso.Rascunho;
        var triado = c.TriadoEm is not null || decidido;
        var missaoFeita = missao is { Estado: EstadoMissao.Concluida } || missao?.EstadoRelatorio is EstadoRelatorioMissao.Aprovado;
        var relatorio = missao?.EstadoRelatorio is EstadoRelatorioMissao.Enviado or EstadoRelatorioMissao.Aprovado || missao?.Estado == EstadoMissao.Concluida;
        string E(bool feito, bool actual) => feito ? "Concluida" : actual ? "Actual" : "Pendente";
        return
        [
            new("PedidoRecebido", "Pedido recebido", E(submetido, !submetido), submetido ? c.SubmetidoEm ?? c.CreatedAt : null)
            {
                TextoCliente = submetido ? $"Recebemos o seu pedido {c.Numero}." : "O pedido está guardado em rascunho: submeta-o quando estiver pronto.",
                TextoStaff = submetido ? $"Pedido {c.Numero} recebido ({c.Origem.GetDescription()})." : "Rascunho do agricultor (não visível ao staff)."
            },
            new("TriagemConcluida", "Triagem concluída", E(triado, submetido && !triado), c.TriadoEm)
            {
                TextoCliente = triado ? "O seu pedido foi analisado." : "Estamos a analisar o seu pedido.",
                TextoStaff = triado ? $"Triado{(c.TriadoPor is null ? "" : $" por {c.TriadoPor}")}: {c.Classificacao ?? "—"}." : "Por triar: classificar e dar prioridade."
            },
            new("MissaoCampo", "Missão de campo", missao is null ? (decidido ? "Concluida" : "Pendente") : E(missaoFeita, true), missao?.ConcluidaEm ?? missao?.CreatedAt)
            {
                TextoCliente = missao is null ? (decidido ? "Não foi precisa visita ao campo." : "Se for preciso, um inspector visita a parcela.")
                    : missaoFeita ? "A visita ao campo foi feita." : "Um inspector vai visitar a sua parcela.",
                TextoStaff = missao is null ? "Sem missão de campo." : $"Missão {missao.Referencia}: {missao.Estado.GetDescription()}."
            },
            new("RelatorioDecisao", "Relatório e decisão", E(decidido, relatorio && !decidido), decidido ? c.UpdatedAt : null)
            {
                TextoCliente = decidido ? "Já há uma decisão sobre o seu pedido." : "A decisão vem depois da análise.",
                TextoStaff = decidido ? "Decidido." : relatorio ? "Relatório entregue: falta decidir." : "À espera de relatório ou decisão."
            }
        ];
    }

    private async Task<Caso> RascunhoDoDonoAsync(Guid id, CancellationToken ct)
    {
        var caso = await repository.GetByIdAsync(id, ct);
        if (caso is null || actor.Perfil != PerfilActor.Agricultor || actor.AgricultorId != caso.AgricultorId)
            throw new NotFoundException("Processo não encontrado.");
        if (caso.Estado != EstadoCaso.Rascunho)
            throw new ConflitoException(NaoERascunho, "Só um processo em rascunho pode ser editado ou submetido.");
        return caso;
    }

    private async Task<Caso> VisivelAoStaffAsync(Guid id, CancellationToken ct)
    {
        var caso = await repository.GetByIdAsync(id, ct);
        if (caso is null || caso.Estado == EstadoCaso.Rascunho) throw new NotFoundException("Processo não encontrado.");
        return caso;
    }

    private async Task ValidarApoliceAsync(Guid? apoliceId, Guid agricultorId, CancellationToken ct)
    {
        if (apoliceId is not { } id) return;
        _ = await apolices.GetByIdAsync(id, ct) ?? throw new NotFoundException("Apólice não encontrada.");
        if (await apolices.GetAgricultorIdAsync(id, ct) != agricultorId)
            throw new ValidacaoException("APOLICE_INVALIDA", "apoliceId", "Essa apólice não pertence a este agricultor.");
    }

    private static (string Assunto, string Descricao) Textos(string? assunto, string? descricao, AssuntoCaso? codigo, bool exigir)
    {
        if (codigo is { } c && !Enum.IsDefined(c))
            throw new ValidacaoException("ASSUNTO_INVALIDO", "assuntoCodigo", "Assunto desconhecido (ver assuntoCaso em /catalogos).");
        var a = assunto?.Trim() ?? "";
        if (a.Length == 0 && codigo is { } cod) a = cod.GetDescription();
        var d = descricao?.Trim() ?? "";
        if (exigir)
        {
            var erros = new Dictionary<string, string[]>();
            if (a.Length is < 3 or > 200) erros["assunto"] = ["Indique o assunto (3 a 200 caracteres)."];
            if (d.Length is < 3 or > 4000) erros["descricao"] = ["Descreva o pedido (3 a 4000 caracteres)."];
            if (erros.Count > 0) throw new ValidacaoException("CASO_INCOMPLETO", "O pedido não está completo.", erros);
        }
        return (Cortar(a, 200), Cortar(d, 4000));
    }

    private static string Cortar(string s, int max) => s.Length > max ? s[..max] : s;
}
