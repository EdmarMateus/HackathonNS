using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Tests;

/// <summary>T3 da noite (P4): proposta → aceitar → pagamento → emitir.</summary>
public class NoiteSubscricaoTests
{
    private static readonly DateOnly Hoje = new(2026, 11, 2);

    public sealed class PropostasFalsas : IPropostaRepository
    {
        public List<Proposta> Propostas { get; } = [];
        public List<AceitacaoCondicoes> Aceitacoes { get; } = [];
        public List<PagamentoPremio> Pagamentos { get; } = [];
        public List<Apolice> Apolices { get; } = [];
        public Task<Proposta?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Propostas.FirstOrDefault(p => p.Id == id));
        public Task<IReadOnlyList<Proposta>> ListAsync(Guid? agricultorId, CancellationToken ct) => Task.FromResult<IReadOnlyList<Proposta>>(Propostas);
        public Task AddAsync(Proposta proposta, CancellationToken ct) { Propostas.Add(proposta); return Task.CompletedTask; }
        public Task AddAceitacaoAsync(AceitacaoCondicoes a, CancellationToken ct) { Aceitacoes.Add(a); return Task.CompletedTask; }
        public Task<AceitacaoCondicoes?> GetAceitacaoAsync(Guid id, CancellationToken ct) => Task.FromResult(Aceitacoes.FirstOrDefault(a => a.PropostaId == id));
        public Task<PagamentoPremio?> GetPagamentoAsync(Guid id, CancellationToken ct) => Task.FromResult(Pagamentos.FirstOrDefault(p => p.Id == id));
        public Task<PagamentoPremio?> GetPagamentoActivoAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Pagamentos.LastOrDefault(p => p.PropostaId == id && p.Estado != EstadoPagamentoPremio.Falhado));
        public Task AddPagamentoAsync(PagamentoPremio p, CancellationToken ct) { Pagamentos.Add(p); return Task.CompletedTask; }
        public Task<bool> ExisteApoliceSobrepostaAsync(Guid parcelaId, string campanha, Cultura cultura, CancellationToken ct) =>
            Task.FromResult(Apolices.Any(a => a.ParcelaId == parcelaId && a.Cultura == cultura && Domain.Regras.Campanha.De(a.DataSementeira) == campanha));
        public Task<Apolice?> GetApoliceByPropostaAsync(Guid id, CancellationToken ct) => Task.FromResult(Apolices.FirstOrDefault(a => a.PropostaId == id));
        public Task<int> UltimoNumeroSequencialAsync(int ano, CancellationToken ct) => Task.FromResult(Apolices.Count + 122);
        public Task AddApoliceAsync(Apolice a, CancellationToken ct) { Apolices.Add(a); return Task.CompletedTask; }
    }

    private sealed class CotacaoFixa(ProdutoSeguro produto, decimal capital) : ICotacaoService
    {
        public bool Cumpre { get; set; } = true;
        public Task<CotacaoResponse> CreateAsync(CreateCotacaoRequest r, CancellationToken ct) => throw new NotSupportedException();
        public Task<CotacaoInterna> CotarAsync(CreateCotacaoRequest r, CancellationToken ct)
        {
            var c = Fixtures.Condicoes(capital, parcela: r.ParcelaId, produto: produto);
            return Task.FromResult(new CotacaoInterna(
                new CotacaoResponse(true, [], [], r.ParcelaId, Cultura.Milho, "Milho", null, 100m, 2m, new AreaResponse(2m, default, "ha", 2m, "2 ha"), c.Campanha, null, null, null,
                    null, c.NormalMm, c.Limites, capital, capital, null, c.Premio, AlternativaPremio.Nenhuma, [], "risco de base", []),
                new CulturaSegurada(null, Cultura.Milho, 100m), produto, c, Fixtures.Parametros().Parametros));
        }
        public Task<IReadOnlyList<CondicaoSubscricao>> ReverAsync(Proposta p, bool aceites, bool pago, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CondicaoSubscricao>>([new(CondicoesSubscricao.Revisao, "Revisão", Cumpre, "Zona em revisão técnica.")]);
    }

    private static (PropostaService S, PropostasFalsas Repo, RelogioAvancavel Relogio, CotacaoFixa Cotacao) Novo(decimal capital = 200_000m)
    {
        var produto = new ProdutoSeguro { Nome = "Milho", Cultura = Cultura.Milho, Activo = true };
        var repo = new PropostasFalsas();
        var parametros = Fixtures.Parametros();
        var estacoes = new EstacaoRepositorioFalso();
        var cotacao = new CotacaoFixa(produto, capital);
        var relogio = new RelogioAvancavel { Hoje = Hoje };
        var s = new PropostaService(repo, cotacao, new FonteChuvaService(estacoes, new Application.Configuracao.OpcoesCobertura()), estacoes, parametros,
            new NotificacaoFalsa(), new AuditoriaFalsa(), new ActorFalso(), relogio, new UnitOfWorkFalso(),
            new ParametroActuarialService(parametros, new AuditoriaFalsa(), new ActorFalso(), new UnitOfWorkFalso(), relogio));
        return (s, repo, relogio, cotacao);
    }

    private static CreatePropostaRequest Pedido() => new(Guid.NewGuid(), 200_000m);

    [Fact]
    public async Task FluxoCompleto_EmiteNumeroSequencial_EAvisosIlustrativos()
    {
        var (s, repo, _, _) = Novo();
        var p = await s.CreateAsync(Pedido(), default);
        Assert.Equal(EstadoProposta.Cotada, p.Estado);
        Assert.Equal(Hoje.AddDays(15), p.ExpiraEm);
        Assert.NotEmpty(p.Avisos);
        Assert.Equal(EstadoProposta.Aceite, (await s.AceitarAsync(p.Id, new(true), default)).Estado);
        var pag = await s.PedirPagamentoAsync(p.Id, default);
        await s.SimularConfirmacaoAsync(pag.Id, default);
        var a = await s.EmitirAsync(p.Id, default);
        Assert.Equal("NS-2026-000123", a.Numero);
        Assert.Equal(EstadoApolice.Activa, a.Estado);
        Assert.NotEmpty(a.Avisos);
        Assert.Equal(EstadoProposta.Emitida, (await s.GetAsync(p.Id, default)).Estado);
        // A apólice leva o que A.4 lista, igual ao que se mostrou na proposta.
        var c = CondicoesApolice.Ler(repo.Apolices.Single().CondicoesJson)!;
        Assert.Equal((600m, 6, 200_000m), (c.NormalMm, c.Limites.Count, c.Capital));
        Assert.NotEmpty(c.Contingencia);
        Assert.Equal("p-teste", c.Versoes.Parametros);
    }

    [Fact]
    public async Task Emitir_VoltaAVerificarAsCondicoes()
    {
        var (s, repo, _, cotacao) = Novo();
        var p = await s.CreateAsync(Pedido(), default);
        await s.AceitarAsync(p.Id, new(true), default);
        await s.SimularConfirmacaoAsync((await s.PedirPagamentoAsync(p.Id, default)).Id, default);
        cotacao.Cumpre = false; // a zona entrou em revisão técnica depois da proposta
        var e = await Assert.ThrowsAnyAsync<DomainException>(() => s.EmitirAsync(p.Id, default));
        Assert.Contains("revisão técnica", e.Message);
        Assert.Empty(repo.Apolices);
    }

    [Fact]
    public async Task EmitirSemPagamento_Falha()
    {
        var (s, repo, _, _) = Novo();
        var p = await s.CreateAsync(Pedido(), default);
        await s.AceitarAsync(p.Id, new(true), default);
        var e = await Assert.ThrowsAsync<ConflitoException>(() => s.EmitirAsync(p.Id, default));
        Assert.Equal(PropostaService.PremioNaoConfirmado, e.Codigo);
        await s.PedirPagamentoAsync(p.Id, default); // pendente ainda não chega
        Assert.Equal(PropostaService.PremioNaoConfirmado, (await Assert.ThrowsAsync<ConflitoException>(() => s.EmitirAsync(p.Id, default))).Codigo);
        Assert.Empty(repo.Apolices);
    }

    [Fact]
    public async Task PagamentoDuplicado_NaoDuplicaPagamentoNemApolice()
    {
        var (s, repo, _, _) = Novo();
        var p = await s.CreateAsync(Pedido(), default);
        await s.AceitarAsync(p.Id, new(true), default);
        var p1 = await s.PedirPagamentoAsync(p.Id, default);
        var p2 = await s.PedirPagamentoAsync(p.Id, default);
        Assert.Equal(p1.Id, p2.Id);
        await s.SimularConfirmacaoAsync(p1.Id, default);
        await s.SimularConfirmacaoAsync(p1.Id, default);
        Assert.Equal(p1.Id, (await s.PedirPagamentoAsync(p.Id, default)).Id);
        Assert.Single(repo.Pagamentos);
        await s.EmitirAsync(p.Id, default);
        Assert.Equal(PropostaService.JaEmitida, (await Assert.ThrowsAsync<ConflitoException>(() => s.EmitirAsync(p.Id, default))).Codigo);
        Assert.Single(repo.Apolices);
    }

    [Fact]
    public async Task CotacaoExpirada_FicaExpirada_EPedeNovaProposta()
    {
        var (s, repo, relogio, _) = Novo();
        var p = await s.CreateAsync(Pedido(), default);
        relogio.Hoje = p.ExpiraEm.AddDays(1);
        var e = await Assert.ThrowsAsync<ConflitoException>(() => s.AceitarAsync(p.Id, new(true), default));
        Assert.Equal(PropostaService.CotacaoExpirada, e.Codigo);
        Assert.Equal(EstadoProposta.Expirada, repo.Propostas.Single().Estado);
        Assert.Equal(EstadoProposta.Cotada, (await s.CreateAsync(Pedido(), default)).Estado); // nova proposta = revisão
    }

    [Fact]
    public async Task CapitalForaDosLimites_ESobreposicao_SaoRecusados()
    {
        var (s1, _, _, _) = Novo(capital: 10_000m);
        Assert.Equal(PropostaService.CapitalForaDosLimites, (await Assert.ThrowsAsync<ValidacaoException>(() => s1.CreateAsync(Pedido(), default))).Codigo);

        var (s, repo, _, _) = Novo();
        var pedido = Pedido();
        repo.Apolices.Add(new Apolice { ParcelaId = pedido.ParcelaId, Cultura = Cultura.Milho, DataSementeira = Fixtures.PeriodoInicio });
        Assert.Equal(PropostaService.ApoliceSobreposta, (await Assert.ThrowsAsync<ConflitoException>(() => s.CreateAsync(pedido, default))).Codigo);
    }
}

/// <summary>Relógio cuja data se muda no teste.</summary>
public sealed class RelogioAvancavel : IClock
{
    public DateOnly Hoje { get; set; }
    public DateTime AgoraUtc => Hoje.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc);
    public DateOnly ParaDataLuanda(DateTime utc) => DateOnly.FromDateTime(utc.AddHours(1));
    public DateTime ParaUtc(DateOnly data, TimeOnly hora) => data.ToDateTime(hora, DateTimeKind.Utc).AddHours(-1);
}
