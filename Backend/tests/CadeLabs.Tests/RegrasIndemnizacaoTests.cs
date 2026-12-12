using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Tests;

public class RegrasIndemnizacaoTests
{
    [Theory]
    [InlineData(0, 1_000_000, EstadoIndemnizacao.SemDireito)]
    [InlineData(230_000, 1_000_000, EstadoIndemnizacao.Autorizada)]
    [InlineData(1_000_000, 1_000_000, EstadoIndemnizacao.Autorizada)]          // igual ao limite: automática
    [InlineData(1_000_000.01, 1_000_000, EstadoIndemnizacao.AguardaAutorizacao)]
    [InlineData(1, 0, EstadoIndemnizacao.AguardaAutorizacao)]                  // limite 0: tudo precisa de autorização
    public void EstadoInicial_PeloLimiteDoProduto(decimal valor, decimal limite, EstadoIndemnizacao esperado) =>
        Assert.Equal(esperado, RegrasIndemnizacao.EstadoInicial(valor, limite));

    [Fact]
    public void Transicoes_Permitidas()
    {
        Assert.True(RegrasIndemnizacao.PodeAutorizar(EstadoIndemnizacao.AguardaAutorizacao));
        Assert.True(RegrasIndemnizacao.PodeAutorizar(EstadoIndemnizacao.Calculada)); // legado
        Assert.False(RegrasIndemnizacao.PodeAutorizar(EstadoIndemnizacao.Autorizada));
        Assert.False(RegrasIndemnizacao.PodeAutorizar(EstadoIndemnizacao.Suspensa));
        Assert.False(RegrasIndemnizacao.PodeAutorizar(EstadoIndemnizacao.SemDireito));

        Assert.True(RegrasIndemnizacao.PodeConfirmarPagamento(EstadoIndemnizacao.Autorizada));
        Assert.False(RegrasIndemnizacao.PodeConfirmarPagamento(EstadoIndemnizacao.AguardaAutorizacao));
        Assert.False(RegrasIndemnizacao.PodeConfirmarPagamento(EstadoIndemnizacao.Suspensa));

        Assert.True(RegrasIndemnizacao.PodeSuspender(EstadoIndemnizacao.Autorizada));
        Assert.False(RegrasIndemnizacao.PodeSuspender(EstadoIndemnizacao.PagaSimulada));
        Assert.True(RegrasIndemnizacao.PodeRetomar(EstadoIndemnizacao.Suspensa));

        Assert.Equal(EstadoIndemnizacao.Autorizada, RegrasIndemnizacao.EstadoAoRetomar(DateTime.UtcNow));
        Assert.Equal(EstadoIndemnizacao.AguardaAutorizacao, RegrasIndemnizacao.EstadoAoRetomar(null));
    }
}

public class IndemnizacaoServiceTests
{
    private readonly ApoliceRepositorioFalso _apolices = new();
    private readonly IndemnizacaoRepositorioFalso _indemnizacoes;
    private readonly NotificacaoFalsa _notificacoes = new();
    private readonly CasoRegistoFalso _casos = new();
    private readonly AuditoriaFalsa _auditoria = new();
    private readonly Indemnizacao _indemnizacao;

    public IndemnizacaoServiceTests()
    {
        _indemnizacoes = new IndemnizacaoRepositorioFalso(_apolices);
        var apolice = new Apolice { Numero = "NS-2026-X", Estado = EstadoApolice.Encerrada, Capital = 2_500_000m };
        _apolices.Apolices.Add(apolice);
        _apolices.AgricultorPorApolice[apolice.Id] = Guid.NewGuid();
        _indemnizacao = new Indemnizacao { ApoliceId = apolice.Id, ValorCalculado = 2_250_000m, Estado = EstadoIndemnizacao.AguardaAutorizacao, Explicacao = "Seca." };
        _indemnizacoes.Indemnizacoes.Add(_indemnizacao);
    }

    private IndemnizacaoService Servico(PerfilActor perfil = PerfilActor.FuncionarioNossa) =>
        new(_indemnizacoes, _apolices, _notificacoes, _casos, _auditoria, new ActorFalso(perfil), new RelogioFixo(new DateOnly(2026, 12, 12)), new UnitOfWorkFalso());

    [Fact]
    public async Task Autorizar_DeAguardaAutorizacao_RegistaQuemENaoMudaOValor()
    {
        var r = await Servico().AutorizarAsync(_indemnizacao.Id, default);

        Assert.Equal(EstadoIndemnizacao.Autorizada, r.Estado);
        Assert.Equal("Ana Funcionária", r.AutorizadoPor);
        Assert.NotNull(r.AutorizadoEm);
        Assert.Equal(2_250_000m, r.ValorCalculado);
        Assert.Contains(_auditoria.Registos, a => a.Accao == "AutorizarIndemnizacao");
        Assert.Contains(_notificacoes.Enviadas, n => n.Titulo == "Pagamento autorizado: 2 250 000 AOA");
        Assert.Contains(_casos.Anotacoes, a => a.Tipo == TipoCaso.IndemnizacaoAcimaDoLimite && a.Estado == EstadoCaso.Decidido);
    }

    [Fact]
    public async Task Autorizar_DuasVezes_SegundaFalha()
    {
        await Servico().AutorizarAsync(_indemnizacao.Id, default);
        await Assert.ThrowsAsync<DomainException>(() => Servico().AutorizarAsync(_indemnizacao.Id, default));
    }

    [Theory]
    [InlineData(PerfilActor.Agricultor)]
    [InlineData(PerfilActor.Inspector)]
    public async Task Autorizar_PorAgricultorOuInspector_Proibido(PerfilActor perfil)
    {
        await Assert.ThrowsAsync<AccaoNaoPermitidaException>(() => Servico(perfil).AutorizarAsync(_indemnizacao.Id, default));
        Assert.Equal(EstadoIndemnizacao.AguardaAutorizacao, _indemnizacao.Estado);
    }

    [Fact]
    public async Task ConfirmarPagamento_SoDeAutorizada_E_Idempotente()
    {
        await Assert.ThrowsAsync<DomainException>(() => Servico().ConfirmarPagamentoSimuladoAsync(_indemnizacao.Id, default));

        await Servico().AutorizarAsync(_indemnizacao.Id, default);
        var pago = await Servico().ConfirmarPagamentoSimuladoAsync(_indemnizacao.Id, default);
        Assert.Equal(EstadoIndemnizacao.PagaSimulada, pago.Estado);
        Assert.NotNull(pago.PagoEm);
        Assert.Contains(_notificacoes.Enviadas, n => n.Titulo == "Recebeu 2 250 000 AOA (pagamento simulado)");

        var antes = _notificacoes.Enviadas.Count;
        var outraVez = await Servico().ConfirmarPagamentoSimuladoAsync(_indemnizacao.Id, default);
        Assert.Equal(EstadoIndemnizacao.PagaSimulada, outraVez.Estado);
        Assert.Equal(antes, _notificacoes.Enviadas.Count);
    }

    [Fact]
    public async Task Suspender_NotificaOQueFalta_E_RetomarVoltaAoEstadoCerto()
    {
        await Servico().SuspenderAsync(_indemnizacao.Id, "Falta confirmar o NIB.", default);
        Assert.Equal(EstadoIndemnizacao.Suspensa, _indemnizacao.Estado);
        Assert.Contains(_notificacoes.Enviadas, n => n.Titulo == "Pagamento em espera" && n.Mensagem.Contains("Falta confirmar o NIB."));

        await Servico().RetomarAsync(_indemnizacao.Id, default);
        Assert.Equal(EstadoIndemnizacao.AguardaAutorizacao, _indemnizacao.Estado); // nunca tinha sido autorizada
        Assert.Equal(2_250_000m, _indemnizacao.ValorCalculado);
    }

    [Fact]
    public async Task SemDireito_NaoSePaga()
    {
        _indemnizacao.Estado = EstadoIndemnizacao.SemDireito;
        var erro = await Assert.ThrowsAsync<DomainException>(() => Servico().ConfirmarPagamentoSimuladoAsync(_indemnizacao.Id, default));
        Assert.Contains("não há nada a pagar", erro.Message);
    }
}

public class RegrasCasoTests
{
    [Fact]
    public void AcimaDoLimite_AguardaAutorizacao_PodeAutorizarOuSuspender()
    {
        var d = RegrasCaso.DecisoesPossiveis(EstadoCaso.Aberto, TipoCaso.IndemnizacaoAcimaDoLimite, EstadoIndemnizacao.AguardaAutorizacao, EstadoApolice.Encerrada);
        Assert.Equal([TipoDecisaoCaso.AutorizarPagamento, TipoDecisaoCaso.SuspenderPagamento, TipoDecisaoCaso.PedirInformacao, TipoDecisaoCaso.Encerrar], d);
    }

    [Fact]
    public void DadosInsuficientes_ApoliceActiva_PodeReprocessar_NuncaPagar()
    {
        var d = RegrasCaso.DecisoesPossiveis(EstadoCaso.Aberto, TipoCaso.DadosInsuficientes, null, EstadoApolice.Activa);
        Assert.Contains(TipoDecisaoCaso.ReprocessarAvaliacao, d);
        Assert.DoesNotContain(TipoDecisaoCaso.AutorizarPagamento, d);
    }

    [Fact]
    public void Suspensa_SoRetomar_E_Concluido_Nada()
    {
        var d = RegrasCaso.DecisoesPossiveis(EstadoCaso.EmAnalise, TipoCaso.IndemnizacaoAcimaDoLimite, EstadoIndemnizacao.Suspensa, EstadoApolice.Encerrada);
        Assert.Contains(TipoDecisaoCaso.RetomarPagamento, d);
        Assert.DoesNotContain(TipoDecisaoCaso.AutorizarPagamento, d);
        Assert.Empty(RegrasCaso.DecisoesPossiveis(EstadoCaso.Concluido, TipoCaso.Reclamacao, EstadoIndemnizacao.Autorizada, EstadoApolice.Encerrada));
    }

    [Fact]
    public void AguardaInformacao_NaoPedeOutraVez_E_MotivosObrigatorios()
    {
        var d = RegrasCaso.DecisoesPossiveis(EstadoCaso.AguardaInformacao, TipoCaso.Reclamacao, null, null);
        Assert.Equal([TipoDecisaoCaso.Encerrar], d);
        Assert.Contains(TipoDecisaoCaso.SuspenderPagamento, RegrasCaso.ExigemMotivo);
        Assert.DoesNotContain(TipoDecisaoCaso.AutorizarPagamento, RegrasCaso.ExigemMotivo);
    }
}

public class IndemnizacaoEndpointsDirectosTests
{
    [Fact]
    public async Task SuspenderDirecto_ExigeMotivo_Funcionario_E_Grava()
    {
        var apolices = new ApoliceRepositorioFalso();
        var repo = new IndemnizacaoRepositorioFalso(apolices);
        var apolice = new Apolice { Numero = "NS-Y", Estado = EstadoApolice.Encerrada };
        apolices.Apolices.Add(apolice);
        apolices.AgricultorPorApolice[apolice.Id] = Guid.NewGuid();
        var ind = new Indemnizacao { ApoliceId = apolice.Id, ValorCalculado = 100_000m, Estado = EstadoIndemnizacao.Autorizada, AutorizadoEm = DateTime.UtcNow };
        repo.Indemnizacoes.Add(ind);
        var uow = new UnitOfWorkFalso();
        IndemnizacaoService S(PerfilActor p) => new(repo, apolices, new NotificacaoFalsa(), new CasoRegistoFalso(), new AuditoriaFalsa(), new ActorFalso(p), new RelogioFixo(new DateOnly(2026, 12, 12)), uow);

        await Assert.ThrowsAsync<AccaoNaoPermitidaException>(() => S(PerfilActor.Agricultor).SuspenderEGravarAsync(ind.Id, "Falta o NIB.", default));
        await Assert.ThrowsAsync<DomainException>(() => S(PerfilActor.FuncionarioNossa).SuspenderEGravarAsync(ind.Id, " ", default));
        Assert.Equal(0, uow.Gravacoes);

        var r = await S(PerfilActor.FuncionarioNossa).SuspenderEGravarAsync(ind.Id, "Falta o NIB.", default);
        Assert.Equal(EstadoIndemnizacao.Suspensa, r.Estado);
        var r2 = await S(PerfilActor.FuncionarioNossa).RetomarEGravarAsync(ind.Id, default);
        Assert.Equal(EstadoIndemnizacao.Autorizada, r2.Estado); // já tinha sido autorizada
        Assert.Equal(2, uow.Gravacoes);
    }
}
