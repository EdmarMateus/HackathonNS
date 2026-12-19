using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Tests;

public class VersionamentoProdutoTests
{
    private readonly ProdutoRepositorioFalso _produtos = new();
    private readonly AuditoriaFalsa _auditoria = new();
    private readonly UnitOfWorkFalso _uow = new();
    private readonly ProdutoSeguro _v1 = Fixtures.Milho();

    public VersionamentoProdutoTests() => _produtos.Produtos.Add(_v1);

    private ProdutoService Servico() => new(_produtos, _auditoria, new ActorFalso(), new RelogioFixo(new DateOnly(2026, 12, 12)), _uow);

    private static NovaVersaoProdutoRequest Pedido(decimal limite = 800_000m, string? motivo = "Calibração com dados de 2025") => new(limite, motivo);

    [Fact]
    public async Task NovaVersao_ActivaANova_InactivaAAnterior_NumaTransaccao()
    {
        var v2 = await Servico().CriarVersaoAsync(_v1.Id, Pedido(), default);

        Assert.Equal((2, true, _v1.Id), (v2.Versao, v2.Activo, v2.ProdutoRaizId));
        Assert.Equal("Seguro Milho Sequeiro · v2", v2.Nome);
        Assert.Equal("Ana Funcionária", v2.CriadoPor);
        Assert.Equal(800_000m, v2.LimiteAutorizacaoAutomatica);
        Assert.Equal(1_000_000m, _v1.LimiteAutorizacaoAutomatica); // a versão antiga não foi editada
        Assert.False(_v1.Activo);
        Assert.Single(_produtos.Produtos, p => p.Activo && p.Cultura == Cultura.Milho);
        Assert.Equal([2], _uow.GravacoesPorTransaccao); // inactivar e inserir: dois SaveChanges dentro da mesma transacção
        Assert.Contains(_auditoria.Registos, r => r.Accao == "PublicarVersaoProduto");
    }

    [Fact]
    public async Task VersaoAntiga_NaoPodeSerBaseDeNovaVersao()
    {
        await Servico().CriarVersaoAsync(_v1.Id, Pedido(), default);
        var erro = await Assert.ThrowsAsync<DomainException>(() => Servico().CriarVersaoAsync(_v1.Id, Pedido(), default));
        Assert.Contains("versão activa (v2)", erro.Message);
    }

    [Fact]
    public async Task TerceiraVersao_NumeraSequencialmente()
    {
        var v2 = await Servico().CriarVersaoAsync(_v1.Id, Pedido(), default);
        var v3 = await Servico().CriarVersaoAsync(v2.Id, Pedido(), default);
        Assert.Equal((3, "Seguro Milho Sequeiro · v3", _v1.Id), (v3.Versao, v3.Nome, v3.ProdutoRaizId));
        Assert.Equal(3, (await Servico().ListVersoesAsync(_v1.Id, default)).Count);
    }

    [Fact]
    public async Task SemMotivo_OuLimiteNegativo_NaoGrava()
    {
        await Assert.ThrowsAsync<DomainException>(() => Servico().CriarVersaoAsync(_v1.Id, Pedido(motivo: ""), default));
        await Assert.ThrowsAsync<DomainException>(() => Servico().CriarVersaoAsync(_v1.Id, Pedido(-1m), default));
        Assert.Single(_produtos.Produtos);
        Assert.True(_v1.Activo);
        Assert.Equal(0, _uow.Gravacoes);
    }

    [Fact]
    public void VersaoPublicada_SoMudaActivoERaiz()
    {
        Assert.Empty(RegrasVersaoProduto.Proibidas(["Activo", "ProdutoRaizId", "UpdatedAt"]));
        Assert.Equal(["LimiteAutorizacaoAutomatica"], RegrasVersaoProduto.Proibidas(["Activo", "LimiteAutorizacaoAutomatica"]));
    }
}
