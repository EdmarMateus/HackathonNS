using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>
/// Agente "Sistema" (A7): enquanto activo neste pedido, o que se cria fica em nome do Sistema e não do utilizador que pediu. Usado nos
/// fluxos de demonstração, para a separação de funções não bloquear quem os corre.
/// </summary>
public interface IAgenteSistema
{
    bool Activo { get; }
    IDisposable Activar();
}

public sealed class AgenteSistema : IAgenteSistema
{
    private int _nivel;
    public bool Activo => _nivel > 0;

    public IDisposable Activar()
    {
        _nivel++;
        return new Fim(this);
    }

    private sealed class Fim(AgenteSistema a) : IDisposable
    {
        private bool _feito;
        public void Dispose() { if (!_feito) { _feito = true; a._nivel--; } }
    }
}

/// <summary>Paginação comum: página a partir de 1, tamanho entre 1 e o máximo configurado (fora disso ajusta-se).</summary>
public static class Paginacao
{
    public const int TamanhoPorOmissao = 20;

    public static (int Pagina, int Tamanho) Normalizar(int? pagina, int? tamanho, int maximo) =>
        (Math.Max(pagina ?? 1, 1), Math.Clamp(tamanho ?? TamanhoPorOmissao, 1, Math.Max(maximo, 1)));
}

/// <summary>Ganchos do ciclo de vida do evento de sinistro que mantêm o pagamento (PAY-…) em linha com ele.</summary>
public interface IPagamentoIndemnizacaoRegisto
{
    /// <summary>Evento ficou Aprovado (cria o pagamento A autorizar) ou Suspenso com valor (cria-o em Excepção). Idempotente.</summary>
    Task AoAvaliarAsync(EventoSinistro evento, bool decididoPorOperador, CancellationToken ct);
    /// <summary>Ordem de pagamento emitida pela rota do evento. Se o pagamento ainda estava A autorizar, autoriza-o em nome do actor (com a
    /// separação de funções).</summary>
    Task AoEnviarAsync(EventoSinistro evento, CancellationToken ct);
    Task AoReceberAsync(EventoSinistro evento, CancellationToken ct);
    /// <summary>Prazo-alvo do pagamento deste evento; nulo se ainda não há pagamento.</summary>
    Task<DateOnly?> PrazoAsync(Guid eventoId, CancellationToken ct);
}

public interface IPagamentoIndemnizacaoService
{
    Task<PaginaNumeradaResponse<PagamentoListaItemResponse>> ListAsync(EstadoPagamentoIndemnizacao? estado, Provincia? provincia, string? q,
        int? pagina, int? tamanho, CancellationToken ct);
    Task<PagamentoDetalheResponse> GetAsync(Guid id, CancellationToken ct);
    Task<PagamentoDetalheResponse> AutorizarAsync(Guid id, CancellationToken ct);
    Task<PagamentoDetalheResponse> RejeitarAsync(Guid id, RejeitarPagamentoRequest request, CancellationToken ct);
}

/// <summary>Separação de funções (A7): quem criou o pagamento ou decidiu o evento não autoriza. O Sistema não conta como pessoa.</summary>
public static class SeparacaoFuncoes
{
    public const string Codigo = "SEPARACAO_DE_FUNCOES";
    public const string NomeSistema = "Sistema";

    /// <summary>Identidade de quem age: o sub do token e o nome (no X-Demo-Perfil o sub é por perfil, o nome distingue as pessoas).</summary>
    public static string Identidade(IActorContext actor) => Pessoa(actor)?.Identidade ?? "";

    /// <summary>A pessoa que age: o actor, ou, num pedido que corre como Sistema, quem está autenticado. Ninguém: null.</summary>
    public static (string Nome, string Identidade)? Pessoa(IActorContext actor) =>
        actor.Perfil != PerfilActor.Sistema ? (actor.Nome, $"{actor.Sub ?? ""}|{actor.Nome}")
        : actor.NomeAutenticado is { } n ? (n, $"{actor.SubAutenticado ?? ""}|{n}")
        : null;

    public static string? Motivo(PagamentoIndemnizacao p, IActorContext actor, bool activa)
    {
        if (!activa || Pessoa(actor) is not { } pessoa) return null;
        var eu = pessoa.Identidade;
        if (p.CriadoPorSub is { } c && c == eu) return "Foi quem criou este pagamento: outra pessoa tem de o autorizar.";
        if (p.DecididoPorSub is { } d && d == eu) return "Foi quem decidiu o evento deste pagamento: outra pessoa tem de o autorizar.";
        return null;
    }
}

public class PagamentoIndemnizacaoRegisto(
    IPagamentoIndemnizacaoRepository repository,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IAgenteSistema agente,
    IParametroActuarialRepository parametros,
    IApoliceRepository apolices,
    IAgricultorRepository agricultores,
    OpcoesPagamentos? opcoes = null) : IPagamentoIndemnizacaoRegisto
{
    public async Task<DateOnly?> PrazoAsync(Guid eventoId, CancellationToken ct) => (await repository.GetByEventoAsync(eventoId, ct))?.PrazoEm;


    private bool PorSistema => agente.Activo || SeparacaoFuncoes.Pessoa(actor) is null;
    private string NomePessoa => SeparacaoFuncoes.Pessoa(actor)?.Nome ?? SeparacaoFuncoes.NomeSistema;

    public async Task AoAvaliarAsync(EventoSinistro evento, bool decididoPorOperador, CancellationToken ct)
    {
        var excepcao = evento.Estado == EstadoEventoSinistro.Suspenso && evento.ValorCalculado > 0;
        if (evento.Estado != EstadoEventoSinistro.Aprovado && !excepcao) return;
        var existente = await repository.GetByEventoAsync(evento.Id, ct);
        if (existente is not null)
        {
            if (existente.Estado == EstadoPagamentoIndemnizacao.Excepcao && evento.Estado == EstadoEventoSinistro.Aprovado)
                existente.Estado = EstadoPagamentoIndemnizacao.AAutorizar;
            return;
        }
        var limite = LimiteEvento.Calcular(evento);
        var emissao = (await apolices.GetByIdAsync(evento.ApoliceId, ct))?.CreatedAt ?? clock.AgoraUtc; // o prazo é o da emissão da apólice
        var prazo = (await Parametros.LeitorParametros.NaDataAsync(parametros, [Parametros.CodigosParametros.PagamentoPrazoDiasUteis], emissao, clock.Hoje, ct))
            [Parametros.CodigosParametros.PagamentoPrazoDiasUteis].Valor;
        var p = new PagamentoIndemnizacao
        {
            EventoSinistroId = evento.Id, ApoliceId = evento.ApoliceId, Valor = evento.ValorCalculado,
            Estado = excepcao ? EstadoPagamentoIndemnizacao.Excepcao : EstadoPagamentoIndemnizacao.AAutorizar,
            ValorObservado = evento.ChuvaMm, Limite = limite.LimiteMm, RegraAplicada = Cortar(limite.Regra, 500), VersaoProduto = evento.VersaoRegra,
            CriadoPor = PorSistema || decididoPorOperador ? SeparacaoFuncoes.NomeSistema : Cortar(NomePessoa, 150),
            CriadoPorSub = PorSistema || decididoPorOperador ? null : Cortar(SeparacaoFuncoes.Identidade(actor), 200),
            DecididoPor = decididoPorOperador && !PorSistema ? Cortar(NomePessoa, 150) : null,
            DecididoPorSub = decididoPorOperador && !PorSistema ? Cortar(SeparacaoFuncoes.Identidade(actor), 200) : null,
            MotivoExcepcao = excepcao ? "Evento suspenso por falta de dados mínimos: não se paga até a fonte recuperar." : null,
            PrazoEm = ContaPagamentoCalculator.SomarDiasUteis(clock.Hoje, (int)prazo), CreatedAt = clock.AgoraUtc
        };
        await repository.AddAsync(p, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.CriarPagamentoIndemnizacao, EntidadesAuditoria.PagamentoIndemnizacao, p.Id,
            $"Estado: — → {p.Estado}. Evento {evento.Id}, valor {p.Valor.ToValor()} AOA, criado por {p.CriadoPor}" +
            $"{(p.DecididoPor is null ? "" : $", decidido por {p.DecididoPor}")}.", ct);
    }

    public async Task AoEnviarAsync(EventoSinistro evento, CancellationToken ct)
    {
        var p = await repository.GetByEventoAsync(evento.Id, ct);
        if (p is null || p.Estado is EstadoPagamentoIndemnizacao.Enviada or EstadoPagamentoIndemnizacao.Recebida) return;
        if (p.Estado is EstadoPagamentoIndemnizacao.Rejeitada or EstadoPagamentoIndemnizacao.Excepcao)
            throw new ConflitoException("PAGAMENTO_ESTADO_INVALIDO", $"O pagamento está {p.Estado.GetDescription()}: não se emite a ordem.");
        if (p.Estado == EstadoPagamentoIndemnizacao.AAutorizar)
        {
            await ExigirSeparacaoAsync(p, ct);
            p.AutorizadoPor = PorSistema ? SeparacaoFuncoes.NomeSistema : Cortar(NomePessoa, 150);
            p.AutorizadoPorSub = PorSistema ? null : Cortar(SeparacaoFuncoes.Identidade(actor), 200);
            p.AutorizadoEm = clock.AgoraUtc;
        }
        p.Estado = EstadoPagamentoIndemnizacao.Enviada;
        p.EnviadoEm = clock.AgoraUtc;
        if (await apolices.GetAgricultorIdAsync(evento.ApoliceId, ct) is { } aid && await agricultores.GetByIdAsync(aid, ct) is { ContaTipo: { } tipo, ContaNumero: { } numero })
            p.ContaDestino = $"{tipo.GetDescription()} {Seguranca.MascaraDados.Mascarar(numero)}";
        await auditoria.RegistarAsync(AccoesAuditoria.EnviarPagamentoIndemnizacao, EntidadesAuditoria.PagamentoIndemnizacao, p.Id,
            $"Estado: → Enviada. Ordem de pagamento {evento.ReferenciaPagamento} (simulação), autorizado por {p.AutorizadoPor}.", ct);
    }

    public async Task AoReceberAsync(EventoSinistro evento, CancellationToken ct)
    {
        var p = await repository.GetByEventoAsync(evento.Id, ct);
        if (p is null || p.Estado == EstadoPagamentoIndemnizacao.Recebida) return;
        p.Estado = EstadoPagamentoIndemnizacao.Recebida;
        p.RecebidoEm = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.ReceberPagamentoIndemnizacao, EntidadesAuditoria.PagamentoIndemnizacao, p.Id,
            "Estado: Enviada → Recebida (simulação).", ct);
    }

    private async Task ExigirSeparacaoAsync(PagamentoIndemnizacao p, CancellationToken ct)
    {
        if (PorSistema) return;
        if (SeparacaoFuncoes.Motivo(p, actor, opcoes?.SeparacaoDeFuncoes ?? true) is { } motivo)
        {
            await auditoria.RegistarAsync(AccoesAuditoria.SeparacaoFuncoesRecusada, EntidadesAuditoria.PagamentoIndemnizacao, p.Id,
                $"Autorização recusada a {NomePessoa}: {motivo}", ct);
            throw new AccaoNaoPermitidaException(motivo, SeparacaoFuncoes.Codigo);
        }
    }

    internal static string Cortar(string s, int max) => s.Length > max ? s[..max] : s;
}

public class PagamentoIndemnizacaoService(
    IConsultasPaineis consultas,
    IPagamentoIndemnizacaoRepository repository,
    IEventoSinistroService eventos,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    OpcoesPagamentos? opcoes = null,
    OpcoesPaineis? paineis = null) : IPagamentoIndemnizacaoService
{
    private bool Activa => opcoes?.SeparacaoDeFuncoes ?? true;

    public async Task<PaginaNumeradaResponse<PagamentoListaItemResponse>> ListAsync(EstadoPagamentoIndemnizacao? estado, Provincia? provincia,
        string? q, int? pagina, int? tamanho, CancellationToken ct)
    {
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, paineis?.TamanhoMaximoPagina ?? 100);
        var (itens, total) = await consultas.PagamentosAsync(new FiltroLista(pg, tm, q, provincia), estado, ct);
        return new(itens.Select(ToItem).ToList(), pg, tm, total);
    }

    internal static PagamentoListaItemResponse ToItem(LinhaPagamento l) =>
        new(l.Pagamento.Id, l.Pagamento.Referencia, new RefResponse(l.Contexto.AgricultorId, l.Contexto.AgricultorNome), l.Contexto.Provincia.ToString(),
            l.Pagamento.ApoliceId, l.ApoliceReferencia, l.Pagamento.EventoSinistroId, l.EventoReferencia, l.Pagamento.Valor, l.Pagamento.Estado,
            l.Pagamento.Estado.GetDescription(), l.Pagamento.CriadoPor, l.Pagamento.CreatedAt)
            { Prazo = l.Pagamento.PrazoEm, EnviadoEm = l.Pagamento.EnviadoEm, RecebidoEm = l.Pagamento.RecebidoEm, ContaDestino = l.Pagamento.ContaDestino };

    public async Task<PagamentoDetalheResponse> GetAsync(Guid id, CancellationToken ct)
    {
        var l = await consultas.PagamentoAsync(id, ct) ?? throw new NotFoundException("Pagamento não encontrado.");
        return ToDetalhe(l);
    }

    private PagamentoDetalheResponse ToDetalhe(LinhaPagamento l)
    {
        var p = l.Pagamento;
        var motivo = p.Estado == EstadoPagamentoIndemnizacao.AAutorizar ? SeparacaoFuncoes.Motivo(p, actor, Activa) : "O pagamento não está A autorizar.";
        return new PagamentoDetalheResponse(p.Id, p.Referencia, new RefResponse(l.Contexto.AgricultorId, l.Contexto.AgricultorNome),
            l.Contexto.Provincia.ToString(), p.ApoliceId, l.ApoliceReferencia, p.EventoSinistroId, l.EventoReferencia, p.Valor, p.Estado,
            p.Estado.GetDescription(), new CalculoPagamentoResponse(p.ValorObservado, p.Limite, "mm", p.Valor, p.RegraAplicada, p.VersaoProduto),
            Etapas(p), p.CriadoPor, p.DecididoPor, p.AutorizadoPor, p.RejeitadoPor, p.MotivoRejeicao, p.MotivoExcepcao, Activa,
            motivo is null && actor.Perfil == PerfilActor.Gestor, motivo, p.CreatedAt);
    }

    internal static IReadOnlyList<EtapaResponse> Etapas(PagamentoIndemnizacao p)
    {
        string Estado(DateTime? feito, bool actual, bool falhou = false) =>
            feito is not null ? "Concluida" : falhou ? "Falhada" : actual ? "Actual" : "Pendente";
        var falhou = p.Estado is EstadoPagamentoIndemnizacao.Rejeitada or EstadoPagamentoIndemnizacao.Excepcao;
        return
        [
            new("Calculada", "Calculada", "Concluida", p.CreatedAt),
            new("Reservada", "Reservada", Estado(p.AutorizadoEm, p.Estado == EstadoPagamentoIndemnizacao.AAutorizar, falhou), p.AutorizadoEm ?? p.RejeitadoEm),
            new("Enviada", "Enviada", Estado(p.EnviadoEm, p.Estado == EstadoPagamentoIndemnizacao.Reservada), p.EnviadoEm),
            new("Recebida", "Recebida", Estado(p.RecebidoEm, p.Estado == EstadoPagamentoIndemnizacao.Enviada), p.RecebidoEm)
        ];
    }

    public async Task<PagamentoDetalheResponse> AutorizarAsync(Guid id, CancellationToken ct)
    {
        var p = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Pagamento não encontrado.");
        if (p.Estado != EstadoPagamentoIndemnizacao.AAutorizar)
            throw new ConflitoException("PAGAMENTO_ESTADO_INVALIDO", $"Só se autoriza um pagamento A autorizar (está {p.Estado.GetDescription()}).");
        if (SeparacaoFuncoes.Motivo(p, actor, Activa) is { } motivo)
        {
            await auditoria.RegistarAsync(AccoesAuditoria.SeparacaoFuncoesRecusada, EntidadesAuditoria.PagamentoIndemnizacao, p.Id,
                $"Autorização recusada a {actor.Nome}: {motivo}", ct);
            await unitOfWork.SaveChangesAsync(ct);
            throw new AccaoNaoPermitidaException(motivo, SeparacaoFuncoes.Codigo);
        }
        p.Estado = EstadoPagamentoIndemnizacao.Reservada;
        p.AutorizadoPor = PagamentoIndemnizacaoRegisto.Cortar(actor.Nome, 150);
        p.AutorizadoPorSub = PagamentoIndemnizacaoRegisto.Cortar(SeparacaoFuncoes.Identidade(actor), 200);
        p.AutorizadoEm = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.AutorizarPagamentoIndemnizacao, EntidadesAuditoria.PagamentoIndemnizacao, p.Id,
            $"Estado: AAutorizar → Reservada. {p.Valor.ToValor()} AOA autorizado por {actor.Nome} (criado por {p.CriadoPor}" +
            $"{(p.DecididoPor is null ? "" : $", decidido por {p.DecididoPor}")}).", ct);
        await unitOfWork.SaveChangesAsync(ct);
        // Reservado o valor, emite-se a ordem (simulação): o gancho do evento passa o pagamento a Enviada.
        await eventos.PagarSimuladoAsync(p.EventoSinistroId, ct);
        return await GetAsync(id, ct);
    }

    public async Task<PagamentoDetalheResponse> RejeitarAsync(Guid id, RejeitarPagamentoRequest request, CancellationToken ct)
    {
        var motivo = request.Motivo?.Trim() ?? "";
        if (motivo.Length is < 5 or > 500)
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Explique a rejeição (5 a 500 caracteres).");
        var p = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Pagamento não encontrado.");
        if (p.Estado is not (EstadoPagamentoIndemnizacao.AAutorizar or EstadoPagamentoIndemnizacao.Excepcao))
            throw new ConflitoException("PAGAMENTO_ESTADO_INVALIDO", $"Só se rejeita um pagamento A autorizar ou em Excepção (está {p.Estado.GetDescription()}).");
        var antes = p.Estado;
        p.Estado = EstadoPagamentoIndemnizacao.Rejeitada;
        p.RejeitadoPor = PagamentoIndemnizacaoRegisto.Cortar(actor.Nome, 150);
        p.RejeitadoEm = clock.AgoraUtc;
        p.MotivoRejeicao = motivo;
        await auditoria.RegistarAsync(AccoesAuditoria.RejeitarPagamentoIndemnizacao, EntidadesAuditoria.PagamentoIndemnizacao, p.Id,
            $"Estado: {antes} → Rejeitada por {actor.Nome}. Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }
}
