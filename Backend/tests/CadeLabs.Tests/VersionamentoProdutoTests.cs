using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Tests;

public class VersionamentoProdutoTests
{
    private static readonly DateOnly Hoje = new(2026, 12, 12);

    private readonly ProdutoRepositorioFalso _produtos = new();
    private readonly ApoliceRepositorioFalso _apolices = new();
    private readonly ObservacaoRepositorioFalso _observacoes = new();
    private readonly AuditoriaFalsa _auditoria = new();
    private readonly UnitOfWorkFalso _uow = new();
    private readonly ProdutoSeguro _v1 = Fixtures.Milho();

    public VersionamentoProdutoTests() => _produtos.Produtos.Add(_v1);

    private ProdutoService Servico() =>
        new(_produtos, _apolices, _observacoes, _auditoria, new ActorFalso(), new RelogioFixo(Hoje), _uow);

    private static NovaVersaoProdutoRequest Pedido(decimal gatilhoFase2 = 70m, string? motivo = "Calibração com dados de 2025") =>
        new(0.042m, 0.28m, 0.03m, 250_000m, 15, 0.8m, 1_000_000m,
        [
            new FaseParametroRequest("Fase 1 · Estabelecimento", 0, 29, 0.40m, 60m, 20m),
            new FaseParametroRequest("Fase 2 · Floração", 30, 59, 0.60m, gatilhoFase2, 30m)
        ], motivo);

    [Fact]
    public async Task NovaVersao_ActivaANova_InactivaAAnterior_NumaTransaccao()
    {
        var v2 = await Servico().CriarVersaoAsync(_v1.Id, Pedido(), default);

        Assert.Equal(2, v2.Versao);
        Assert.True(v2.Activo);
        Assert.Equal(_v1.Id, v2.ProdutoRaizId);
        Assert.Equal("Seguro Milho Sequeiro · v2", v2.Nome);
        Assert.Equal("Ana Funcionária", v2.CriadoPor);
        Assert.Equal(70m, v2.Fases[1].GatilhoMm);
        Assert.False(_v1.Activo);
        Assert.Equal(_v1.Id, _v1.ProdutoRaizId);
        Assert.Single(_produtos.Produtos, p => p.Activo && p.Cultura == Cultura.Milho);
        Assert.Equal([2], _uow.GravacoesPorTransaccao); // inactivar e inserir: dois SaveChanges dentro da mesma transacção
        Assert.Contains(_auditoria.Registos, r => r.Accao == "PublicarVersaoProduto" && r.Detalhe.Contains("gatilho 90 → 70"));
    }

    [Fact]
    public async Task ApoliceExistente_MantemAVersaoContratada()
    {
        var apolice = new Apolice { Numero = "NS-1", ProdutoId = _v1.Id, Estado = EstadoApolice.Activa, Capital = 500_000m };
        _apolices.Apolices.Add(apolice);

        var v2 = await Servico().CriarVersaoAsync(_v1.Id, Pedido(), default);

        Assert.Equal(_v1.Id, apolice.ProdutoId);
        Assert.NotEqual(v2.Id, apolice.ProdutoId);
        Assert.Equal(90m, _v1.Fases[1].GatilhoMm); // a versão antiga não foi editada
        Assert.Equal(v2.Id, _produtos.Produtos.Single(p => p.Activo).Id); // novas adesões usam a v2
    }

    [Fact]
    public async Task VersaoAntiga_NaoPodeSerBaseDeNovaVersao()
    {
        await Servico().CriarVersaoAsync(_v1.Id, Pedido(), default);
        var erro = await Assert.ThrowsAsync<DomainException>(() => Servico().CriarVersaoAsync(_v1.Id, Pedido(65m), default));
        Assert.Contains("versão activa (v2)", erro.Message);
    }

    [Fact]
    public async Task TerceiraVersao_NumeraSequencialmente()
    {
        var v2 = await Servico().CriarVersaoAsync(_v1.Id, Pedido(), default);
        var v3 = await Servico().CriarVersaoAsync(v2.Id, Pedido(75m), default);
        Assert.Equal(3, v3.Versao);
        Assert.Equal("Seguro Milho Sequeiro · v3", v3.Nome);
        Assert.Equal(_v1.Id, v3.ProdutoRaizId);
        Assert.Equal(3, (await Servico().ListVersoesAsync(_v1.Id, default)).Count);
    }

    [Fact]
    public async Task SemMotivo_OuParametrosInvalidos_NaoGrava()
    {
        await Assert.ThrowsAsync<DomainException>(() => Servico().CriarVersaoAsync(_v1.Id, Pedido(motivo: ""), default));
        var erro = await Assert.ThrowsAsync<DomainException>(() => Servico().CriarVersaoAsync(_v1.Id, Pedido(gatilhoFase2: 20m), default));
        Assert.Contains("gatilho", erro.Message);
        Assert.Single(_produtos.Produtos);
        Assert.True(_v1.Activo);
        Assert.Equal(0, _uow.Gravacoes);
    }

    [Fact]
    public async Task SimularImpacto_NuncaGrava_E_UsaChuvaReal()
    {
        var estacao = Guid.NewGuid();
        var sementeira = Hoje.AddDays(-70);
        var apolice = new Apolice { Numero = "NS-A", ProdutoId = _v1.Id, EstacaoId = estacao, Estado = EstadoApolice.Encerrada, Capital = 500_000m, DataSementeira = sementeira };
        _apolices.Apolices.Add(apolice);
        var chuva = Application.Demo.RoteirosChuva.Fase1.Concat(Application.Demo.RoteirosChuva.Fase2CenarioA).ToList();
        for (var i = 0; i < chuva.Count; i++)
            _observacoes.Observacoes.Add(new ObservacaoChuva { EstacaoId = estacao, Data = sementeira.AddDays(i), Milimetros = chuva[i] });

        var p = Pedido();
        var r = await Servico().SimularImpactoAsync(_v1.Id, new ParametrosProdutoRequest(p.TaxaPremio, p.MargemPercentual, p.ImpostoPercentual,
            p.CapitalPorHectare, p.PrazoAdesaoDiasAposSementeira, p.MinimoCoberturaDadosPercentual, p.LimiteAutorizacaoAutomatica, p.Fases), default);

        Assert.True(r.Valido);
        var impacto = Assert.Single(r.ImpactoApolices);
        Assert.Equal(230_000m, impacto.ValorActual);   // gatilho 90: (90−44)/60 × 300 000
        Assert.Equal(195_000m, impacto.ValorProposto); // gatilho 70: (70−44)/40 × 300 000
        Assert.Equal(-35_000m, r.Resumo!.Variacao);
        Assert.Equal(27_686.40m, r.PremioExemplo!.Actual.Total);
        Assert.Equal(0, _uow.Gravacoes);
        Assert.Single(_produtos.Produtos);
    }

    [Fact]
    public async Task SimularImpacto_Invalido_DevolveErrosSemExcepcao()
    {
        var r = await Servico().SimularImpactoAsync(_v1.Id,
            new ParametrosProdutoRequest(0.9m, 0.28m, 0.03m, 250_000m, 15, 0.8m, 1_000_000m, []), default);
        Assert.False(r.Valido);
        Assert.Contains(r.Erros, e => e.Contains("taxa"));
        Assert.Contains(r.Erros, e => e.Contains("pelo menos uma fase"));
    }
}
