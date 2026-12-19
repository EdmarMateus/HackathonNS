using CadeLabs.Application.Calculators;
using CadeLabs.Application.Services;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Tests;

/// <summary>Anexo A.5 e A.6: cálculo da indemnização, condições da aprovação automática, descontos, duplicados e decisão do Operador.</summary>
public class NoiteSinistroTests
{
    private static readonly VerificacoesPagamento Tudo = new(true, true, null, true, true);
    private static EntradasSinistro E(decimal indice, decimal capital = 500_000m, decimal jaSeca = 0m, decimal jaExcesso = 0m, decimal? confirmacao = -1m, VerificacoesPagamento? v = null,
        decimal limite = 1_000_000m) =>
        new(capital, jaSeca, jaExcesso, indice * 6m, 600m, Fixtures.Tabela.Niveis, confirmacao == -1m ? indice : confirmacao, "CHIRPS", 10m, 5m, limite, v ?? Tudo);

    // ---------- Cálculo ----------

    [Theory]
    [InlineData(80, 0)] [InlineData(75, 0)] [InlineData(74.9, 125_000)] [InlineData(60, 125_000)] [InlineData(59.9, 250_000)] [InlineData(45, 250_000)] [InlineData(44.9, 500_000)]
    [InlineData(140, 0)] [InlineData(140.1, 125_000)] [InlineData(160.1, 250_000)] [InlineData(180.1, 500_000)]
    public void Indemnizacao_E_CapitalVezesATaxaDoNivel(double indice, int valor)
    {
        var r = SinistroCalculator.Avaliar(E((decimal)indice));
        Assert.Equal(valor, r.Valor);
        Assert.Equal(valor == 0 ? EstadoEventoSinistro.Rejeitado : EstadoEventoSinistro.Aprovado, r.Estado);
    }

    [Fact]
    public void JaPago_DoMesmoTipo_Desconta_DeOutroTipoNao()
    {
        Assert.Equal((125_000m, 125_000m), (SinistroCalculator.Avaliar(E(165m, jaExcesso: 125_000m)).Valor, SinistroCalculator.Avaliar(E(165m, jaExcesso: 125_000m)).JaPago));
        Assert.Equal(250_000m, SinistroCalculator.Avaliar(E(165m, jaSeca: 125_000m)).Valor); // outro tipo: não se desconta, só conta para o tecto
    }

    [Fact]
    public void Total_NuncaPassaOCapital()
    {
        Assert.Equal(100_000m, SinistroCalculator.Avaliar(E(40m, jaExcesso: 400_000m)).Valor); // severa vale 500 000, mas só restam 100 000
        var esgotado = SinistroCalculator.Avaliar(E(40m, jaExcesso: 500_000m));
        Assert.Equal((0m, EstadoEventoSinistro.EmRevisao), (esgotado.Valor, esgotado.Estado));
    }

    // ---------- Condições de A.6: cada uma, sozinha, manda o caso ao Operador ----------

    public static TheoryData<string, EntradasSinistro> Falhas => new()
    {
        { SinistroCalculator.Codigos.Apolice, E(55m, v: Tudo with { ApolicePaga = false }) },
        { SinistroCalculator.Codigos.Parcela, E(55m, v: Tudo with { ParcelaCoincide = false }) },
        { SinistroCalculator.Codigos.FontePrincipal, E(55m, v: Tudo with { ProblemaFonte = "Há uma falha de 8 dias seguidos." }) },
        { SinistroCalculator.Codigos.Confirmacao, E(55m, confirmacao: 65m) },
        { SinistroCalculator.Codigos.Confirmacao, E(55m, confirmacao: null) },
        { SinistroCalculator.Codigos.EventoNovo, E(55m, v: Tudo with { EventoNovo = false }) },
        { SinistroCalculator.Codigos.Montante, E(55m, limite: 250_000m) }, // 250 000 não é menor do que 250 000
        { SinistroCalculator.Codigos.Conta, E(55m, v: Tudo with { ContaValidada = false }) }
    };

    [Theory, MemberData(nameof(Falhas))]
    public void UmaCondicaoFalhada_VaiAoOperador_ComOMotivo(string codigo, EntradasSinistro e)
    {
        var r = SinistroCalculator.Avaliar(e);
        Assert.Equal(EstadoEventoSinistro.EmRevisao, r.Estado);
        Assert.Equal(250_000m, r.Valor); // a condição nunca muda o valor
        var falhada = Assert.Single(r.Condicoes, c => !c.Cumprida);
        Assert.Equal(codigo, falhada.Codigo);
        Assert.Equal(falhada.Detalhe, Assert.Single(r.Motivos));
        Assert.Equal(7, r.Condicoes.Count);
    }

    [Theory]
    [InlineData(55, 46, true)]   // mesmo nível
    [InlineData(55, 64.9, true)] // outro nível, a menos de 10 pontos
    [InlineData(55, 65, false)]  // outro nível, a 10 pontos
    [InlineData(59, 45, true)]   // mesmo nível, a 14 pontos
    public void Confirmacao_MesmoNivelOuMenosDe10Pontos(double indice, double confirmacao, bool automatico) =>
        Assert.Equal(automatico ? EstadoEventoSinistro.Aprovado : EstadoEventoSinistro.EmRevisao, SinistroCalculator.Avaliar(E((decimal)indice, confirmacao: (decimal)confirmacao)).Estado);

    [Fact]
    public void Limitrofe_SoAvisa_SemEventoComFonteContraria_VaiAoOperador()
    {
        var r = SinistroCalculator.Avaliar(E(59.9m));
        Assert.True(r.Limitrofe);
        Assert.Equal(EstadoEventoSinistro.Aprovado, r.Estado);
        Assert.Equal(EstadoEventoSinistro.EmRevisao, SinistroCalculator.Avaliar(E(80m, confirmacao: 50m)).Estado);
        Assert.Equal(EstadoEventoSinistro.Rejeitado, SinistroCalculator.Avaliar(E(80m, confirmacao: null)).Estado);
    }

    // ---------- Serviço ----------

    public sealed class EventosFalsos : IEventoSinistroRepository
    {
        public List<EventoSinistro> Eventos { get; } = [];
        public List<DecisaoOperador> Decisoes { get; } = [];
        public List<PedidoDuplicado> Duplicados { get; } = [];
        public Task<EventoSinistro?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Eventos.FirstOrDefault(e => e.Id == id));
        public Task<EventoSinistro?> GetByChaveAsync(string c, CancellationToken ct) => Task.FromResult(Eventos.FirstOrDefault(e => e.ChaveIdempotencia == c));
        public Task<IReadOnlyList<EventoSinistro>> ListAsync(Guid? a, EstadoEventoSinistro? s, int l, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<EventoSinistro>>(Eventos.Where(e => (a == null || e.ApoliceId == a) && (s == null || e.Estado == s)).ToList());
        public Task<(decimal Seca, decimal Excesso)> JaPagoAsync(Guid a, CancellationToken ct)
        {
            decimal Soma(bool excesso) => Eventos.Where(e => e.ApoliceId == a && e.Estado is EstadoEventoSinistro.Aprovado or EstadoEventoSinistro.Pago
                && e.Tipo == TipoEventoIndice.Excesso == excesso).Sum(e => e.ValorCalculado);
            return Task.FromResult((Soma(false), Soma(true)));
        }
        public Task<IReadOnlyList<EventoSinistro>> ListRiscoBaseAsync(int l, CancellationToken ct) => Task.FromResult<IReadOnlyList<EventoSinistro>>(Eventos.Where(e => e.AlertaRiscoBase != null).ToList());
        public Task AddDuplicadoAsync(PedidoDuplicado d, CancellationToken ct) { Duplicados.Add(d); return Task.CompletedTask; }
        public Task<IReadOnlyList<PedidoDuplicado>> ListDuplicadosAsync(int l, CancellationToken ct) => Task.FromResult<IReadOnlyList<PedidoDuplicado>>(Duplicados);
        public Task AddAsync(EventoSinistro e, CancellationToken ct) { Eventos.Add(e); return Task.CompletedTask; }
        public Task AddDecisaoAsync(DecisaoOperador d, CancellationToken ct) { Decisoes.Add(d); return Task.CompletedTask; }
        public Task<IReadOnlyList<DecisaoOperador>> ListDecisoesAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<DecisaoOperador>>(Decisoes.Where(d => d.EventoSinistroId == id).ToList());
    }

    /// <summary>Série com a mesma chuva todos os dias, trocável a meio do teste.</summary>
    private sealed class SerieFalsa : ISerieIndiceService
    {
        public decimal IndicePct { get; set; } = 55m;
        public int DiasEmFalta { get; set; }
        public Task<RegrasIndice> RegrasAsync(CancellationToken ct) => Task.FromResult(Regras);
        public Task<EvidenciaIndice> LerAsync(CondicoesApolice c, Guid? e, DateOnly hoje, SimulacaoEvento? s, CancellationToken ct)
        {
            var total = c.PeriodoFim.DayNumber - c.PeriodoInicio.DayNumber + 1;
            var porDia = Arredondamento.MmGuardado(c.NormalMm * IndicePct / 100m / total);
            var dias = Enumerable.Range(0, total).Select(c.PeriodoInicio.AddDays).Where(d => d <= hoje)
                .Select((d, i) => new DiaIndice(d, porDia, i >= 50 && i < 50 + DiasEmFalta ? OrigemDia.Preenchido : OrigemDia.Principal, porDia)).ToList();
            return Task.FromResult(new EvidenciaIndice("INAMET-TESTE", "v1", new DateTime(2027, 4, 10, 0, 0, 0, DateTimeKind.Utc), c.NormalMm, "CHIRPS", c.NormalMm, 1m, false, null, dias));
        }
    }

    internal static readonly RegrasIndice Regras = new(10, 30, 10m, 5, 25m);
    private sealed record Ambiente(EventoSinistroService S, EventosFalsos Repo, Apolice Apolice, SerieFalsa Serie, NotificacaoFalsa Notif, Agricultor Agricultor);

    private static Ambiente Novo(DateOnly? hoje = null, bool conta = true)
    {
        var apolice = Fixtures.Apolice(500_000m, 600m);
        apolice.DataActivacao = DateTime.UtcNow;
        var apolices = new ApoliceRepositorioFalso();
        apolices.Apolices.Add(apolice);
        var agricultor = new Agricultor { Nome = "Ana", ContaValidadaEm = conta ? DateTime.UtcNow : null };
        apolices.AgricultorPorApolice[apolice.Id] = agricultor.Id;
        var parcelas = new ParcelaRepositorioFalso();
        parcelas.Parcelas.Add(new Parcela { Id = apolice.ParcelaId, Latitude = -14.12, Longitude = 16.43 });
        var repo = new EventosFalsos();
        var serie = new SerieFalsa();
        var notif = new NotificacaoFalsa();
        var agricultores = Falso<IAgricultorRepository>.Criar((m, _) => m == nameof(IAgricultorRepository.GetByIdAsync) ? Task.FromResult<Agricultor?>(agricultor) : null);
        var s = new EventoSinistroService(repo, apolices, Fixtures.Parametros(), parcelas, agricultores, serie, notif, new AuditoriaFalsa(),
            new ActorFalso(PerfilActor.Operador, "Olga Operadora"), new RelogioFixo(hoje ?? Fixtures.PeriodoFim.AddDays(10)), new UnitOfWorkFalso());
        return new(s, repo, apolice, serie, notif, agricultor);
    }

    [Fact]
    public async Task SecaModerada_AprovaEmiteOrdem_NotificaEReproduzDaEvidencia()
    {
        var a = Novo();
        var e = await a.S.GerarAsync(new(a.Apolice.Id), default);
        Assert.Equal((EstadoEventoSinistro.Aprovado, 2, 250_000m), (e.Estado, e.Nivel, e.ValorCalculado));
        Assert.Equal($"{a.Apolice.Id:N}:2026/2027:seca:2", e.ChaveIdempotencia);
        Assert.NotNull(e.OrdemPagamentoEm); // a ordem simulada sai com a aprovação
        Assert.All(e.Condicoes, c => Assert.True(c.Cumprida, c.Detalhe));
        var n = Assert.Single(a.Notif.Enviadas);
        Assert.DoesNotContain("Kz", n.Titulo);
        Assert.Contains("55,0 %", n.Mensagem.Replace("55.0", "55,0"));
        Assert.Contains("seca moderada", n.Mensagem);
        Assert.Contains("menos de 60", n.Mensagem);
        Assert.Contains("250", n.Mensagem);

        var rec = await a.S.RecalcularAsync(e.Id, default);
        Assert.True(rec.Igual);
        Assert.Equal((e.HashDados, 64), (rec.HashRecalculado, rec.HashGravado!.Length));
        // Se a evidência for mexida, deixa de bater certo.
        var gravado = a.Repo.Eventos[0];
        gravado.EvidenciaJson = gravado.EvidenciaJson.Replace("\"versao\":\"v1\"", "\"versao\":\"v2\"");
        Assert.False((await a.S.RecalcularAsync(e.Id, default)).Igual);
    }

    [Fact]
    public async Task PedidoRepetido_IgnoradoERegistado_MesmoComDadosRevistos()
    {
        var a = Novo();
        var e1 = await a.S.GerarAsync(new(a.Apolice.Id), default);
        a.Serie.IndicePct = 30m; // os dados foram revistos depois: o que está pago não muda
        var e2 = await a.S.GerarAsync(new(a.Apolice.Id), default);
        Assert.True(e2.Duplicado);
        Assert.Equal((e1.Id, 250_000m), (e2.Id, e2.ValorCalculado));
        Assert.Single(a.Repo.Eventos);
        Assert.Equal("Olga Operadora", Assert.Single(a.Repo.Duplicados).PedidoPor);
        Assert.True((await a.S.AvaliarAsync(a.Apolice.Id, true, null, default)).Duplicado);
        Assert.Single(a.Repo.Duplicados); // o ciclo automático não é um pedido repetido
    }

    [Fact]
    public async Task Excesso_PagaLogo_EDepoisSoADiferenca()
    {
        var a = Novo(Fixtures.PeriodoFim.AddDays(-5)); // ainda dentro do período
        a.Serie.IndicePct = 165m; // com 136 de 151 dias consolidados: 148,6 %
        var e1 = await a.S.GerarAsync(new(a.Apolice.Id), default);
        Assert.Equal((TipoEventoIndice.Excesso, 1, 125_000m), (e1.Tipo, e1.Nivel, e1.ValorCalculado));
        Assert.True((await a.S.GerarAsync(new(a.Apolice.Id), default)).Duplicado); // o nível não subiu
        var fim = new SimulacaoEvento(Fixtures.PeriodoFim.AddDays(10));
        var e2 = await a.S.AvaliarAsync(a.Apolice.Id, false, fim, default);
        Assert.Equal((2, 125_000m, 125_000m), (e2.Nivel, e2.ValorCalculado, e2.JaPago)); // 250 000 − 125 000
        Assert.Equal(250_000m, a.Repo.Eventos.Sum(e => e.ValorCalculado));
        Assert.True((await a.S.RecalcularAsync(e2.Id, default)).Igual);
    }

    [Fact]
    public async Task Seca_SoNoFimComConsolidacao()
    {
        var a = Novo(Fixtures.PeriodoFim.AddDays(9));
        Assert.Equal(EventoSinistroService.PorDeterminar, (await Assert.ThrowsAsync<ConflitoException>(() => a.S.GerarAsync(new(a.Apolice.Id), default))).Codigo);
        Assert.Empty(a.Repo.Eventos);
    }

    [Fact]
    public async Task SemConta_VaiAoOperador_EAOrdemSoSaiComConta()
    {
        var a = Novo(conta: false);
        var e = await a.S.GerarAsync(new(a.Apolice.Id), default);
        Assert.Equal(EstadoEventoSinistro.EmRevisao, e.Estado);
        Assert.Contains("conta de pagamento", Assert.Single(e.Motivos));
        await Assert.ThrowsAsync<ValidacaoException>(() => a.S.DecidirAsync(e.Id, new(true, ""), default));
        Assert.Equal(EstadoEventoSinistro.Aprovado, (await a.S.DecidirAsync(e.Id, new(true, "Dados confirmados."), default)).Estado);
        Assert.Equal(EventoSinistroService.SemConta, (await Assert.ThrowsAsync<ConflitoException>(() => a.S.PagarSimuladoAsync(e.Id, default))).Codigo);
        a.Agricultor.ContaValidadaEm = DateTime.UtcNow;
        var ordem = await a.S.PagarSimuladoAsync(e.Id, default);
        Assert.Equal(EstadoEventoSinistro.Aprovado, ordem.Estado); // ordem emitida, ainda não recebida
        Assert.Equal(EstadoEventoSinistro.Pago, (await a.S.ConfirmarPagamentoSimuladoAsync(e.Id, default)).Estado);
    }

    [Fact]
    public async Task DecisaoDoOperador_RefazODesconto_ENaoAprovaSemNivel()
    {
        var a = Novo();
        a.Serie.DiasEmFalta = 8;
        var e = await a.S.GerarAsync(new(a.Apolice.Id), default);
        Assert.Contains("8 dias seguidos", Assert.Single(e.Motivos));
        // Enquanto esperava, pagou-se uma seca ligeira da mesma campanha.
        a.Repo.Eventos.Add(new EventoSinistro { ApoliceId = a.Apolice.Id, Tipo = TipoEventoIndice.Seca, Nivel = 1, Estado = EstadoEventoSinistro.Pago, ValorCalculado = 125_000m });
        var d = await a.S.DecidirAsync(e.Id, new(true, "Confirmado com a estação vizinha."), default);
        Assert.Equal((125_000m, EstadoEventoSinistro.EmRevisao), (d.ValorCalculado, Assert.Single(d.Decisoes).EstadoAntes));
        Assert.True((await a.S.RecalcularAsync(e.Id, default)).Igual);

        var b = Novo();
        (b.Serie.IndicePct, b.Serie.DiasEmFalta) = (90m, 8);
        var sem = await b.S.GerarAsync(new(b.Apolice.Id), default);
        Assert.Equal((EstadoEventoSinistro.EmRevisao, (int?)null), (sem.Estado, sem.Nivel));
        Assert.Equal(EventoSinistroService.SemValor, (await Assert.ThrowsAsync<ConflitoException>(() => b.S.DecidirAsync(sem.Id, new(true, "Aprovar mesmo assim."), default))).Codigo);
        Assert.Equal(EstadoEventoSinistro.Rejeitado, (await b.S.DecidirAsync(sem.Id, new(false, "Confirmado: sem evento."), default)).Estado);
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
}
