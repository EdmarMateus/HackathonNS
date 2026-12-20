using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Demo;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>
/// Cenário partilhado dos painéis: estação em Huíla, um Inspector com conta e as demos Seca, Divergencia, EventoDuplicado e
/// FalhaDeDados (tudo o que os ecrãs N01–N14 e I01 precisam de ver: evento, pagamento por autorizar, caso por triar, missão, apólice).
/// </summary>
public class PaineisCenario : IAsyncLifetime
{
    public static readonly JsonSerializerOptions Json = FechoUtilizadoresCarteiraTests.Json;
    public const string Senha = "Uma-Senha-Longa-2026";
    public ApiFactory Factory { get; } = new();
    public Dictionary<CenarioFluxo, DemoFluxoResponse> Demos { get; } = [];
    public Guid InspectorId { get; private set; }
    public string InspectorToken { get; private set; } = "";

    public async Task InitializeAsync()
    {
        await Factory.SemearAsync();
        await CoberturaTeste.EstacaoHuilaAsync(Factory);
        (InspectorId, InspectorToken) = await InspectorAsync("insp.paineis@nossa.ao");
        foreach (var c in new[] { CenarioFluxo.Seca, CenarioFluxo.Divergencia, CenarioFluxo.EventoDuplicado, CenarioFluxo.FalhaDeDados })
        {
            var r = await Como("Gestor").PostAsync($"/api/v1/demo/fluxo/{c}", null);
            Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
            Demos[c] = (await r.Content.ReadFromJsonAsync<DemoFluxoResponse>(Json))!;
        }
    }

    public async Task DisposeAsync() => await Factory.DisposeAsync();

    public HttpClient Como(string perfil, string? nome = null, Guid? agricultorId = null)
    {
        var http = Factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (nome is not null) http.DefaultRequestHeaders.Add("X-Demo-Utilizador", nome);
        if (perfil == "Cliente") http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", (agricultorId ?? Guid.NewGuid()).ToString());
        return http;
    }

    public HttpClient ComToken(string token)
    {
        var http = Factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    public async Task<(Guid Id, string Token)> InspectorAsync(string email)
    {
        var r = await Como("Gestor").PostAsJsonAsync("/api/v1/utilizadores",
            new { email, nomeCompleto = "Inspector " + email, perfil = "Inspector", palavraPasse = Senha });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await r.Content.ReadFromJsonAsync<UtilizadorResponse>(Json))!.Id;
        var entrar = await Factory.CreateClient().PostAsJsonAsync("/api/v1/auth/entrar", new { email, palavraPasse = Senha });
        Assert.True(entrar.IsSuccessStatusCode, await entrar.Content.ReadAsStringAsync());
        return (id, (await entrar.Content.ReadFromJsonAsync<SessaoResponse>(Json))!.AccessToken);
    }

    /// <summary>Evento de um cliente sem conta validada: vai ao Operador, que o aprova. O pagamento fica por autorizar.</summary>
    public async Task<EventoSinistroResponse> CasoAprovadoPeloOperadorAsync()
    {
        var (agricultorId, _, apolice) = await Factory.EmitirDemoAsync(terminada: true, n: Interlocked.Increment(ref _casos));
        Guid id;
        using (var s = Factory.Services.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Agricultores.SingleAsync(a => a.Id == agricultorId)).ContaValidadaEm = null;
            await db.SaveChangesAsync();
            var evento = await s.ServiceProvider.GetRequiredService<Application.Demo.IDemoFluxoService>().GerarEventoAsync(apolice, 55m, default);
            Assert.Equal(EstadoEventoSinistro.EmRevisao, evento.Estado);
            id = evento.Id;
        }
        var r = await Como("Operador", "Olga").PostAsJsonAsync($"/api/v1/eventos/{id}/decisao", new { aprovar = true, motivo = "Confirmado com a estação vizinha." });
        await JsonAsync(r);
        var decidido = (await r.Content.ReadFromJsonAsync<EventoSinistroResponse>(Json))!;
        Assert.Equal("Olga", Assert.Single(decidido.Decisoes).Operador); // a pessoa, não "Sistema (demo)"
        return decidido;
    }
    private int _casos = 2;

    /// <summary>O agricultor "[DEMO] Fluxo {cenario}".</summary>
    public async Task<Guid> AgricultorDeAsync(CenarioFluxo cenario)
    {
        var r = await JsonAsync(await Como("Gestor").GetAsync($"/api/v1/agricultores?q=Fluxo%20{cenario}"));
        return r.GetProperty("itens")[0].GetProperty("id").GetGuid();
    }

    public static async Task<JsonElement> JsonAsync(HttpResponseMessage r, HttpStatusCode esperado = HttpStatusCode.OK)
    {
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == esperado, $"{(int)r.StatusCode}: {corpo}");
        return corpo.Length == 0 ? default : JsonDocument.Parse(corpo).RootElement.Clone();
    }

    public static async Task<string?> CodigoAsync(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.TryGetProperty("codigo", out var c) ? c.GetString() : null;
}

/// <summary>Bloco A: referências, painel, fila, carteira, cobranças, pagamentos com separação de funções, eventos, casos e ecrãs.</summary>
public class PaineisCarteiraTests(PaineisCenario c) : IClassFixture<PaineisCenario>
{
    private static readonly JsonSerializerOptions Json = PaineisCenario.Json;

    // ---------- A1 ----------

    [Fact]
    public async Task Referencias_LegiveisEmTodasAsRespostas_EResolvemParaORecurso()
    {
        var seca = c.Demos[CenarioFluxo.Seca];
        Assert.Matches(@"^PROP-\d{4}-\d{4}$", seca.Proposta.Referencia);
        Assert.Matches(@"^AGP-\d{4}-\d{5}$", seca.Apolice.Referencia);
        Assert.Matches(@"^EVT-\d{3,}$", seca.Evento.Referencia);
        var gestor = c.Como("Gestor");
        var r = await PaineisCenario.JsonAsync(await gestor.GetAsync($"/api/v1/referencias/{seca.Apolice.Referencia}"));
        Assert.Equal("Apolice", r.GetProperty("tipo").GetString());
        Assert.Equal(seca.Apolice.Id, r.GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.NotFound, (await gestor.GetAsync("/api/v1/referencias/EVT-999999")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await gestor.GetAsync("/api/v1/referencias/XPTO-1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Como("Cliente").GetAsync($"/api/v1/referencias/{seca.Apolice.Referencia}")).StatusCode);
        // As pesquisas aceitam a referência.
        var lista = await PaineisCenario.JsonAsync(await gestor.GetAsync($"/api/v1/apolices?q={seca.Apolice.Referencia}"));
        Assert.Equal(1, lista.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Referencias_UnicasSobConcorrencia()
    {
        var gestor = c.Como("Gestor");
        var agricultorId = await c.AgricultorDeAsync(CenarioFluxo.Seca);
        var pedidos = Enumerable.Range(0, 20).Select(i => c.Como("Gestor").PostAsJsonAsync("/api/v1/casos",
            new { agricultorId, assunto = $"Corrida {i}", descricao = "Teste de concorrência das referências." }));
        var respostas = await Task.WhenAll(pedidos);
        var refs = new List<string>();
        foreach (var r in respostas) refs.Add((await PaineisCenario.JsonAsync(r, HttpStatusCode.Created)).GetProperty("referencia").GetString()!);
        Assert.Equal(20, refs.Distinct().Count());
        Assert.All(refs, x => Assert.Matches(@"^PR-\d{4,}$", x));
    }

    // ---------- A2 ----------

    [Fact]
    public async Task Painel_PerfisEFormato()
    {
        foreach (var p in new[] { "Cliente", "Inspector" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await c.Como(p).GetAsync("/api/v1/painel/resumo")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.Como(p).GetAsync("/api/v1/painel/distribuicao")).StatusCode);
        }
        var op = c.Como("Operador");
        var resumo = await op.GetAsync("/api/v1/painel/resumo?provincia=Huila&cultura=Milho&campanha=2026/2027");
        var corpo = await PaineisCenario.JsonAsync(resumo);
        Assert.Contains("private", resumo.Headers.CacheControl?.ToString() ?? "");
        Assert.Equal("AOA", corpo.GetProperty("premios").GetProperty("moeda").GetString());
        Assert.Equal("Huila", corpo.GetProperty("filtros").GetProperty("provincia").GetString());

        var evolucao = await PaineisCenario.JsonAsync(await op.GetAsync("/api/v1/painel/evolucao?meses=6"));
        Assert.Equal(6, evolucao.GetProperty("serie").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await op.GetAsync("/api/v1/painel/evolucao?meses=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await op.GetAsync("/api/v1/painel/evolucao?meses=25")).StatusCode);

        var dist = await PaineisCenario.JsonAsync(await op.GetAsync("/api/v1/painel/distribuicao"));
        Assert.Equal(3, dist.GetProperty("porProvincia").GetArrayLength()); // as 3 províncias do MVP, com zeros
        Assert.Contains(dist.GetProperty("porProvincia").EnumerateArray(), p => p.GetProperty("apolicesActivas").GetInt32() == 0);
    }

    private static bool EhCasoPreparado(string? nome) => nome?.StartsWith(Domain.Regras.MarcaDemo.AgricultorCaso, StringComparison.Ordinal) == true;

    /// <summary>Linhas de uma lista que contam nos totais: todas menos as dos casos preparados da demonstração.</summary>
    private static List<JsonElement> QueContam(JsonElement lista, Func<JsonElement, string?> nome) =>
        lista.GetProperty("itens").EnumerateArray().Where(i => !EhCasoPreparado(nome(i))).ToList();

    /// <summary>Os totais batem com as listas, sem os casos preparados da demonstração (continuam visíveis nas listas).</summary>
    [Fact]
    public async Task Painel_DepoisDasDemos_NaoVazio_ETotaisBatemComAsListas()
    {
        var g = c.Como("Gestor");
        await c.CasoAprovadoPeloOperadorAsync(); // antes de ler os totais
        var resumo = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/painel/resumo"));
        var activas = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/apolices?estado=Activa&tamanho=100"));
        Assert.True(activas.GetProperty("total").GetInt32() > 0);
        Assert.Equal(QueContam(activas, i => i.GetProperty("agricultor").GetProperty("nome").GetString()).Count, resumo.GetProperty("apolicesActivas").GetProperty("total").GetInt32());

        var agricultores = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/agricultores?pagina=1&tamanho=100"));
        Assert.Contains(agricultores.GetProperty("itens").EnumerateArray(), i => EhCasoPreparado(i.GetProperty("nome").GetString()));
        Assert.Equal(QueContam(agricultores, i => i.GetProperty("nome").GetString()).Count, resumo.GetProperty("agricultores").GetProperty("total").GetInt32());

        var recebidos = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/pagamentos?estado=Recebida&tamanho=100"));
        var somaRecebida = QueContam(recebidos, p => p.GetProperty("agricultor").GetProperty("nome").GetString()).Sum(p => p.GetProperty("valor").GetDecimal());
        Assert.Equal(somaRecebida, resumo.GetProperty("indemnizacoes").GetProperty("total").GetDecimal());
        Assert.True(recebidos.GetProperty("total").GetInt32() > 0); // a Seca foi paga e recebida: aparece na lista

        var casos = (await g.GetFromJsonAsync<List<CasoResumoResponse>>("/api/v1/casos", Json))!;
        var pendentes = casos.Count(x => !EhCasoPreparado(x.Agricultor.Nome) && x.Estado is EstadoCaso.Aberto or EstadoCaso.EmAnalise or EstadoCaso.AguardaInformacao);
        Assert.Equal(pendentes, resumo.GetProperty("pedidosPendentes").GetProperty("total").GetInt32());

        // Há pagamento por autorizar (aprovado pelo Operador) e caso por triar (Divergencia).
        var porAutorizar = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/pagamentos?estado=AAutorizar"));
        Assert.True(porAutorizar.GetProperty("total").GetInt32() > 0);
        var fila = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/fila-trabalho?tamanho=100"));
        var tipos = fila.GetProperty("itens").EnumerateArray().Select(i => i.GetProperty("tipo").GetString()).ToHashSet();
        Assert.Contains("Pagamento", tipos);
        Assert.Contains("Caso", tipos);
        var contagem = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/fila-trabalho/contagem"));
        Assert.Equal(fila.GetProperty("total").GetInt32(), contagem.GetProperty("total").GetInt32());

        // A divergência criou uma missão com passos para o Inspector.
        var inicio = await PaineisCenario.JsonAsync(await c.ComToken(c.InspectorToken).GetAsync("/api/v1/ecras/inspector-inicio"));
        Assert.True(inicio.GetProperty("missoesAtribuidas").GetInt32() >= 1);
        var missaoId = inicio.GetProperty("atribuidas")[0].GetProperty("id").GetGuid();
        var missao = (await c.ComToken(c.InspectorToken).GetFromJsonAsync<MissaoResponse>($"/api/v1/missoes/{missaoId}", Json))!;
        Assert.Equal(6, missao.Passos.Count);
        Assert.NotNull(missao.CasoId);
        Assert.Matches(@"^MS-\d{3,}$", missao.Referencia);
    }

    // ---------- A3, A4, A5 ----------

    [Fact]
    public async Task Fila_FiltrosEPaginacao_ESoStaff()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Como("Cliente").GetAsync("/api/v1/fila-trabalho")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.ComToken(c.InspectorToken).GetAsync("/api/v1/fila-trabalho")).StatusCode);
        var g = c.Como("Operador");
        var so = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/fila-trabalho?tipo=Pagamento&tamanho=1"));
        Assert.Equal(1, so.GetProperty("tamanho").GetInt32());
        Assert.All(so.GetProperty("itens").EnumerateArray(), i => Assert.Equal("Pagamento", i.GetProperty("tipo").GetString()));
        var grande = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/fila-trabalho?tamanho=5000"));
        Assert.Equal(100, grande.GetProperty("tamanho").GetInt32()); // tamanho máximo
    }

    [Fact]
    public async Task Agricultores_ListaMascarada_FichaCompleta_ArrayAntigoMantido()
    {
        var g = c.Como("Gestor");
        var antigo = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/agricultores"));
        Assert.Equal(JsonValueKind.Array, antigo.ValueKind); // compatível
        var pagina = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/agricultores?q=Fluxo%20Seca"));
        var item = pagina.GetProperty("itens")[0];
        var telefone = item.GetProperty("contacto").GetString()!;
        Assert.DoesNotContain("923000101", telefone); // mascarado
        Assert.False(item.TryGetProperty("nif", out _));
        Assert.Equal("Activo", item.GetProperty("estado").GetString());

        var id = item.GetProperty("id").GetGuid();
        var ficha = await PaineisCenario.JsonAsync(await g.GetAsync($"/api/v1/agricultores/{id}"));
        Assert.True(ficha.GetProperty("fazendas").GetArrayLength() > 0);
        Assert.True(ficha.GetProperty("apolices").GetArrayLength() > 0);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Como("Cliente").GetAsync($"/api/v1/agricultores/{id}")).StatusCode);
    }

    [Fact]
    public async Task PropostasEApolices_EstadoCoberturaEEtapas_EClienteSoAsSuas()
    {
        var seca = c.Demos[CenarioFluxo.Seca];
        var g = c.Como("Gestor");
        var apolices = await PaineisCenario.JsonAsync(await g.GetAsync($"/api/v1/apolices?q={seca.Apolice.Referencia}"));
        var a = apolices.GetProperty("itens")[0];
        Assert.Contains(a.GetProperty("estadoCobertura").GetString(), new[] { "Activa", "AguardaInicio", "Expirada" });
        Assert.True(a.GetProperty("etapas").GetArrayLength() > 0);

        var agricultorId = await c.AgricultorDeAsync(CenarioFluxo.Seca);
        var dono = await PaineisCenario.JsonAsync(await c.Como("Cliente", agricultorId: agricultorId).GetAsync("/api/v1/propostas?pagina=1"));
        Assert.All(dono.GetProperty("itens").EnumerateArray(), p => Assert.Equal(agricultorId, p.GetProperty("agricultor").GetProperty("id").GetGuid()));
        Assert.True(dono.GetProperty("total").GetInt32() >= 1);
        var alheio = await PaineisCenario.JsonAsync(await c.Como("Cliente").GetAsync("/api/v1/propostas?pagina=1"));
        Assert.Equal(0, alheio.GetProperty("total").GetInt32());
    }

    // ---------- A6 ----------

    [Fact]
    public async Task Cobrancas_PagamentoDaProposta_EAlheiaDa404()
    {
        var seca = c.Demos[CenarioFluxo.Seca];
        var g = c.Como("Gestor");
        var pag = await PaineisCenario.JsonAsync(await g.GetAsync($"/api/v1/propostas/{seca.Proposta.Id}/pagamento"));
        Assert.Matches(@"^\d{9}$", pag.GetProperty("referenciaPagamento").GetString());
        Assert.Equal("Paga", pag.GetProperty("estado").GetString());
        Assert.Equal(2, pag.GetProperty("metodosDisponiveis").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await c.Como("Cliente").GetAsync($"/api/v1/propostas/{seca.Proposta.Id}/pagamento")).StatusCode);
        var cobrancas = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/cobrancas?estado=Paga"));
        Assert.True(cobrancas.GetProperty("total").GetInt32() >= 4);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Como("Cliente").GetAsync("/api/v1/cobrancas")).StatusCode);
    }

    // ---------- A7 ----------

    [Fact]
    public async Task Pagamentos_SeparacaoDeFuncoes_QuemCriouNaoAutoriza_OutroGestorSim()
    {
        // A aprovação automática sai em nome do Sistema; um caso decidido pelo Operador espera pela autorização de um Gestor.
        var evento = await c.CasoAprovadoPeloOperadorAsync();
        var ana = c.Como("Gestor", "Ana Gestora");
        var lista = await PaineisCenario.JsonAsync(await ana.GetAsync($"/api/v1/pagamentos?estado=AAutorizar&q={evento.Referencia}"));
        var pagamentoId = lista.GetProperty("itens")[0].GetProperty("id").GetGuid();
        Assert.NotEqual(JsonValueKind.Null, lista.GetProperty("itens")[0].GetProperty("prazo").ValueKind);
        using (var s0 = c.Factory.Services.CreateScope())
        {
            // Um pagamento criado pela própria Ana (como os de antes da aprovação automática).
            var db0 = s0.ServiceProvider.GetRequiredService<AppDbContext>();
            var p = await db0.PagamentosIndemnizacao.SingleAsync(x => x.Id == pagamentoId);
            (p.CriadoPor, p.CriadoPorSub) = ("Ana Gestora", "demo:Gestor|Ana Gestora");
            foreach (var agricultor in db0.Agricultores.Where(x => x.ContaValidadaEm == null)) agricultor.ContaValidadaEm = DateTime.UtcNow; // sem conta a ordem não sai
            await db0.SaveChangesAsync();
        }
        var detalhe = await PaineisCenario.JsonAsync(await ana.GetAsync($"/api/v1/pagamentos/{pagamentoId}"));
        Assert.Equal("Olga", detalhe.GetProperty("decididoPor").GetString());
        Assert.True(detalhe.GetProperty("separacaoFuncoesActiva").GetBoolean());
        Assert.Equal(4, detalhe.GetProperty("etapas").GetArrayLength());

        var negado = await ana.PostAsync($"/api/v1/pagamentos/{pagamentoId}/autorizar", null);
        Assert.Equal(HttpStatusCode.Forbidden, negado.StatusCode);
        Assert.Equal("SEPARACAO_DE_FUNCOES", await PaineisCenario.CodigoAsync(negado));
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Como("Operador", "Olga").PostAsync($"/api/v1/pagamentos/{pagamentoId}/autorizar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Como("Cliente").PostAsync($"/api/v1/pagamentos/{pagamentoId}/autorizar", null)).StatusCode);

        var bruno = c.Como("Gestor", "Bruno Gestor");
        var ok = await PaineisCenario.JsonAsync(await bruno.PostAsync($"/api/v1/pagamentos/{pagamentoId}/autorizar", null));
        Assert.Equal("Enviada", ok.GetProperty("estado").GetString());
        Assert.Equal("Bruno Gestor", ok.GetProperty("autorizadoPor").GetString());
        var outraVez = await bruno.PostAsync($"/api/v1/pagamentos/{pagamentoId}/autorizar", null);
        Assert.Equal(HttpStatusCode.Conflict, outraVez.StatusCode);

        using var scope = c.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await db.RegistosAuditoria.AnyAsync(r => r.Accao == AccoesAuditoria.SeparacaoFuncoesRecusada && r.EntidadeId == pagamentoId));
        Assert.True(await db.RegistosAuditoria.AnyAsync(r => r.Accao == AccoesAuditoria.AutorizarPagamentoIndemnizacao && r.EntidadeId == pagamentoId));
    }

    [Fact]
    public async Task Pagamentos_Rejeitar_PedeMotivo_EAlheioDa404()
    {
        var g = c.Como("Gestor", "Gestor Rejeita");
        var falha = await c.CasoAprovadoPeloOperadorAsync();
        var porAutorizar = await PaineisCenario.JsonAsync(await g.GetAsync($"/api/v1/pagamentos?estado=AAutorizar&q={falha.Referencia}"));
        var id = porAutorizar.GetProperty("itens")[0].GetProperty("id").GetGuid();
        var curto = await g.PostAsJsonAsync($"/api/v1/pagamentos/{id}/rejeitar", new { motivo = "não" });
        Assert.Equal(HttpStatusCode.BadRequest, curto.StatusCode);
        Assert.Equal("MOTIVO_OBRIGATORIO", await PaineisCenario.CodigoAsync(curto));
        var ok = await PaineisCenario.JsonAsync(await g.PostAsJsonAsync($"/api/v1/pagamentos/{id}/rejeitar", new { motivo = "Dados da fonte em falta; repetir depois." }));
        Assert.Equal("Rejeitada", ok.GetProperty("estado").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await g.GetAsync($"/api/v1/pagamentos/{Guid.NewGuid()}")).StatusCode);
    }

    // ---------- A8 ----------

    [Fact]
    public async Task Eventos_FiltrosPaginados_EArrayAntigoMantido()
    {
        var g = c.Como("Operador");
        var antigo = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/eventos/sinistros"));
        Assert.Equal(JsonValueKind.Array, antigo.ValueKind);
        var huila = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/eventos/sinistros?provincia=Huila&pagina=1&tamanho=2"));
        Assert.True(huila.GetProperty("total").GetInt32() >= 4);
        Assert.Equal(2, huila.GetProperty("itens").GetArrayLength());
        var div = await PaineisCenario.JsonAsync(await g.GetAsync("/api/v1/eventos/sinistros?consenso=Divergente"));
        Assert.All(div.GetProperty("itens").EnumerateArray(), e => Assert.Equal("Divergente", e.GetProperty("consenso").GetString()));
        Assert.True(div.GetProperty("total").GetInt32() >= 1);
    }

    // ---------- A9 ----------

    [Fact]
    public async Task Casos_Rascunho_Submeter_Triagem_AtribuirMissao_EEtapas()
    {
        var seca = c.Demos[CenarioFluxo.Seca];
        var g = c.Como("Gestor");
        var apolice = seca.Apolice;
        var agricultorId = await c.AgricultorDeAsync(CenarioFluxo.Seca);
        var cliente = c.Como("Cliente", "Agricultor Seca", agricultorId);

        var criado = await PaineisCenario.JsonAsync(await cliente.PostAsJsonAsync("/api/v1/casos",
            new { agricultorId, apoliceId = apolice.Id, rascunho = true, assuntoCodigo = "Seca" }), HttpStatusCode.Created);
        var id = criado.GetProperty("id").GetGuid();
        Assert.Equal("Rascunho", criado.GetProperty("estado").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await g.GetAsync($"/api/v1/casos/{id}")).StatusCode); // o staff não vê rascunhos
        Assert.DoesNotContain((await g.GetFromJsonAsync<List<CasoResumoResponse>>("/api/v1/casos", Json))!, x => x.Id == id);
        Assert.Equal(HttpStatusCode.NotFound, (await c.Como("Cliente").PutAsJsonAsync($"/api/v1/casos/{id}", new { descricao = "x" })).StatusCode);

        var incompleto = await cliente.PostAsync($"/api/v1/casos/{id}/submeter", null);
        Assert.Equal(HttpStatusCode.BadRequest, incompleto.StatusCode);
        await PaineisCenario.JsonAsync(await cliente.PutAsJsonAsync($"/api/v1/casos/{id}", new { descricao = "O milho secou depois de três semanas sem chuva." }));
        var submetido = await PaineisCenario.JsonAsync(await cliente.PostAsync($"/api/v1/casos/{id}/submeter", null));
        Assert.Equal("Aberto", submetido.GetProperty("estado").GetString());
        Assert.Equal(JsonValueKind.String, submetido.GetProperty("prazoResposta").ValueKind);
        Assert.Equal(4, submetido.GetProperty("etapas").GetArrayLength());
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PutAsJsonAsync($"/api/v1/casos/{id}", new { descricao = "outra" })).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync($"/api/v1/casos/{id}/triagem", new { classificacao = "Seca" })).StatusCode);
        var triado = await PaineisCenario.JsonAsync(await g.PostAsJsonAsync($"/api/v1/casos/{id}/triagem", new { classificacao = "Seca na fase de floração", prioridade = "Alta" }));
        Assert.Equal("EmAnalise", triado.GetProperty("estado").GetString());
        Assert.Equal("Concluida", triado.GetProperty("etapas")[1].GetProperty("estado").GetString());

        var hoje = DateOnly.FromDateTime(DateTime.UtcNow);
        var missao = await PaineisCenario.JsonAsync(await g.PostAsJsonAsync($"/api/v1/casos/{id}/atribuir-missao",
            new { inspectorId = c.InspectorId, objectivo = "Verificar a extensão da seca na parcela.", prazo = hoje.AddDays(5) }));
        Assert.Equal(id, missao.GetProperty("casoId").GetGuid());
        var depois = await PaineisCenario.JsonAsync(await cliente.GetAsync($"/api/v1/casos/{id}"));
        Assert.Equal(missao.GetProperty("id").GetGuid(), depois.GetProperty("missaoId").GetGuid());
        Assert.False(string.IsNullOrEmpty(depois.GetProperty("etapas")[2].GetProperty("textoCliente").GetString()));
    }

    // ---------- A10, A11 ----------

    [Fact]
    public async Task Clima_FontePrincipalNuncaChirps_EApoliceAlheia404()
    {
        var seca = c.Demos[CenarioFluxo.Seca];
        var g = c.Como("Gestor");
        var clima = await PaineisCenario.JsonAsync(await g.GetAsync($"/api/v1/apolices/{seca.Apolice.Id}/clima?dias=30"));
        Assert.Equal(30, clima.GetProperty("serie").GetArrayLength());
        if (clima.GetProperty("fonte").ValueKind == JsonValueKind.Object)
        {
            Assert.DoesNotContain("CHIRPS", clima.GetProperty("fonte").GetProperty("codigo").GetString()!);
            Assert.Equal("Principal", clima.GetProperty("fonte").GetProperty("papel").GetString());
        }
        Assert.Equal(HttpStatusCode.NotFound, (await c.Como("Cliente").GetAsync($"/api/v1/apolices/{seca.Apolice.Id}/clima")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await g.GetAsync($"/api/v1/apolices/{seca.Apolice.Id}/clima?dias=0")).StatusCode);
    }

    [Fact]
    public async Task InicioAgricultor_EInspectorInicio()
    {
        var seca = c.Demos[CenarioFluxo.Seca];
        var agricultorId = await c.AgricultorDeAsync(CenarioFluxo.Seca);
        var inicio = await PaineisCenario.JsonAsync(await c.Como("Cliente", agricultorId: agricultorId).GetAsync("/api/v1/ecras/inicio-agricultor"));
        Assert.StartsWith("Bo", inicio.GetProperty("saudacao").GetString());
        Assert.Equal(seca.Apolice.Id, inicio.GetProperty("apolice").GetProperty("id").GetGuid());
        Assert.Equal(30, inicio.GetProperty("serie").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Como("Gestor").GetAsync("/api/v1/ecras/inicio-agricultor")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.ComToken(c.InspectorToken).GetAsync("/api/v1/ecras/inicio-agricultor")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await c.Como("Cliente").GetAsync("/api/v1/ecras/inspector-inicio")).StatusCode);
        var staff = await PaineisCenario.JsonAsync(await c.Como("Gestor").GetAsync($"/api/v1/ecras/inspector-inicio?inspectorId={c.InspectorId}"));
        Assert.True(staff.GetProperty("missoesAtribuidas").GetInt32() >= 1);
    }

    [Fact]
    public async Task DadosEstado_CamposNovos()
    {
        var estado = await PaineisCenario.JsonAsync(await c.Como("Operador").GetAsync("/api/v1/dados/estado"));
        Assert.True(estado.GetProperty("fontesActivas").GetProperty("total").GetInt32() > 0);
        Assert.Equal(3, estado.GetProperty("qualidadePorProvincia").GetArrayLength());
        Assert.Equal(80m, estado.GetProperty("limiarQualidadeMinimoPct").GetDecimal());
    }
}
