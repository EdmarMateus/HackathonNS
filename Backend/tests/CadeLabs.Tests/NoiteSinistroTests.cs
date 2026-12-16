using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Tests;

/// <summary>T4 da noite (P6): eventos de sinistro, idempotência, capital, revisão e decisão.</summary>
public class NoiteSinistroTests
{
    private static readonly DateOnly Hoje = new(2027, 3, 1);

    public sealed class EventosFalsos : IEventoSinistroRepository
    {
        public List<EventoSinistro> Eventos { get; } = [];
        public List<DecisaoOperador> Decisoes { get; } = [];
        public Task<EventoSinistro?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Eventos.FirstOrDefault(e => e.Id == id));
        public Task<EventoSinistro?> GetByChaveAsync(string c, CancellationToken ct) => Task.FromResult(Eventos.FirstOrDefault(e => e.ChaveIdempotencia == c));
        public Task<IReadOnlyList<EventoSinistro>> ListAsync(Guid? a, EstadoEventoSinistro? s, int l, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<EventoSinistro>>(Eventos.Where(e => (a == null || e.ApoliceId == a) && (s == null || e.Estado == s)).ToList());
        public Task<decimal> ComprometidoAsync(Guid a, CancellationToken ct) => Task.FromResult(Eventos.Where(e => e.ApoliceId == a &&
            e.Estado is EstadoEventoSinistro.Confirmado or EstadoEventoSinistro.EmRevisao or EstadoEventoSinistro.Aprovado or EstadoEventoSinistro.Pago).Sum(e => e.ValorCalculado));
        public Task AddAsync(EventoSinistro e, CancellationToken ct) { Eventos.Add(e); return Task.CompletedTask; }
        public Task AddDecisaoAsync(DecisaoOperador d, CancellationToken ct) { Decisoes.Add(d); return Task.CompletedTask; }
        public Task<IReadOnlyList<DecisaoOperador>> ListDecisoesAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<DecisaoOperador>>(Decisoes.Where(d => d.EventoSinistroId == id).ToList());
    }

    private static (EventoSinistroService S, EventosFalsos Repo, Apolice Apolice, AuditoriaFalsa Aud, NotificacaoFalsa Notif) Novo(decimal capital = 200_000m)
    {
        var apolice = new Apolice { Numero = "NS-2026-000123", Capital = capital, Estado = EstadoApolice.Activa, DataSementeira = new(2026, 11, 1) };
        var apolices = new ApoliceRepositorioFalso();
        apolices.Apolices.Add(apolice);
        var parametros = new FontesObservacoesFalsos();
        parametros.Parametros.AddRange(ParametrosActuariaisSeed.Catalogo);
        // Níveis da aceitação: 70/55/40 % da normal, 25/50/100 % do capital.
        foreach (var (n, l, c) in new[] { (1, 70m, 25m), (2, 55m, 50m), (3, 40m, 100m) })
        {
            parametros.Parametros.Single(p => p.Codigo == Application.Parametros.CodigosParametros.NivelLimitePctNormal(n)).Valor = l;
            parametros.Parametros.Single(p => p.Codigo == Application.Parametros.CodigosParametros.NivelCapitalPct(n)).Valor = c;
        }
        var repo = new EventosFalsos();
        var aud = new AuditoriaFalsa();
        var notif = new NotificacaoFalsa();
        var s = new EventoSinistroService(repo, apolices, new ProdutoRepositorioFalso(), parametros, notif, aud,
            new ActorFalso(PerfilActor.Operador, "Olga Operadora"), new RelogioFixo(Hoje), new UnitOfWorkFalso());
        return (s, repo, apolice, aud, notif);
    }

    private static GerarEventoRequest Pedido(Apolice a, decimal chuva = 90m, decimal? confirmacao = null, int mes = 1) =>
        new(a.Id, new DateOnly(2027, mes, 1), new DateOnly(2027, mes, 25), chuva, 180m, "CHIRPS", ChuvaConfirmacaoMm: confirmacao);

    [Fact]
    public async Task Capital200000_Nivel2_Da100000_EAprovaAutomaticamente()
    {
        var (s, _, a, aud, notif) = Novo();
        var e = await s.GerarAsync(Pedido(a), default);
        Assert.Equal(2, e.Nivel);
        Assert.Equal(100_000.00m, e.ValorCalculado);
        Assert.Equal(EstadoEventoSinistro.Aprovado, e.Estado);
        Assert.Contains(aud.Registos, r => r.Detalhe.StartsWith("Estado: — → Aprovado"));
        Assert.All(notif.Enviadas, n => Assert.DoesNotContain("AOA", n.Titulo));
        Assert.True((await s.RecalcularAsync(e.Id, default)).Igual);
    }

    [Fact]
    public async Task EventoDuplicado_DevolveOExistente()
    {
        var (s, repo, a, _, _) = Novo();
        var e1 = await s.GerarAsync(Pedido(a), default);
        var e2 = await s.GerarAsync(Pedido(a, chuva: 10m), default);
        Assert.Equal(e1.Id, e2.Id);
        Assert.True(e2.Duplicado);
        Assert.Single(repo.Eventos);
    }

    [Fact]
    public async Task CapitalEsgotado_VaiParaRevisao_SemPassarOCapital()
    {
        var (s, _, a, _, _) = Novo();
        var e1 = await s.GerarAsync(Pedido(a, chuva: 50m, mes: 1), default); // nível 3 = 200 000, acima do limiar? não: limiar 1 000 000
        Assert.Equal(200_000m, e1.ValorCalculado);
        var e2 = await s.GerarAsync(Pedido(a, chuva: 90m, mes: 2), default);
        Assert.Equal(EstadoEventoSinistro.EmRevisao, e2.Estado);
        Assert.Equal(0m, e2.ValorCalculado);
        Assert.Contains(e2.Motivos, m => m.StartsWith("Capital esgotado"));
    }

    [Fact]
    public async Task Divergencia_VaiParaRevisao_EOperadorDecideComMotivo()
    {
        var (s, repo, a, _, _) = Novo();
        var e = await s.GerarAsync(Pedido(a, chuva: 90m, confirmacao: 130m), default);
        Assert.Equal(EstadoEventoSinistro.EmRevisao, e.Estado);
        await Assert.ThrowsAsync<ValidacaoException>(() => s.DecidirAsync(e.Id, new(true, ""), default));
        var d = await s.DecidirAsync(e.Id, new(true, "Confirmado com a estação vizinha."), default);
        Assert.Equal(EstadoEventoSinistro.Aprovado, d.Estado);
        Assert.Equal(EstadoEventoSinistro.EmRevisao, Assert.Single(d.Decisoes).EstadoAntes);
        var ordem = await s.PagarSimuladoAsync(e.Id, default);
        Assert.Equal(EstadoEventoSinistro.Aprovado, ordem.Estado); // ordem emitida, ainda não recebido
        Assert.NotNull(ordem.OrdemPagamentoEm);
        Assert.Equal(ordem.ReferenciaPagamento, (await s.PagarSimuladoAsync(e.Id, default)).ReferenciaPagamento);
        var pago = await s.ConfirmarPagamentoSimuladoAsync(e.Id, default);
        Assert.Equal(EstadoEventoSinistro.Pago, pago.Estado);
        Assert.Equal(pago.PagoEm, (await s.ConfirmarPagamentoSimuladoAsync(e.Id, default)).PagoEm);
    }

    [Fact]
    public async Task AcimaDoLimiar_FicaConfirmado_ParaOOperador()
    {
        var (s, _, a, _, _) = Novo(capital: 4_000_000m);
        var e = await s.GerarAsync(Pedido(a), default); // 50 % de 4 000 000 = 2 000 000 > 1 000 000
        Assert.Equal(EstadoEventoSinistro.Confirmado, e.Estado);
        Assert.Equal(2_000_000m, e.ValorCalculado);
    }

    [Fact]
    public async Task Suspenso_NaoTemOrdemDePagamento()
    {
        var (s, _, a, _, _) = Novo();
        var e = await s.GerarAsync(Pedido(a) with { MotivoSuspensao = "dados insuficientes (60 % da janela)" }, default);
        Assert.Equal(EstadoEventoSinistro.Suspenso, e.Estado);
        await Assert.ThrowsAsync<ConflitoException>(() => s.PagarSimuladoAsync(e.Id, default));
        await Assert.ThrowsAsync<ConflitoException>(() => s.ConfirmarPagamentoSimuladoAsync(e.Id, default));
    }

    [Fact]
    public void PreVisualizacao_NaoMostraMontantes()
    {
        var p = Application.Notificacoes.PreVisualizacao.De("Apólice activa",
            "A apólice NS-2026-000123 está activa. Pagou 18 200,00 AOA. Medimos a chuva na estação.");
        Assert.DoesNotContain("AOA", p);
        Assert.DoesNotContain("18 200", p);
        Assert.Equal("Apólice activa: A apólice NS-2026-000123 está activa.", p);
        Assert.DoesNotContain("AOA", Application.Notificacoes.PreVisualizacao.De("Pagamento recebido", "Recebeu 100 000,00 AOA hoje."));
    }

    [Theory]
    [InlineData(EstadoConsensoJanela.Preliminar)]
    [InlineData(EstadoConsensoJanela.Divergente)]
    public void ConsensoNaoConcordante_OuLimitrofe_VaiParaRevisao(EstadoConsensoJanela consenso)
    {
        var e = new EntradasSinistro(200_000m, 0m, 90m, null, 180m, NoiteNiveisTests.Aceitacao, 5m, 10m, 1_000_000m, consenso, true, null);
        Assert.Equal(EstadoEventoSinistro.EmRevisao, SinistroCalculator.Avaliar(e).Estado);
        var limitrofe = e with { Consenso = EstadoConsensoJanela.Concordante, ChuvaMm = 97m }; // limite do nível 2 = 99 mm, margem 5
        var r = SinistroCalculator.Avaliar(limitrofe);
        Assert.True(r.Limitrofe);
        Assert.Equal(EstadoEventoSinistro.EmRevisao, r.Estado);
    }
}
