using CadeLabs.Application.Models;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

public class ElegibilidadeServiceTests
{
    private static readonly DateOnly Sementeira = new(2026, 11, 20);
    private readonly ElegibilidadeService _service = new(new RelogioFixo(Sementeira.AddDays(5)));

    private static ProdutoSeguro Produto(bool activo = true) => new()
    {
        Nome = "Seguro Milho Sequeiro",
        Cultura = Cultura.Milho,
        CapitalPorHectare = 250_000m,
        PrazoAdesaoDiasAposSementeira = 15,
        Activo = activo
    };

    private static EstacaoMeteorologica Estacao() => new()
    {
        Nome = "INAMET Lubango",
        Provincia = Provincia.Huila,
        Fonte = OrigemDados.Inamet
    };

    private static ContextoElegibilidade Contexto(
        ProdutoSeguro? produto = null, EstacaoMeteorologica? estacao = null,
        DateOnly? adesao = null, decimal? capital = 500_000m, bool semProduto = false, bool semEstacao = false) =>
        new(Cultura.Milho, Provincia.Huila,
            semProduto ? null : produto ?? Produto(),
            semEstacao ? null : estacao ?? Estacao(),
            Sementeira, capital, adesao);

    [Fact]
    public void TudoCerto_Elegivel()
    {
        var r = _service.Avaliar(Contexto());

        Assert.True(r.Elegivel);
        Assert.Empty(r.Motivos);
        Assert.Equal(new DateOnly(2026, 12, 5), r.PrazoAdesaoAte);
    }

    [Fact]
    public void SemProdutoParaCultura_Recusa()
    {
        var r = _service.Avaliar(Contexto(semProduto: true, capital: null));

        Assert.False(r.Elegivel);
        Assert.Equal(["Ainda não temos seguro para a cultura Milho."], r.Motivos);
    }

    [Fact]
    public void ProdutoInactivo_Recusa()
    {
        var r = _service.Avaliar(Contexto(produto: Produto(activo: false)));
        Assert.Contains("Ainda não temos seguro para a cultura Milho.", r.Motivos);
    }

    [Fact]
    public void SemFonteDeChuva_Recusa()
    {
        // P5: já não basta "a província não tem estação"; só recusa quando não há estação no raio NEM grelha.
        var r = _service.Avaliar(Contexto(semEstacao: true));

        Assert.False(r.Elegivel);
        var motivo = Assert.Single(r.Motivos);
        Assert.Contains("Não conseguimos medir a chuva da sua lavra (Huíla)", motivo);
        Assert.Contains("a menos de 30 km", motivo);
    }

    [Fact]
    public void SemDataDeAdesao_UsaHojeDoRelogio()
    {
        var service = new ElegibilidadeService(new RelogioFixo(Sementeira.AddDays(16)));
        var r = service.Avaliar(new ContextoElegibilidade(Cultura.Milho, Provincia.Huila, Produto(), Estacao(), Sementeira, 500_000m));
        Assert.False(r.Elegivel);
    }

    [Fact]
    public void AdesaoNoUltimoDiaDoPrazo_Elegivel()
    {
        var r = _service.Avaliar(Contexto(adesao: Sementeira.AddDays(15)));
        Assert.True(r.Elegivel);
    }

    [Fact]
    public void AdesaoForaDoPrazo_RecusaComDatas()
    {
        var r = _service.Avaliar(Contexto(adesao: Sementeira.AddDays(16)));

        Assert.False(r.Elegivel);
        var motivo = Assert.Single(r.Motivos);
        Assert.Equal("O prazo para aderir terminou. Semeou a 20/11/2026 e só podia aderir até 05/12/2026 (15 dias depois da sementeira).", motivo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CapitalNaoPositivo_Recusa(decimal capital)
    {
        var r = _service.Avaliar(Contexto(capital: capital));

        Assert.False(r.Elegivel);
        Assert.Equal(["O valor seguro (capital) tem de ser maior que zero."], r.Motivos);
    }

    [Fact]
    public void VariosProblemas_DevolveTodosOsMotivos()
    {
        var r = _service.Avaliar(Contexto(semEstacao: true, adesao: Sementeira.AddDays(30), capital: 0));

        Assert.False(r.Elegivel);
        Assert.Equal(3, r.Motivos.Count);
    }
}
