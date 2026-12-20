using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Modo demonstração numa parcela marcada: apólice DEMO, chuva injectada, relógio, duplicado, falha de dados e reposição.</summary>
public class DemoSessaoTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public Task InitializeAsync() => _factory.SemearAsync();
    public Task DisposeAsync() { _factory.Dispose(); return Task.CompletedTask; }

    private HttpClient Como(string perfil, Guid? agricultor = null)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (agricultor is { } a) http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", a.ToString());
        return http;
    }

    private static async Task<T> Ler<T>(HttpResponseMessage r, HttpStatusCode esperado = HttpStatusCode.OK)
    {
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == esperado, $"{(int)r.StatusCode}: {corpo}");
        return JsonSerializer.Deserialize<T>(corpo, Json)!;
    }

    private async Task<Guid> ParcelaMarcadaAsync() => (await ParcelaAsync(Cultura.Milho)).Parcela;

    private async Task<(Guid Agricultor, Guid Parcela)> ParcelaAsync(Cultura cultura)
    {
        var gestor = Como("Gestor");
        var ag = await Ler<AgricultorResponse>(await gestor.PostAsJsonAsync("/api/v1/agricultores",
            new { nome = "Ana Cliente", email = "ana@exemplo.ao", nif = "009000778LA041", telefone = "923000778" }), HttpStatusCode.Created);
        using (var s = _factory.Services.CreateScope())
            await s.ServiceProvider.GetRequiredService<IAgricultorService>().DefinirContaAsync(ag.Id, new(TipoContaPagamento.MulticaixaExpress, "923000778"), default);
        var fz = await Ler<FazendaResponse>(await gestor.PostAsJsonAsync("/api/v1/fazendas",
            new { agricultorId = ag.Id, nome = "Lavra", areaHectares = 4m, localizacao = new { provincia = "Huila", municipio = "Chipindo" } }), HttpStatusCode.Created);
        var pc = await Ler<ParcelaResponse>(await gestor.PostAsJsonAsync("/api/v1/parcelas",
            new { fazendaId = fz.Id, nome = "Talhão", cultura = cultura.ToString(), areaHectares = 2m }), HttpStatusCode.Created);
        await Ler<ParcelaResponse>(await Como("Cliente", ag.Id).PutAsJsonAsync($"/api/v1/parcelas/{pc.Id}/geometria",
            new { geometria = JsonDocument.Parse(LocalDemo.Huila.Quadrado(2m)).RootElement }));
        return (ag.Id, pc.Id);
    }

    [Fact]
    public async Task Cliente_E_DemoDesligada_Recebem403()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente", Guid.NewGuid()).GetAsync("/api/v1/demo/sessao")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Operador").GetAsync("/api/v1/demo/sessao")).StatusCode);
        using var desligada = _factory.WithWebHostBuilder(b => b.UseSetting("DEMO_ENABLED", "false"));
        var http = desligada.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        var r = await http.GetAsync("/api/v1/demo/sessao");
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        Assert.Contains("DEMO_DESACTIVADA", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Carteira_CriaAsOitoApolices()
    {
        var c = await Ler<DemoCarteiraResponse>(await Como("Gestor").PostAsync("/api/v1/demo/carteira", null));
        Assert.Equal((8, 8), (c.Apolices, c.Itens.Count));
        var i = c.Itens.ToDictionary(x => x.Codigo);
        foreach (var (codigo, pct) in new[] { ("01", 50m), ("02", 0m), ("04", 100m), ("05", 0m), ("07", 50m) })
            Assert.Equal((codigo, i[codigo].Capital * pct / 100m), (codigo, i[codigo].Indemnizacao));
        Assert.All(new[] { "03", "06", "08" }, x => Assert.Null(i[x].Indemnizacao));
    }

    [Fact]
    public async Task Sessao_CenariosDuplicadoFalhaEReposicao()
    {
        var parcela = await ParcelaMarcadaAsync();
        var http = Como("Gestor");
        Assert.Equal(parcela, Assert.Single((await Ler<DemoSessaoResponse>(await http.GetAsync("/api/v1/demo/sessao"))).Parcelas).Id);

        var a = await Ler<DemoApoliceResponse>(await http.PostAsync($"/api/v1/demo/sessao/parcelas/{parcela}/apolice", null));
        Assert.True(MarcaDemo.EhApolice(a.Numero), a.Numero);
        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        Assert.True(a.Fim >= hoje, $"{a.Fim}");
        Assert.Contains("anela de vendas", a.Mensagem);
        var url = $"/api/v1/demo/sessao/apolices/{a.Id}";
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsync($"{url}/avancar", null)).StatusCode); // ainda sem chuva
        // Um pedido normal não avalia a apólice DEMO com dados reais.
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsJsonAsync("/api/v1/eventos/gerar", new { apoliceId = a.Id })).StatusCode);

        foreach (var (cenario, nivel, pct) in new[]
                 {
                     (CenarioChuva.Normal, (string?)null, 0m), (CenarioChuva.SecaLigeira, "Seca ligeira", 25m), (CenarioChuva.SecaModerada, "Seca moderada", 50m),
                     (CenarioChuva.SecaSevera, "Seca severa", 100m), (CenarioChuva.ExcessoLigeiro, "Excesso ligeiro", 25m), (CenarioChuva.ExcessoModerado, "Excesso moderado", 50m)
                 })
        {
            var c = await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/chuva/{cenario}", null));
            Assert.Null(c.Evento);
            Assert.Equal((MarcaDemo.Fonte, (decimal)(int)cenario, 0), (c.Chuva!.Fonte, c.Chuva.PctNormal, c.Chuva.DiasEmFalta));
            var e = await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/avancar", null));
            Assert.Equal(((decimal)(int)cenario, nivel, a.Capital * pct / 100m), (e.Evento!.IndicePct, e.Evento.NivelNome, e.Evento.ValorCalculado));
            Assert.Equal((MarcaDemo.Fonte, "demonstracao", a.Fim.AddDays(10)), (e.Evento.Fonte, e.Evento.OrigemDados, e.AvaliadaEm));
            Assert.True(e.Decisao == "Automática", string.Join(" ", e.Porque));
            Assert.StartsWith(MarcaDemo.Aviso, e.Notificacao!.Titulo);
            Assert.StartsWith("EVT-DEMO-", e.Evento.Referencia);
        }

        var dup = await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/reenviar", null));
        Assert.True(dup.Duplicado);
        Assert.Equal("Excesso moderado", dup.Evento!.NivelNome);

        await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/chuva/SecaSevera", null));
        var falha = await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/falha", null));
        Assert.Equal(("Operador", 8, EstadoEventoSinistro.EmRevisao), (falha.Decisao, falha.Chuva!.DiasEmFalta, falha.Evento!.Estado));
        Assert.NotEmpty(falha.Porque);

        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Empty(await db.ObservacoesPrecipitacao.Where(o => o.OrigemDados == MarcaDemo.OrigemObservacao).ToListAsync()); // invisível às leituras
        Assert.NotEmpty(await db.ObservacoesPrecipitacao.IgnoreQueryFilters().Where(o => o.OrigemDados == MarcaDemo.OrigemObservacao).ToListAsync());
        Assert.Empty(await s.ServiceProvider.GetRequiredService<IRiscoRepository>().AcumulacaoAsync(a.Inicio, null, default));
        Assert.Contains(await db.RegistosAuditoria.ToListAsync(), r => r.EntidadeId == a.Id && r.Detalhe!.Contains("janela de vendas"));

        // Uma apólice real ao lado: a reposição não lhe toca.
        var (_, _, real) = await _factory.EmitirDemoAsync(terminada: true);
        Assert.Equal(1, (await Ler<DemoReporResponse>(await http.DeleteAsync("/api/v1/demo/sessao"))).ApolicesRemovidas);
        Assert.Equal(real.Id, Assert.Single(await db.Apolices.AsNoTracking().ToListAsync()).Id);
        Assert.Single(await db.Propostas.AsNoTracking().ToListAsync());
        Assert.Empty(await db.EventosSinistro.AsNoTracking().ToListAsync());
        Assert.False(await db.ObservacoesPrecipitacao.IgnoreQueryFilters().AnyAsync(o => o.OrigemDados == MarcaDemo.OrigemObservacao));
        Assert.False(await db.FontesDados.AnyAsync(f => f.Codigo == MarcaDemo.Fonte));
        Assert.NotNull(await db.Parcelas.AsNoTracking().FirstOrDefaultAsync(p => p.Id == parcela));
    }

    /// <summary>O fluxo normal do cliente (cotar, propor, aceitar) e o fecho pela demonstração: prémio simulado e apólice real.</summary>
    private async Task<DemoApoliceResponse> ApoliceRealAsync(Cultura cultura)
    {
        var (agricultor, parcela) = await ParcelaAsync(cultura);
        var cliente = Como("Cliente", agricultor);
        var cot = await Ler<CotacaoResponse>(await cliente.PostAsJsonAsync("/api/v1/cotacoes", new { parcelaId = parcela }));
        // Se as condições-padrão passarem a taxa máxima, vende-se uma alternativa, como no simulador.
        var alternativa = cot.Elegivel ? "Nenhuma" : cot.Alternativas.First(a => a.Vendavel).Codigo.ToString();
        var prop = await Ler<PropostaResponse>(await cliente.PostAsJsonAsync("/api/v1/propostas", new { parcelaId = parcela, alternativa }), HttpStatusCode.Created);
        var http = Como("Gestor");
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsync($"/api/v1/demo/sessao/propostas/{prop.Id}/concluir", null)).StatusCode); // o cliente ainda não aceitou
        await Ler<PropostaResponse>(await cliente.PostAsJsonAsync($"/api/v1/propostas/{prop.Id}/aceitar", new { aceitoCondicoes = true }));
        Assert.Equal(prop.Id, Assert.Single((await Ler<DemoSessaoResponse>(await http.GetAsync("/api/v1/demo/sessao"))).Propostas).Id);
        var a = await Ler<DemoApoliceResponse>(await http.PostAsync($"/api/v1/demo/sessao/propostas/{prop.Id}/concluir", null));
        Assert.True(a.Real);
        Assert.False(MarcaDemo.EhApolice(a.Numero), a.Numero);
        return a;
    }

    [Theory]
    [InlineData(Cultura.Milho)]
    [InlineData(Cultura.Feijao)]
    [InlineData(Cultura.BatataDoce)]
    public async Task ApoliceReal_DaSimulacaoAoPagamento_EAReposicaoSoApagaODaDemonstracao(Cultura cultura)
    {
        var a = await ApoliceRealAsync(cultura);
        var http = Como("Gestor");
        var url = $"/api/v1/demo/sessao/apolices/{a.Id}";
        Assert.Equal(a.Id, Assert.Single((await Ler<DemoSessaoResponse>(await http.GetAsync("/api/v1/demo/sessao"))).Reais).Id);

        await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/chuva/SecaModerada", null));
        var e = await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/avancar", null));
        Assert.True(e.Decisao == "Automática", string.Join(" ", e.Porque));
        Assert.Equal(("Seca moderada", true), (e.Evento!.NivelNome, e.PorPagar));
        Assert.Equal(Math.Round(a.Capital * 0.5m, 2), e.Evento.ValorCalculado);
        Assert.StartsWith(MarcaDemo.Evento, e.Evento.Referencia);
        Assert.StartsWith(MarcaDemo.Aviso, e.Notificacao!.Titulo);
        // Um pedido normal não mistura dados reais com o evento da demonstração: devolve o que existe.
        Assert.True((await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/reenviar", null))).Duplicado);

        var pago = await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/pagar", null));
        Assert.Equal((EstadoEventoSinistro.Pago, false), (pago.Evento!.Estado, pago.PorPagar));
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsync($"{url}/pagar", null)).StatusCode);

        await Ler<DemoReporResponse>(await http.DeleteAsync("/api/v1/demo/sessao"));
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(a.Id, Assert.Single(await db.Apolices.AsNoTracking().ToListAsync()).Id);
        Assert.Empty(await db.EventosSinistro.AsNoTracking().ToListAsync());
        Assert.Empty(await db.PagamentosIndemnizacao.AsNoTracking().ToListAsync());
        Assert.DoesNotContain(await db.Notificacoes.AsNoTracking().ToListAsync(), n => n.Titulo.StartsWith(MarcaDemo.Aviso));
        Assert.False(await db.ObservacoesPrecipitacao.IgnoreQueryFilters().AnyAsync(o => o.OrigemDados == MarcaDemo.OrigemObservacao));
    }

    [Fact]
    public async Task ExcessoQueSobe_PagaSoADiferenca_ENaoDuplica()
    {
        var parcela = await ParcelaMarcadaAsync();
        var http = Como("Gestor");
        var a = await Ler<DemoApoliceResponse>(await http.PostAsync($"/api/v1/demo/sessao/parcelas/{parcela}/apolice", null));
        var url = $"/api/v1/demo/sessao/apolices/{a.Id}";
        var r = await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/excesso-sobe", null));
        Assert.Equal(["Excesso ligeiro", "Excesso moderado"], r.Eventos.Select(e => e.NivelNome));
        Assert.Equal([a.Capital * 0.25m, a.Capital * 0.25m], r.Eventos.Select(e => e.ValorCalculado));
        Assert.Equal((0m, a.Capital * 0.25m), (r.Eventos[0].JaPago, r.Eventos[1].JaPago));
        Assert.Equal((EstadoEventoSinistro.Pago, EstadoEventoSinistro.Aprovado), (r.Eventos[0].Estado, r.Eventos[1].Estado));
        Assert.True((await Ler<DemoApoliceResponse>(await http.PostAsync($"{url}/reenviar", null))).Duplicado);
    }

    [Fact]
    public async Task PercorrerTudo_MostraCadaPasso_ERepetirNaoAcumula()
    {
        var http = Como("Gestor");
        await Ler<DemoPercursoResponse>(await http.PostAsync("/api/v1/demo/sessao/percorrer", null));
        var r = await Ler<DemoPercursoResponse>(await http.PostAsync("/api/v1/demo/sessao/percorrer", null));
        Assert.Equal(["Agricultor", "Parcela no mapa", "Simulação e prémio", "Apólice", "Chuva injectada", "Relógio", "Gatilho", "Indemnização", "Decisão", "Pagamento", "Notificação"],
            r.Passos.Select(p => p.Titulo));
        Assert.Equal(("Seca moderada", EstadoEventoSinistro.Pago, r.Apolice.Capital / 2), (r.Apolice.Evento!.NivelNome, r.Apolice.Evento.Estado, r.Apolice.Evento.ValorCalculado));
        Assert.Contains("× 50 %", r.Passos[7].Detalhe);
        Assert.StartsWith(MarcaDemo.Aviso, r.Passos[10].Detalhe);
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Agricultores.CountAsync(x => x.Email == "demo.percurso@cadelabs.ao"));
        Assert.Single(await db.Apolices.AsNoTracking().ToListAsync());
    }

    [Fact]
    public void Distribuir_SomaOTotal_NaProporcaoDaClimatologia()
    {
        var r = DemoSessaoService.Distribuir(new Dictionary<DateOnly, decimal> { [new(2026, 11, 1)] = 1m, [new(2026, 11, 2)] = 2m, [new(2026, 11, 3)] = 0m }, 100m);
        Assert.Equal(100m, r.Values.Sum());
        Assert.Equal((33.3333m, 66.6667m, 0m), (r[new(2026, 11, 1)], r[new(2026, 11, 2)], r[new(2026, 11, 3)]));
    }
}
