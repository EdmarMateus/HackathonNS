using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Fecho T5: os produtos de seca semeados cotam por níveis; o semeador é idempotente; aviso IMPOSTO_POR_DEFINIR.</summary>
public class FechoPremioNiveisTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = FechoUtilizadoresCarteiraTests.Json;
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        await CoberturaTeste.EstacaoHuilaAsync(_factory);
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Semeador_PublicaVersaoComNiveisLigados_EIdempotente()
    {
        await _factory.SemearAsync(); // segunda vez: não muda nada
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var milho = await db.ProdutosSeguro.Where(p => p.Cultura == Cultura.Milho && p.Risco == RiscoCoberto.Seca).ToListAsync();
        var activa = Assert.Single(milho, p => p.Activo);
        Assert.Equal(2, activa.Versao);
        Assert.Equal(2, milho.Count);
        var ligados = await db.LigacoesParametro.Where(l => l.EntidadeId == activa.Id).ToListAsync();
        Assert.All(PremioNiveisCalculator.CodigosNecessarios, c => Assert.Contains(ligados, l => l.ParametroCodigo == c));
        Assert.All(ligados.Where(l => l.EstadoNaAltura == EstadoParametro.Ilustrativo), l => Assert.Equal(PremioNiveisSeed.Justificacao, l.MotivoNaoOficial));
        // A versão anterior fica como estava (sem ligações novas): o que já foi emitido não muda.
        var anterior = milho.Single(p => !p.Activo);
        Assert.Empty(await db.LigacoesParametro.Where(l => l.EntidadeId == anterior.Id).ToListAsync());

        var p1 = await db.ParametrosActuariais.SingleAsync(p => p.Codigo == CodigosParametros.NivelProbabilidadePct(1));
        Assert.Equal((8m, 2), (p1.Valor, p1.Versao));
        Assert.Equal(2, await db.ParametrosActuariaisVersoes.CountAsync(v => v.Codigo == p1.Codigo));
    }

    [Fact]
    public async Task FluxoSeca_PropostaCotadaPorNiveis_PlausivelFaceATaxa()
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        var r = await http.PostAsync("/api/v1/demo/fluxo/Seca", null);
        Assert.True(r.StatusCode == HttpStatusCode.OK, await r.Content.ReadAsStringAsync());
        var proposta = (await r.Content.ReadFromJsonAsync<DemoFluxoResponse>(Json))!.Proposta;
        Assert.Equal(2, proposta.ProdutoVersao);
        Assert.StartsWith("Prémio por níveis", proposta.PremioPassos[0]);
        Assert.Equal(0m, proposta.Imposto);

        // 8 %×25 % + 3 %×50 % + 1 %×100 % = 4,5 % do capital; × 1,28 = 5,76 %. Por taxa (milho): 4,2 % × 1,28 × 1,03 ≈ 5,54 %.
        var niveis = Arredondamento.Aoa(proposta.Capital * 0.045m * 1.28m);
        Assert.Equal(niveis, proposta.PremioTotal);
        var taxa = PremioCalculator.Calcular(proposta.Capital, 0.042m, 0.28m, 0.03m).Total;
        Assert.InRange(proposta.PremioTotal / taxa, 1.0m, 1.1m);
    }

    [Fact]
    public async Task Cotacao_PorNiveis_TemAvisoImpostoEIlustrativo()
    {
        var gestor = _factory.CreateClient();
        gestor.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        var ag = await gestor.PostAsJsonAsync("/api/v1/agricultores", new { nome = "Teste Níveis", email = "niveis@exemplo.ao", nif = "007000007LA007", telefone = "923000777" });
        var agricultor = (await ag.Content.ReadFromJsonAsync<AgricultorResponse>(Json))!.Id;
        var f = await gestor.PostAsJsonAsync("/api/v1/fazendas", new
        {
            agricultorId = agricultor, nome = "Lavra Níveis", areaHectares = 5m,
            localizacao = new { provincia = "Huila", municipio = "Lubango", latitude = -14.9177, longitude = 13.4925, origem = "Gps" }
        });
        var fazenda = (await f.Content.ReadFromJsonAsync<FazendaResponse>(Json))!.Id;
        var p = await gestor.PostAsJsonAsync("/api/v1/parcelas", new { fazendaId = fazenda, nome = "P", cultura = "Milho", areaHectares = 2m });
        var parcela = (await p.Content.ReadFromJsonAsync<ParcelaResponse>(Json))!.Id;

        using var scope = _factory.Services.CreateScope();
        var hoje = scope.ServiceProvider.GetRequiredService<CadeLabs.Application.Interfaces.IClock>().Hoje;
        var c = await gestor.PostAsJsonAsync("/api/v1/cotacoes", new { parcelaId = parcela, dataSementeira = hoje.AddDays(-1) });
        var corpo = await c.Content.ReadAsStringAsync();
        Assert.True(c.IsSuccessStatusCode, corpo);
        var cot = JsonSerializer.Deserialize<CotacaoResponse>(corpo, Json)!;
        Assert.True(cot.Elegivel, string.Join("; ", cot.MotivosRecusa));
        Assert.Contains(cot.Avisos, a => a.StartsWith(PremioProduto.AvisoImposto));
        Assert.Contains(cot.Avisos, a => a.StartsWith(RegrasParametro.AvisoIlustrativo));
    }
}
