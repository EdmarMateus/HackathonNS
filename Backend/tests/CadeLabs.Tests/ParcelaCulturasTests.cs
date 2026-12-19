using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Tests;

public class ParcelaCulturasTests
{
    private readonly ParcelaRepositorioFalso _parcelas = new();
    private readonly ParcelaCulturaRepositorioFalso _culturas = new();
    private readonly FazendaRepositorioFalso _fazendas = new();
    // As regras do consórcio testam-se com várias culturas activas; no piloto só o Milho está activo.
    private readonly OpcoesCobertura _opcoes = new() { CulturasActivas = [Cultura.Milho, Cultura.BatataDoce, Cultura.Amendoim, Cultura.Mandioca] };
    private readonly Fazenda _fazenda = new() { Nome = "F", AreaHectares = 300m, Localizacao = new Localizacao { Provincia = Provincia.Huila, Municipio = "M" } };

    public ParcelaCulturasTests() => _fazendas.Fazendas.Add(_fazenda);

    private ParcelaService Servico() => new(_parcelas, _culturas, _fazendas, _opcoes, new RelogioFixo(new DateOnly(2026, 12, 12)), new UnitOfWorkFalso(), new AcessoLivre(), new ActorFalso(), null!, null!, null!);

    private Task<Application.DTOs.Response.ParcelaResponse> Criar(params CulturaParcelaRequest[] culturas) =>
        Servico().CreateAsync(new CreateParcelaRequest(_fazenda.Id, $"P{_parcelas.Parcelas.Count}", null, null,
            new AreaRequest(2.5m, "km2"), culturas), CancellationToken.None);

    [Fact]
    public async Task Consorcio_60_40_EmKm2()
    {
        var r = await Criar(new(Cultura.Milho, 60m), new(Cultura.BatataDoce, 40m));
        Assert.Equal(250m, r.AreaHa);
        Assert.Equal("2,5 km² = 250 ha", r.AreaOriginal.Texto);
        Assert.Equal("2026/2027", r.Campanha);
        Assert.Equal(Cultura.Milho, r.Cultura); // campo antigo = a maior
        Assert.Equal([150m, 100m], r.Culturas.Select(c => c.AreaHa));
        Assert.Equal(0m, r.PercentagemLivre);
    }

    [Fact]
    public async Task PorOmissao_AsCulturasDoPiloto_CulturaInactivaRecusa()
    {
        _opcoes.CulturasActivas = new OpcoesCobertura().CulturasActivas;
        Assert.Contains("use Milho, Feijão, Batata-doce", (await Assert.ThrowsAsync<DomainException>(() => Criar(new CulturaParcelaRequest(Cultura.Mandioca, 100m)))).Message);
        Assert.Equal(Cultura.Milho, (await Criar(new CulturaParcelaRequest(Cultura.Milho, 100m))).Cultura);
    }

    [Fact]
    public async Task SomaPassaDe100_Recusa() =>
        Assert.Contains("não pode passar 100%",
            (await Assert.ThrowsAsync<DomainException>(() => Criar(new(Cultura.Milho, 70m), new(Cultura.BatataDoce, 40m)))).Message);

    [Fact]
    public async Task MesmaCulturaRepetida_Recusa() =>
        await Assert.ThrowsAsync<DomainException>(() => Criar(new(Cultura.Milho, 50m), new(Cultura.Milho, 20m)));

    [Fact]
    public async Task MaisDeTresCulturas_Recusa_MensagemClara()
    {
        var e = await Assert.ThrowsAsync<DomainException>(() =>
            Criar(new(Cultura.Milho, 25m), new(Cultura.BatataDoce, 25m), new(Cultura.Amendoim, 25m), new(Cultura.Mandioca, 25m)));
        Assert.Contains("Esta parcela já tem 3 culturas nesta campanha", e.Message);
    }

    [Fact]
    public async Task LimiteConfiguravel()
    {
        _opcoes.MaxCulturasPorParcela = 4;
        var r = await Criar(new(Cultura.Milho, 25m), new(Cultura.BatataDoce, 25m), new(Cultura.Amendoim, 25m), new(Cultura.Mandioca, 25m));
        Assert.Equal(4, r.Culturas.Count);
    }

    [Fact]
    public async Task CulturaComApolice_NaoPodeSairNemMudarPercentagem()
    {
        var r = await Criar(new(Cultura.Milho, 60m), new(Cultura.BatataDoce, 40m));
        var batata = r.Culturas.First(c => c.Cultura == Cultura.BatataDoce);
        _culturas.ComApolice.Add(batata.Id);

        await Assert.ThrowsAsync<DomainException>(() => Servico().DefinirCulturasAsync(r.Id,
            new DefinirCulturasRequest(null, [new(Cultura.Milho, 100m)]), CancellationToken.None));
        await Assert.ThrowsAsync<DomainException>(() => Servico().DefinirCulturasAsync(r.Id,
            new DefinirCulturasRequest(null, [new(Cultura.Milho, 50m), new(Cultura.BatataDoce, 50m)]), CancellationToken.None));

        var ok = await Servico().DefinirCulturasAsync(r.Id,
            new DefinirCulturasRequest(null, [new(Cultura.Milho, 30m), new(Cultura.BatataDoce, 40m), new(Cultura.Amendoim, 30m)]), CancellationToken.None);
        Assert.Equal(3, ok.Culturas.Count);
    }

    [Fact]
    public async Task CampoAntigo_Cultura_Cria100PorCento_EAreaHectares()
    {
        var r = await Servico().CreateAsync(new CreateParcelaRequest(_fazenda.Id, "Antiga", Cultura.Milho, 2m), CancellationToken.None);
        var c = Assert.Single(r.Culturas);
        Assert.Equal(100m, c.PercentagemArea);
        Assert.Equal("ha", r.AreaOriginal.Unidade);
    }
}
