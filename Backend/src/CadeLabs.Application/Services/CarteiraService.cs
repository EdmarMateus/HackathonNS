using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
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

/// <summary>Listas e fichas de staff (A1, A4, A5, A6, A8) e a cobrança do prémio do Cliente (A6).</summary>
public interface ICarteiraService
{
    Task<ReferenciaResolvidaResponse> ResolverReferenciaAsync(string referencia, CancellationToken ct);
    Task<PaginaNumeradaResponse<AgricultorListaItemResponse>> AgricultoresAsync(string? q, Provincia? provincia, string? estado, int? pagina,
        int? tamanho, CancellationToken ct);
    Task<AgricultorResponse> FichaAgricultorAsync(Guid id, CancellationToken ct);
    /// <summary>O Cliente só vê as suas (o agricultor vem do token).</summary>
    Task<PaginaNumeradaResponse<PropostaListaItemResponse>> PropostasAsync(EstadoProposta? estado, Guid? produtoId, Provincia? provincia,
        string? q, int? pagina, int? tamanho, CancellationToken ct);
    Task<PaginaNumeradaResponse<ApoliceListaItemResponse>> ApolicesAsync(EstadoApolice? estado, Guid? produtoId, Provincia? provincia,
        string? q, int? pagina, int? tamanho, CancellationToken ct);
    Task<PaginaNumeradaResponse<CobrancaItemResponse>> CobrancasAsync(EstadoCobranca? estado, Provincia? provincia, string? q, int? pagina,
        int? tamanho, CancellationToken ct);
    Task<PagamentoPropostaResponse> PagamentoPropostaAsync(Guid propostaId, CancellationToken ct);
    Task<PagamentoPropostaResponse> SimularPagamentoAsync(Guid propostaId, SimularPagamentoRequest request, CancellationToken ct);
    Task<PaginaNumeradaResponse<EventoListaItemResponse>> EventosAsync(FiltroEventos filtro, CancellationToken ct);
    /// <summary>Vigência (A5) a partir da sementeira e das fases do produto (sem fases: sementeira + 180 dias).</summary>
    Task<VigenciaResponse> VigenciaAsync(Apolice apolice, CancellationToken ct);
}

public class CarteiraService(
    IConsultasPaineis consultas,
    IAgricultorService agricultores,
    IFazendaService fazendas,
    IParcelaService parcelas,
    ICasoService casos,
    IPropostaService propostas,
    IPropostaRepository propostaRepository,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    OpcoesPaineis? opcoes = null,
    IMissaoRepository? missoes = null) : ICarteiraService
{
    private int Maximo => opcoes?.TamanhoMaximoPagina ?? 100;
    /// <summary>Cliente: só os seus (sem agricultor no token, nenhum); staff: todos.</summary>
    private Guid? DoCliente() => actor.Perfil == PerfilActor.Agricultor ? actor.AgricultorId ?? Guid.Empty : null;
    public static readonly IReadOnlyList<MetodoPagamento> Metodos = [MetodoPagamento.MulticaixaExpress, MetodoPagamento.ReferenciaBancaria];

    public async Task<ReferenciaResolvidaResponse> ResolverReferenciaAsync(string referencia, CancellationToken ct)
    {
        var r = referencia?.Trim().ToUpperInvariant() ?? "";
        if (r.Length is < 4 or > 30 || !r.All(c => char.IsLetterOrDigit(c) || c == '-'))
            throw new ValidacaoException("REFERENCIA_INVALIDA", "referencia", "Referência inválida (ex.: PROP-2026-0184, EVT-094).");
        if (FormatoReferencia.PeloPrefixo(r) is null)
            throw new ValidacaoException("REFERENCIA_INVALIDA", "referencia", "Prefixo desconhecido: PROP, AGP, EVT, PR, PAY ou MS.");
        var (tipo, id) = await consultas.ResolverReferenciaAsync(r, ct) ?? throw new NotFoundException("Referência não encontrada.");
        return new ReferenciaResolvidaResponse(r, tipo, id, Rota(tipo, id));
    }

    public static RotaRecursoResponse Rota(string tipo, Guid? id) => tipo switch
    {
        nameof(Proposta) => new("propostas", id, $"/api/v1/propostas/{id}"),
        nameof(Apolice) => new("apolices", id, $"/api/v1/apolices/{id}"),
        nameof(EventoSinistro) => new("eventos", id, $"/api/v1/eventos/{id}"),
        nameof(Caso) => new("casos", id, $"/api/v1/casos/{id}"),
        nameof(PagamentoIndemnizacao) => new("pagamentos", id, $"/api/v1/pagamentos/{id}"),
        nameof(Missao) => new("missoes", id, $"/api/v1/missoes/{id}"),
        nameof(FonteDados) => new("fontes", id, "/api/v1/dados/estado"),
        _ => new(tipo, id, "")
    };

    public async Task<PaginaNumeradaResponse<AgricultorListaItemResponse>> AgricultoresAsync(string? q, Provincia? provincia, string? estado,
        int? pagina, int? tamanho, CancellationToken ct)
    {
        bool? activo = estado?.Trim().ToLowerInvariant() switch
        {
            null or "" => null,
            "activo" => true,
            "inactivo" => false,
            _ => throw new ValidacaoException("FILTRO_INVALIDO", "estado", "Estado inválido: Activo ou Inactivo.")
        };
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, Maximo);
        var (itens, total) = await consultas.AgricultoresAsync(new FiltroLista(pg, tm, q, provincia), activo, ct);
        // Listas: contacto sempre mascarado, para qualquer perfil (B6); o completo só na ficha, com as regras de MascaraDados.
        return new(itens.Select(a => new AgricultorListaItemResponse(a.Id, a.Nome, MascaraDados.MascararOpcional(a.Telefone), a.Provincia?.ToString(),
            a.Provincia?.GetDescription(), a.Municipio, a.Fazendas, a.AreaHa, a.ApolicesActivas, a.UltimaActividade,
            a.ApolicesActivas > 0 ? "Activo" : "Inactivo")).ToList(), pg, tm, total);
    }

    public async Task<AgricultorResponse> FichaAgricultorAsync(Guid id, CancellationToken ct)
    {
        var agricultor = await agricultores.GetByIdAsync(id, ct);
        var fichas = new List<FazendaFichaResponse>();
        foreach (var f in await fazendas.ListAsync(id, ct))
            fichas.Add(new FazendaFichaResponse(f, await parcelas.ListAsync(f.Id, ct)));
        var (aps, _) = await consultas.ApolicesAsync(new FiltroLista(1, Maximo, null, null), null, null, id, ct);
        var (evs, _) = await consultas.EventosAsync(new FiltroEventos(1, Maximo, null, null, null, null, null, null, null, null, id), ct);
        return agricultor with
        {
            Fazendas = fichas, Apolices = await ApolicesItensAsync(aps, ct), Eventos = evs.Select(ToEvento).ToList(),
            Casos = await casos.ListAsync(null, null, null, id, ct)
        };
    }

    private async Task<IReadOnlyDictionary<Guid, (int Inicio, int Fim)>> FasesAsync(IEnumerable<Guid?> produtos, CancellationToken ct) =>
        await consultas.VigenciaProdutosAsync(produtos.Where(p => p is not null).Select(p => p!.Value).Distinct().ToList(), ct);

    private static VigenciaResponse Vigencia(DateOnly sementeira, Guid? produtoId, IReadOnlyDictionary<Guid, (int Inicio, int Fim)> fases) =>
        produtoId is { } p && fases.TryGetValue(p, out var f)
            ? new VigenciaResponse(sementeira.AddDays(f.Inicio), sementeira.AddDays(f.Fim))
            : new VigenciaResponse(sementeira, sementeira.AddDays(RegrasPaineis.DiasVigenciaSemFases));

    public async Task<VigenciaResponse> VigenciaAsync(Apolice apolice, CancellationToken ct) =>
        Vigencia(apolice.DataSementeira, apolice.ProdutoId, await FasesAsync([apolice.ProdutoId], ct));

    public async Task<PaginaNumeradaResponse<PropostaListaItemResponse>> PropostasAsync(EstadoProposta? estado, Guid? produtoId,
        Provincia? provincia, string? q, int? pagina, int? tamanho, CancellationToken ct)
    {
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, Maximo);
        var (itens, total) = await consultas.PropostasAsync(new FiltroLista(pg, tm, q, provincia), estado, produtoId, DoCliente(), ct);
        var fases = await FasesAsync(itens.Select(i => (Guid?)i.Proposta.ProdutoId), ct);
        var vistorias = missoes is null ? [] : (await missoes.ListPorPropostasAsync(itens.Select(i => i.Proposta.Id).ToList(), ct))
            .ToDictionary(m => m.PropostaId!.Value);
        return new(itens.Select(l =>
        {
            var p = l.Proposta;
            var emitida = p.Estado == EstadoProposta.Emitida;
            var vistoria = VistoriaPropostaService.Estado(p, vistorias.GetValueOrDefault(p.Id));
            // Propostas pagas antes de haver vistoria não têm missão: a etapa conta como feita.
            var vistoriada = vistoria == EstadoVistoria.Aprovada || l.PremioConfirmado;
            IReadOnlyList<EtapaResponse> etapas =
            [
                new("PropostaAceite", "Proposta aceite", l.CondicoesAceites ? "Concluida" : p.Estado == EstadoProposta.Cotada ? "Actual" : "Pendente", null),
                new("Vistoria", "Vistoria à fazenda", vistoriada ? "Concluida" : l.CondicoesAceites ? "Actual" : "Pendente", null),
                new("PremioConfirmado", "Prémio confirmado", l.PremioConfirmado ? "Concluida" : vistoriada ? "Actual" : "Pendente", null),
                new("Cobertura", "Cobertura", emitida ? "Concluida" : l.PremioConfirmado ? "Actual" : "Pendente", null)
            ];
            return new PropostaListaItemResponse(p.Id, p.Referencia, new RefResponse(l.Contexto.AgricultorId, l.Contexto.AgricultorNome),
                new RefResponse(l.Contexto.FazendaId, l.Contexto.FazendaNome), new RefResponse(l.Contexto.ParcelaId, l.Contexto.ParcelaNome),
                l.Contexto.Provincia.ToString(), new ProdutoRefResponse(p.ProdutoId, l.ProdutoNome, p.ProdutoVersao), p.Capital, p.PremioTotal,
                Vigencia(p.DataSementeira, p.ProdutoId, fases), p.Estado, p.Estado.GetDescription(), etapas, p.CreatedAt,
                EstadoVistoria: vistoria, EstadoVistoriaNome: vistoria?.GetDescription());
        }).ToList(), pg, tm, total);
    }

    public async Task<PaginaNumeradaResponse<ApoliceListaItemResponse>> ApolicesAsync(EstadoApolice? estado, Guid? produtoId, Provincia? provincia,
        string? q, int? pagina, int? tamanho, CancellationToken ct)
    {
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, Maximo);
        var (itens, total) = await consultas.ApolicesAsync(new FiltroLista(pg, tm, q, provincia), estado, produtoId, DoCliente(), ct);
        return new(await ApolicesItensAsync(itens, ct), pg, tm, total);
    }

    private async Task<IReadOnlyList<ApoliceListaItemResponse>> ApolicesItensAsync(IReadOnlyList<LinhaApolice> itens, CancellationToken ct)
    {
        var fases = await FasesAsync(itens.Select(i => i.Apolice.ProdutoId), ct);
        var hoje = clock.Hoje;
        return itens.Select(l =>
        {
            var a = l.Apolice;
            var vig = Vigencia(a.DataSementeira, a.ProdutoId, fases);
            var cobertura = RegrasPaineis.EstadoCobertura(a.Estado, vig.Inicio, vig.Fim, hoje);
            IReadOnlyList<EtapaResponse> etapas =
            [
                new("PropostaAceite", "Proposta aceite", a.Estado == EstadoApolice.Recusada ? "Falhada" : "Concluida", a.DataAdesao),
                new("PremioConfirmado", "Prémio confirmado", l.PremioConfirmado ? "Concluida" : "Actual", a.DataActivacao),
                new("Cobertura", "Cobertura", cobertura == EstadoCoberturaApolice.Activa ? "Concluida"
                    : cobertura == EstadoCoberturaApolice.Expirada ? "Falhada" : l.PremioConfirmado ? "Actual" : "Pendente", null)
            ];
            return new ApoliceListaItemResponse(a.Id, a.Referencia, a.Numero, new RefResponse(l.Contexto.AgricultorId, l.Contexto.AgricultorNome),
                new RefResponse(l.Contexto.FazendaId, l.Contexto.FazendaNome), new RefResponse(l.Contexto.ParcelaId, l.Contexto.ParcelaNome),
                l.Contexto.Provincia.ToString(), a.ProdutoId is { } pid && l.ProdutoNome is not null ? new ProdutoRefResponse(pid, l.ProdutoNome, l.ProdutoVersao ?? 1) : null,
                a.Capital, a.PremioTotal, vig, a.Estado, a.Estado.GetDescription(), cobertura, cobertura.GetDescription(), etapas, a.CreatedAt);
        }).ToList();
    }

    internal static EstadoCobranca EstadoDaCobranca(PagamentoPremio p, Proposta pr, DateOnly hoje) => p.Estado switch
    {
        EstadoPagamentoPremio.Confirmado => EstadoCobranca.Paga,
        EstadoPagamentoPremio.Falhado => EstadoCobranca.Excepcao,
        _ => pr.ExpiraEm < hoje ? EstadoCobranca.Expirada : EstadoCobranca.Pendente
    };

    public async Task<PaginaNumeradaResponse<CobrancaItemResponse>> CobrancasAsync(EstadoCobranca? estado, Provincia? provincia, string? q,
        int? pagina, int? tamanho, CancellationToken ct)
    {
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, Maximo);
        var hoje = clock.Hoje;
        var (itens, total) = await consultas.CobrancasAsync(new FiltroLista(pg, tm, q, provincia), estado, hoje, ct);
        return new(itens.Select(l =>
        {
            var e = EstadoDaCobranca(l.Pagamento, l.Proposta, hoje);
            return new CobrancaItemResponse(l.Pagamento.Id, l.Proposta.Id, l.Proposta.Referencia, new RefResponse(l.Contexto.AgricultorId, l.Contexto.AgricultorNome),
                l.Contexto.Provincia.ToString(), l.Pagamento.Valor, l.Pagamento.ReferenciaPagamento, e, e.GetDescription(), l.Pagamento.Metodo,
                l.Pagamento.PedidoEm, l.Pagamento.ConfirmadoEm, l.Proposta.ExpiraEm);
        }).ToList(), pg, tm, total);
    }

    public async Task<PagamentoPropostaResponse> PagamentoPropostaAsync(Guid propostaId, CancellationToken ct)
    {
        var proposta = await propostas.GetAsync(propostaId, ct); // 404 se for de outro agricultor
        var entidade = await propostaRepository.GetByIdAsync(propostaId, ct) ?? throw new NotFoundException("Proposta não encontrada.");
        var p = await propostaRepository.GetPagamentoActivoAsync(propostaId, ct);
        var estado = p is null
            ? (entidade.ExpiraEm < clock.Hoje && entidade.Estado is EstadoProposta.Cotada or EstadoProposta.Aceite ? "Expirada" : "PorPedir")
            : EstadoDaCobranca(p, entidade, clock.Hoje).ToString();
        return new PagamentoPropostaResponse(proposta.Id, proposta.Referencia, p?.Id, p?.Valor ?? proposta.PremioTotal, p?.ReferenciaPagamento,
            Metodos, estado, p?.Metodo, p?.ConfirmadoEm, p?.Simulado ?? true);
    }

    public async Task<PagamentoPropostaResponse> SimularPagamentoAsync(Guid propostaId, SimularPagamentoRequest request, CancellationToken ct)
    {
        var metodo = request.Metodo ?? MetodoPagamento.MulticaixaExpress;
        if (!Enum.IsDefined(metodo)) throw new ValidacaoException("METODO_INVALIDO", "metodo", "Método: MulticaixaExpress ou ReferenciaBancaria.");
        var proposta = await propostas.GetAsync(propostaId, ct); // 404 se for de outro agricultor
        var pagamento = await propostas.PedirPagamentoAsync(proposta.Id, ct); // repetir devolve o mesmo
        var entidade = await propostaRepository.GetPagamentoAsync(pagamento.Id, ct) ?? throw new NotFoundException("Pagamento não encontrado.");
        if (entidade.Estado == EstadoPagamentoPremio.Pendente)
        {
            entidade.Metodo = metodo;
            await auditoria.RegistarAsync(AccoesAuditoria.PagarPremioSimulado, EntidadesAuditoria.PagamentoPremio, entidade.Id,
                $"Pagamento simulado do prémio por {metodo} ({actor.Perfil}), referência {entidade.ReferenciaPagamento}.", ct);
            await unitOfWork.SaveChangesAsync(ct);
            await propostas.SimularConfirmacaoAsync(entidade.Id, ct); // já confirmado: devolve o mesmo, nunca cobra duas vezes
        }
        return await PagamentoPropostaAsync(propostaId, ct);
    }

    public async Task<PaginaNumeradaResponse<EventoListaItemResponse>> EventosAsync(FiltroEventos filtro, CancellationToken ct)
    {
        var (pg, tm) = Paginacao.Normalizar(filtro.Pagina, filtro.Tamanho, Maximo);
        var (itens, total) = await consultas.EventosAsync(filtro with { Pagina = pg, Tamanho = tm }, ct);
        return new(itens.Select(ToEvento).ToList(), pg, tm, total);
    }

    internal static EventoListaItemResponse ToEvento(LinhaEvento l) =>
        new(l.Evento.Id, l.Evento.Referencia, l.Evento.ApoliceId, l.ApoliceReferencia, l.ApoliceNumero,
            new RefResponse(l.Contexto.AgricultorId, l.Contexto.AgricultorNome), l.Contexto.Provincia.ToString(),
            l.ProdutoId is { } pid && l.ProdutoNome is not null ? new ProdutoRefResponse(pid, l.ProdutoNome, l.ProdutoVersao ?? 1) : null,
            l.Evento.JanelaInicio, l.Evento.JanelaFim, l.Evento.ChuvaMm, l.Evento.NormalMm, l.Evento.Nivel, l.Evento.ValorCalculado, l.Evento.Estado,
            l.Evento.Estado.GetDescription(), l.Evento.Consenso, l.Evento.CreatedAt);
}
