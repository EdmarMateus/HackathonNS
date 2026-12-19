using CadeLabs.Application.Calculators;
using CadeLabs.Application.Calculators.Indicadores;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

public class GatilhoMultiFonteTests
{
    [Fact]
    public void CatalogoFontes_IncluiChirpsCopernicusEcmwfEEra5()
    {
        Assert.Equal("CHIRPS", CatalogoFontes.Chirps);
        Assert.Equal("COPERNICUS", CatalogoFontes.Copernicus);
        Assert.Equal("ECMWF", CatalogoFontes.Ecmwf);
        Assert.Equal("ERA5", CatalogoFontes.Era5);
    }

    [Fact]
    public void ApenasUmaFonteApontaSeca_NaoDisparaGatilho()
    {
        var leituras = new List<LeituraFonteJanela>
        {
            new("CHIRPS", "CHIRPS v3", 40m, 30),
            new("COPERNICUS", "Copernicus C3S", 95m, 30),
            new("ECMWF", "ECMWF", 100m, 30),
            new("ERA5", "ERA5", 92m, 30)
        };

        var r = GatilhoMultiFonteCalculator.Avaliar(
            capitalFase: 250_000m,
            gatilhoSecaMm: 80m,
            saidaSecaMm: 20m,
            gatilhoExcessoMm: 180m,
            saidaExcessoMm: 300m,
            diasJanela: 30,
            coberturaMinima: 0.80m,
            leituras);

        Assert.False(r.GatilhoDisparado);
        Assert.Equal("Normal", r.TipoEvento);
        Assert.Equal(1, r.FontesQueDispararam);
        Assert.Equal(0m, r.ValorIndemnizacaoEstimado);
    }

    [Fact]
    public void DuasOuMaisFontesApontamSeca_DisparaGatilhoECalculaIndemnizacao()
    {
        var leituras = new List<LeituraFonteJanela>
        {
            new("CHIRPS", "CHIRPS v3", 50m, 30),     // severidade = (80-50)/(80-20) = 0.50
            new("COPERNICUS", "Copernicus C3S", 50m, 30), // severidade = 0.50
            new("ECMWF", "ECMWF", 90m, 30),
            new("ERA5", "ERA5", 88m, 30)
        };

        var r = GatilhoMultiFonteCalculator.Avaliar(
            capitalFase: 250_000m,
            gatilhoSecaMm: 80m,
            saidaSecaMm: 20m,
            gatilhoExcessoMm: 180m,
            saidaExcessoMm: 300m,
            diasJanela: 30,
            coberturaMinima: 0.80m,
            leituras);

        Assert.True(r.GatilhoDisparado);
        Assert.Equal("AusenciaChuva", r.TipoEvento);
        Assert.Equal(2, r.FontesQueDispararam);
        Assert.Equal(0.5m, r.SeveridadeConsolidada);
        Assert.Equal(125_000m, r.ValorIndemnizacaoEstimado);
    }

    [Fact]
    public void DuasOuMaisFontesApontamExcessoDeChuva_DisparaGatilhoECalculaIndemnizacao()
    {
        var leituras = new List<LeituraFonteJanela>
        {
            new("ECMWF", "ECMWF", 240m, 30),  // severidade = (240-180)/(300-180) = 0.50
            new("ERA5", "ERA5", 240m, 30),    // severidade = 0.50
            new("CHIRPS", "CHIRPS v3", 150m, 30)
        };

        var r = GatilhoMultiFonteCalculator.Avaliar(
            capitalFase: 200_000m,
            gatilhoSecaMm: 80m,
            saidaSecaMm: 20m,
            gatilhoExcessoMm: 180m,
            saidaExcessoMm: 300m,
            diasJanela: 30,
            coberturaMinima: 0.80m,
            leituras);

        Assert.True(r.GatilhoDisparado);
        Assert.Equal("ExcessoChuva", r.TipoEvento);
        Assert.Equal(2, r.FontesQueDispararam);
        Assert.Equal(0.5m, r.SeveridadeConsolidada);
        Assert.Equal(100_000m, r.ValorIndemnizacaoEstimado);
    }

    [Fact]
    public void MenosDeDuasFontesComCoberturaSuficiente_DadosInsuficientes()
    {
        var leituras = new List<LeituraFonteJanela>
        {
            new("CHIRPS", "CHIRPS v3", 10m, 30),
            new("COPERNICUS", "Copernicus C3S", 10m, 10) // < 24 dias (80% de 30)
        };

        var r = GatilhoMultiFonteCalculator.Avaliar(
            capitalFase: 250_000m,
            gatilhoSecaMm: 80m,
            saidaSecaMm: 20m,
            gatilhoExcessoMm: 180m,
            saidaExcessoMm: 300m,
            diasJanela: 30,
            coberturaMinima: 0.80m,
            leituras);

        Assert.False(r.GatilhoDisparado);
        Assert.Equal("DadosInsuficientes", r.TipoEvento);
    }

    [Fact]
    public void IndemnizacaoCalculator_ExcessoMm_CalculaSeveridadeLinear()
    {
        var fase = new FaseCobertura
        {
            Nome = "Floração Excesso",
            DiaInicio = 0,
            DiaFim = 29,
            PesoCapital = 0.50m,
            GatilhoMm = 180m,
            SaidaMm = 300m,
            Indice = TipoIndice.ExcessoMm
        };
        var sementeira = new DateOnly(2026, 12, 1);
        var leituras = Enumerable.Range(0, 30)
            .Select(d => (sementeira.AddDays(d), 8m)) // 240 mm total
            .ToList();

        var res = IndemnizacaoCalculator.AvaliarFase(fase, 200_000m, sementeira, leituras, sementeira.AddDays(30), "Estação Teste");

        Assert.Equal(EstadoAvaliacaoFase.Fechada, res.Estado);
        Assert.Equal(0.5m, res.Severidade);
        Assert.Equal(50_000m, res.ValorCalculado); // 200_000 * 0.50 * 0.50
    }
}
