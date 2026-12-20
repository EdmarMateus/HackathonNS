using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Ecrã "Fontes de dados": INAMET, GGPN, CHIRPS e ERA5, e a comparação INAMET × CHIRPS.</summary>
public class FontesDeDadosEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public Task InitializeAsync() => _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Como(string perfil)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        return http;
    }

    private async Task<T> NaBaseAsync<T>(Func<AppDbContext, Task<T>> f)
    {
        using var s = _factory.Services.CreateScope();
        return await f(s.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>Estação com 4 mm por dia de 1991 a 2025 e, em cada dez dias, um em falta.</summary>
    private Task EstacaoAsync() => NaBaseAsync(async db =>
    {
        var fonte = await db.FontesDados.SingleAsync(f => f.Codigo == "INAMET");
        var versao = new VersaoConjuntoDados { FonteDadosId = fonte.Id, Versao = "teste", Estado = EstadoVersao.Final };
        var local = new LocalObservacao { Tipo = TipoLocalObservacao.Estacao, Codigo = "INAMET-TESTE-VS", Latitude = -14.9, Longitude = 13.5, Provincia = Provincia.Huila, Virtual = true };
        db.AddRange(versao, local);
        for (var d = new DateOnly(1991, 1, 1); d <= new DateOnly(2025, 12, 31); d = d.AddDays(1))
        {
            var falta = d.DayNumber % 10 == 0;
            db.ObservacoesPrecipitacao.Add(new ObservacaoPrecipitacao
            {
                FonteDadosId = fonte.Id, VersaoId = versao.Id, LocalObservacaoId = local.Id, Inicio = d, Fim = d, Granularidade = Granularidade.Diaria,
                Milimetros = falta ? null : 4m, Qualidade = falta ? QualidadeObservacao.EmFalta : QualidadeObservacao.Actualizado, IngeridaEm = DateTime.UtcNow, HashOrigem = "t", HashBruto = "t"
            });
        }
        return await db.SaveChangesAsync();
    });

    [Fact]
    public async Task Fontes_MostramOQueEstaGravado_ENaoInventamOQueFalta()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/dados/fontes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente").GetAsync("/api/v1/dados/fontes")).StatusCode);
        await EstacaoAsync();
        var f = (await Como("Operador").GetFromJsonAsync<FontesDeDadosResponse>("/api/v1/dados/fontes", Json))!;

        var e = Assert.Single(f.Inamet);
        Assert.Equal((true, new DateOnly(1991, 1, 1), new DateOnly(2025, 12, 31), 12_784, 90.0m), (e.Virtual, e.Inicio, e.UltimaData, e.Registos, e.CompletudePct));

        foreach (var codigo in new[] { "APTIDAO_MILHO", "APTIDAO_FEIJAO", "APTIDAO_BATATADOCE", "MUNICIPIOS", "RIOS", "SPI3", "PCTNORMAL", "NDVI", "NDVI_ANUAL" })
        {
            var c = f.Ggpn.Single(x => x.Codigo == codigo);
            Assert.NotEmpty(c.Versao);
            Assert.All(c.Ficheiros, x => Assert.Equal(64, x.Sha256.Length));
        }
        Assert.Equal(54.7m, f.Ggpn.Single(x => x.Codigo == "APTIDAO_FEIJAO").Cobertura.Single(x => x.Provincia == "Huila").Valor);

        var chirps = f.Externas.Single(x => x.Codigo == "CHIRPS");
        Assert.Equal((EstadoAdaptador.Ligado, null), (chirps.Estado, chirps.UltimaExtraccao));
        Assert.StartsWith("1991 a 2025", chirps.Serie);
        Assert.Equal((EstadoAdaptador.SemDados, null), f.Externas.Where(x => x.Codigo == "ERA5").Select(x => (x.Estado, x.UltimaExtraccao)).Single());
    }

    [Theory]
    [InlineData(Cultura.Milho)]
    [InlineData(Cultura.Feijao)]
    [InlineData(Cultura.BatataDoce)]
    public async Task InametChirps_AcumuladoPorAnoEDiferencaDePe(Cultura cultura)
    {
        await EstacaoAsync();
        var r = (await Como("Gestor").GetFromJsonAsync<InametChirpsResponse>($"/api/v1/dados/fontes/inamet-chirps?estacao=INAMET-TESTE-VS&cultura={cultura}", Json))!;
        Assert.Equal(34, r.Anos.Count); // 1991 a 2024: o período atravessa o ano
        Assert.True(r.Anos.Count(a => a.InametMm is not null && a.ChirpsMm > 0) >= 25);
        Assert.NotNull(r.PeChirpsPct);
        Assert.NotNull(r.DiferencaPePct);
        Assert.Equal(0m, r.PeInametPct); // chove sempre o mesmo: nunca há pagamento
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Gestor").GetAsync("/api/v1/dados/fontes/inamet-chirps?estacao=NAO-EXISTE")).StatusCode);
    }

    [Fact]
    public async Task SeedEssencial_RepoeProdutosEParametrosDasCulturas_SemDuplicar()
    {
        await NaBaseAsync(async db =>
        {
            db.ParametrosActuariais.RemoveRange(db.ParametrosActuariais.Where(p => p.Codigo.Contains("FEIJAO")));
            db.ProdutosSeguro.RemoveRange(db.ProdutosSeguro.Where(p => p.Cultura == Cultura.Feijao));
            return await db.SaveChangesAsync();
        });
        for (var i = 0; i < 2; i++)
        {
            using var s = _factory.Services.CreateScope();
            await s.ServiceProvider.GetRequiredService<DadosReferenciaSeeder>().SeedEssencialAsync();
        }
        Assert.Equal(1, await NaBaseAsync(db => db.ProdutosSeguro.CountAsync(p => p.Cultura == Cultura.Feijao)));
        Assert.Equal(3, await NaBaseAsync(db => db.ProdutosSeguro.CountAsync()));
        Assert.True(await NaBaseAsync(db => db.ParametrosActuariais.CountAsync(p => p.Codigo.Contains("FEIJAO"))) >= 13); // 4 fases × 2, custo e 2 períodos
        Assert.Empty(await NaBaseAsync(db => db.ParametrosActuariais.GroupBy(p => p.Codigo).Where(g => g.Count() > 1).Select(g => g.Key).ToListAsync()));
    }
}
