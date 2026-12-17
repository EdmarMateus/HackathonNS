using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Bloco B: visita, preparação, check-in, evidências, relatório com versões, contacto autorizado, idempotência e anexos de casos.</summary>
public class CampoMissaoTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = PaineisCenario.Json;
    private readonly ApiFactory _factory = new();
    private Guid _agricultor, _parcela, _inspA, _inspB;
    private readonly Dictionary<Guid, string> _tokens = [];
    private const double LatFazenda = -14.9, LonFazenda = 13.5;
    private const string Telefone = "923456789";

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        var gestor = Como("Gestor");
        var ag = await gestor.PostAsJsonAsync("/api/v1/agricultores",
            new { nome = "Rosa Campo", email = "rosa@exemplo.ao", nif = "009000002LA009", telefone = Telefone });
        _agricultor = (await ag.Content.ReadFromJsonAsync<AgricultorResponse>(Json))!.Id;
        var f = await gestor.PostAsJsonAsync("/api/v1/fazendas", new
        {
            agricultorId = _agricultor, nome = "Fazenda Tchivinguiro", areaHectares = 20m,
            localizacao = new { provincia = "Huila", municipio = "Lubango", latitude = LatFazenda, longitude = LonFazenda, origem = "Gps" }
        });
        var fazenda = (await f.Content.ReadFromJsonAsync<FazendaResponse>(Json))!.Id;
        var p = await gestor.PostAsJsonAsync("/api/v1/parcelas", new { fazendaId = fazenda, nome = "Talhão Norte", cultura = "Milho", areaHectares = 5m });
        _parcela = (await p.Content.ReadFromJsonAsync<ParcelaResponse>(Json))!.Id;
        _inspA = await InspectorAsync("campo.a@nossa.ao");
        _inspB = await InspectorAsync("campo.b@nossa.ao");
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Como(string perfil, Guid? agricultorId = null, string? nome = null)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (nome is not null) http.DefaultRequestHeaders.Add("X-Demo-Utilizador", nome);
        if (perfil == "Cliente") http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", (agricultorId ?? Guid.NewGuid()).ToString());
        return http;
    }

    private HttpClient Inspector(Guid id)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tokens[id]);
        return http;
    }

    private async Task<Guid> InspectorAsync(string email)
    {
        var r = await Como("Gestor").PostAsJsonAsync("/api/v1/utilizadores",
            new { email, nomeCompleto = "Inspector " + email, perfil = "Inspector", palavraPasse = PaineisCenario.Senha });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await r.Content.ReadFromJsonAsync<UtilizadorResponse>(Json))!.Id;
        var entrar = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/entrar", new { email, palavraPasse = PaineisCenario.Senha });
        _tokens[id] = (await entrar.Content.ReadFromJsonAsync<SessaoResponse>(Json))!.AccessToken;
        return id;
    }

    private async Task<MissaoResponse> MissaoAsync(Guid? inspector = null)
    {
        var r = await Como("Operador").PostAsJsonAsync("/api/v1/missoes", new
        {
            tipo = "VistoriaDeParcela", parcelaId = _parcela, inspectorId = inspector ?? _inspA,
            dataLimite = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(20), instrucoes = "Ver o milho."
        });
        Assert.True(r.StatusCode == HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<MissaoResponse>(Json))!;
    }

    private static byte[] Jpeg(int tamanho = 2000, byte semente = 1)
    {
        var b = new byte[tamanho];
        new Random(semente).NextBytes(b);
        b[0] = 0xFF; b[1] = 0xD8; b[2] = 0xFF; b[3] = 0xE0;
        return b;
    }

    private static byte[] Png() => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 1, 2, 3, 4];

    private static MultipartFormDataContent Form(byte[] bytes, string nome, string tipo = "image/jpeg", string? legenda = null)
    {
        var form = new MultipartFormDataContent();
        var ficheiro = new ByteArrayContent(bytes);
        ficheiro.Headers.ContentType = new MediaTypeHeaderValue(tipo);
        form.Add(ficheiro, "ficheiro", nome);
        if (legenda is not null) form.Add(new StringContent(legenda), "legenda");
        form.Add(new StringContent("-14.9001"), "latitude");
        form.Add(new StringContent("13.5001"), "longitude");
        return form;
    }

    private async Task<int> AuditoriaAsync(string accao, Guid entidade)
    {
        using var scope = _factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().RegistosAuditoria.CountAsync(r => r.Accao == accao && r.EntidadeId == entidade);
    }

    // ---------- B1 ----------

    [Fact]
    public async Task Visita_ProporResponderReagendar_EIsolamento()
    {
        var m = await MissaoAsync();
        Assert.Matches(@"^MS-\d{3,}$", m.Referencia);
        Assert.Equal(6, m.Passos.Count);
        Assert.Equal(EstadoPasso.EmCurso, m.Passos[0].Estado);
        var data = DateTime.UtcNow.AddDays(3);

        Assert.Equal(HttpStatusCode.NotFound, (await Inspector(_inspB).PostAsJsonAsync($"/api/v1/missoes/{m.Id}/proposta-visita", new { data })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Inspector(_inspA).PostAsJsonAsync($"/api/v1/missoes/{m.Id}/proposta-visita", new { data = DateTime.UtcNow.AddDays(-1) })).StatusCode);
        var proposta = await PaineisCenario.JsonAsync(await Inspector(_inspA).PostAsJsonAsync($"/api/v1/missoes/{m.Id}/proposta-visita", new { data, motivo = "Ver os danos." }));
        Assert.Equal("Proposta", proposta.GetProperty("estadoVisita").GetString());

        // Outro agricultor: 404. O dono pede outra data; o Inspector aceita-a reenviando-a.
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Cliente").PostAsJsonAsync($"/api/v1/missoes/{m.Id}/visita/responder", new { aceitar = true })).StatusCode);
        var dono = Como("Cliente", _agricultor);
        var nova = DateTime.UtcNow.AddDays(5);
        var reag = await PaineisCenario.JsonAsync(await dono.PostAsJsonAsync($"/api/v1/missoes/{m.Id}/visita/responder", new { aceitar = false, novaData = nova }));
        Assert.Equal("Reagendada", reag.GetProperty("estadoVisita").GetString());
        Assert.False(reag.TryGetProperty("relatorio", out var rel) && rel.ValueKind == JsonValueKind.String); // o agricultor só vê a visita
        var dataPedida = reag.GetProperty("dataProposta").GetDateTime();
        var confirmada = await PaineisCenario.JsonAsync(await Inspector(_inspA).PostAsJsonAsync($"/api/v1/missoes/{m.Id}/proposta-visita", new { data = dataPedida }));
        Assert.Equal("Confirmada", confirmada.GetProperty("estadoVisita").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await dono.PostAsJsonAsync($"/api/v1/missoes/{m.Id}/visita/responder", new { aceitar = true })).StatusCode);

        // O agricultor recebeu a notificação da visita.
        var notificacoes = await PaineisCenario.JsonAsync(await dono.GetAsync($"/api/v1/notificacoes?agricultorId={_agricultor}"));
        Assert.Contains(notificacoes.EnumerateArray(), n => n.GetProperty("tipo").GetString() == "Visita");
    }

    // ---------- B2 ----------

    [Fact]
    public async Task Preparacao_CheckIn_DistanciaEForaDoRaio()
    {
        var m = await MissaoAsync();
        var insp = Inspector(_inspA);
        await PaineisCenario.JsonAsync(await insp.PostAsJsonAsync($"/api/v1/missoes/{m.Id}/preparacao", new { checklist = new[] { "GPS", "Câmara" }, notas = "Levar botas." }));
        Assert.Equal(HttpStatusCode.BadRequest, (await insp.PostAsJsonAsync($"/api/v1/missoes/{m.Id}/check-in", new { latitude = 200, longitude = 0 })).StatusCode);

        var perto = await PaineisCenario.JsonAsync(await insp.PostAsJsonAsync($"/api/v1/missoes/{m.Id}/check-in", new { latitude = LatFazenda + 0.001, longitude = LonFazenda, precisaoM = 8 }));
        Assert.False(perto.GetProperty("foraDoRaio").GetBoolean());
        Assert.InRange(perto.GetProperty("distanciaM").GetDouble(), 100, 120); // ~111 m
        Assert.Equal(500, perto.GetProperty("raioM").GetInt32());

        var longe = await PaineisCenario.JsonAsync(await insp.PostAsJsonAsync($"/api/v1/missoes/{m.Id}/check-in", new { latitude = LatFazenda + 0.05, longitude = LonFazenda }));
        Assert.True(longe.GetProperty("foraDoRaio").GetBoolean());
        Assert.Contains("raio", longe.GetProperty("aviso").GetString());

        var vista = (await insp.GetFromJsonAsync<MissaoResponse>($"/api/v1/missoes/{m.Id}", Json))!;
        Assert.Equal(EstadoMissao.EmCurso, vista.Estado); // o check-in inicia a missão
        Assert.Equal(EstadoPasso.Concluido, vista.Passos.Single(p => p.Passo == PassoMissao.PreparacaoVisita).Estado);
        Assert.Equal(EstadoPasso.Concluido, vista.Passos.Single(p => p.Passo == PassoMissao.VisitaCampo).Estado);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Gestor").PostAsJsonAsync($"/api/v1/missoes/{m.Id}/check-in", new { latitude = 0, longitude = 0 })).StatusCode);
    }

    // ---------- B3 ----------

    [Fact]
    public async Task Evidencias_TipoPelosBytes_Limites_Duplicado_Conteudo_Remover()
    {
        var m = await MissaoAsync();
        var insp = Inspector(_inspA);
        var url = $"/api/v1/missoes/{m.Id}/evidencias";

        var svg = await insp.PostAsync(url, Form(Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg'><script>alert(1)</script></svg>"), "foto.jpg"));
        Assert.Equal(HttpStatusCode.BadRequest, svg.StatusCode);
        Assert.Equal("TIPO_FICHEIRO_INVALIDO", await PaineisCenario.CodigoAsync(svg));
        var grande = await insp.PostAsync(url, Form(Jpeg(2 * 1024 * 1024 + 1), "grande.jpg"));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, grande.StatusCode);

        var primeira = await PaineisCenario.JsonAsync(await insp.PostAsync(url, Form(Jpeg(semente: 1), "<b>talhão</b>.png", legenda: "Milho seco")), HttpStatusCode.Created);
        Assert.Equal("image/jpeg", primeira.GetProperty("tipoConteudo").GetString()); // pelo conteúdo, não pela extensão
        Assert.EndsWith(".jpg", primeira.GetProperty("nomeFicheiro").GetString());
        Assert.DoesNotContain("<", primeira.GetProperty("nomeFicheiro").GetString());
        var repetida = await PaineisCenario.JsonAsync(await insp.PostAsync(url, Form(Jpeg(semente: 1), "outra.jpg")));
        Assert.True(repetida.GetProperty("duplicado").GetBoolean());
        Assert.Equal(primeira.GetProperty("id").GetGuid(), repetida.GetProperty("id").GetGuid());

        for (byte i = 2; i <= 6; i++)
            await PaineisCenario.JsonAsync(await insp.PostAsync(url, Form(Jpeg(semente: i), $"f{i}.jpg")), HttpStatusCode.Created);
        var setima = await insp.PostAsync(url, Form(Jpeg(semente: 7), "f7.jpg"));
        Assert.Equal(HttpStatusCode.Conflict, setima.StatusCode);
        Assert.Equal("LIMITE_ANEXOS", await PaineisCenario.CodigoAsync(setima));

        var id = primeira.GetProperty("id").GetGuid();
        var conteudo = await Como("Gestor").GetAsync($"{url}/{id}/conteudo");
        Assert.Equal(HttpStatusCode.OK, conteudo.StatusCode);
        Assert.Equal("image/jpeg", conteudo.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", conteudo.Headers.GetValues("X-Content-Type-Options").First());
        Assert.Equal(Jpeg(semente: 1), await conteudo.Content.ReadAsByteArrayAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await Inspector(_inspB).GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Inspector(_inspB).DeleteAsync($"{url}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente", _agricultor).GetAsync(url)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await insp.DeleteAsync($"{url}/{id}")).StatusCode);
        Assert.Equal(5, (await PaineisCenario.JsonAsync(await insp.GetAsync(url))).GetArrayLength());
        Assert.Equal(1, await AuditoriaAsync(AccoesAuditoria.RemoverAnexo, id));
        Assert.Equal(5, (await insp.GetFromJsonAsync<MissaoResponse>($"/api/v1/missoes/{m.Id}", Json))!.Evidencias);
    }

    // ---------- B4 ----------

    [Fact]
    public async Task Relatorio_Versoes_Complemento_Aprovacao_EEvidenciasFechadas()
    {
        var m = await MissaoAsync();
        var insp = Inspector(_inspA);
        var baseUrl = $"/api/v1/missoes/{m.Id}/relatorio";
        await PaineisCenario.JsonAsync(await insp.PostAsync($"/api/v1/missoes/{m.Id}/evidencias", Form(Png(), "a.png")), HttpStatusCode.Created);

        await PaineisCenario.JsonAsync(await insp.PutAsJsonAsync(baseUrl, new { causaProvavel = "Seca" }));
        var incompleto = await insp.PostAsync($"{baseUrl}/enviar", null);
        Assert.Equal(HttpStatusCode.BadRequest, incompleto.StatusCode);
        Assert.Equal("RELATORIO_INCOMPLETO", await PaineisCenario.CodigoAsync(incompleto));
        Assert.Equal(HttpStatusCode.BadRequest, (await insp.PutAsJsonAsync(baseUrl, new { extensaoDanosPct = 140 })).StatusCode);

        await PaineisCenario.JsonAsync(await insp.PutAsJsonAsync(baseUrl, new
        {
            faseCultura = "Floração", extensaoDanosPct = 60m, causaProvavel = "Seca prolongada",
            observacoes = "Plantas murchas em 60 % do talhão; espigas sem grão.", recomendacao = "Indemnizar"
        }));
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Gestor").PutAsJsonAsync(baseUrl, new { causaProvavel = "x" })).StatusCode);
        var v1 = await PaineisCenario.JsonAsync(await insp.PostAsync($"{baseUrl}/enviar", null));
        Assert.Equal("Enviado", v1.GetProperty("estado").GetString());
        Assert.Equal(1, v1.GetProperty("versoes").GetArrayLength());
        Assert.Equal(EstadoMissao.Concluida, (await insp.GetFromJsonAsync<MissaoResponse>($"/api/v1/missoes/{m.Id}", Json))!.Estado);
        Assert.Equal(HttpStatusCode.Conflict, (await insp.PutAsJsonAsync(baseUrl, new { causaProvavel = "outra" })).StatusCode);
        var fechada = await insp.PostAsync($"/api/v1/missoes/{m.Id}/evidencias", Form(Jpeg(semente: 9), "tarde.jpg"));
        Assert.Equal(HttpStatusCode.Conflict, fechada.StatusCode);

        // Revisão: Inspector não revê; o Gestor pede complemento; o Inspector responde com v2; o Gestor aprova.
        Assert.Equal(HttpStatusCode.Forbidden, (await insp.PostAsJsonAsync($"{baseUrl}/revisao", new { decisao = "Aprovar" })).StatusCode);
        var gestor = Como("Gestor", nome: "Gestora Revisora");
        Assert.Equal(HttpStatusCode.BadRequest, (await gestor.PostAsJsonAsync($"{baseUrl}/revisao", new { decisao = "PedirComplemento" })).StatusCode);
        var pedido = await PaineisCenario.JsonAsync(await gestor.PostAsJsonAsync($"{baseUrl}/revisao", new { decisao = "PedirComplemento", texto = "Falta a área afectada em hectares." }));
        Assert.Equal("ComplementoPedido", pedido.GetProperty("estado").GetString());
        await PaineisCenario.JsonAsync(await insp.PutAsJsonAsync(baseUrl, new
        {
            faseCultura = "Floração", extensaoDanosPct = 60m, causaProvavel = "Seca prolongada",
            observacoes = "Plantas murchas em 60 % do talhão (3 ha de 5 ha); espigas sem grão.", recomendacao = "Indemnizar"
        }));
        var v2 = await PaineisCenario.JsonAsync(await insp.PostAsync($"{baseUrl}/enviar", null));
        Assert.Equal(2, v2.GetProperty("versoes").GetArrayLength());
        Assert.Equal(2, v2.GetProperty("complementos")[0].GetProperty("versaoResposta").GetInt32());
        var aprovado = await PaineisCenario.JsonAsync(await gestor.PostAsJsonAsync($"{baseUrl}/revisao", new { decisao = "Aprovar" }));
        Assert.Equal("Aprovado", aprovado.GetProperty("estado").GetString());
        Assert.Equal("Gestora Revisora", aprovado.GetProperty("aprovadoPor").GetString());
        Assert.Equal(JsonValueKind.Null, aprovado.GetProperty("rascunho").ValueKind); // o staff não vê o rascunho

        Assert.Equal(2, (await PaineisCenario.JsonAsync(await gestor.GetAsync($"{baseUrl}/versoes"))).GetArrayLength());
        Assert.Equal(2, (await PaineisCenario.JsonAsync(await gestor.GetAsync($"/api/v1/missoes/{m.Id}/complementos"))).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await Inspector(_inspB).GetAsync(baseUrl)).StatusCode);
        var passos = (await insp.GetFromJsonAsync<MissaoResponse>($"/api/v1/missoes/{m.Id}", Json))!.Passos;
        Assert.All(passos, p => Assert.Equal(EstadoPasso.Concluido, p.Estado));
    }

    // ---------- B6 ----------

    [Fact]
    public async Task Contacto_SoAoInspectorDaMissaoActiva_Auditado_ENuncaNasListas()
    {
        var m = await MissaoAsync();
        var insp = Inspector(_inspA);
        var json = await (await insp.GetAsync($"/api/v1/missoes/{m.Id}")).Content.ReadAsStringAsync();
        Assert.DoesNotContain(Telefone, json);
        Assert.DoesNotContain(Telefone, await (await Como("Gestor").GetAsync("/api/v1/agricultores?pagina=1")).Content.ReadAsStringAsync());

        var contacto = await PaineisCenario.JsonAsync(await insp.GetAsync($"/api/v1/missoes/{m.Id}/contacto"));
        Assert.Equal(Telefone, contacto.GetProperty("telefone").GetString());
        Assert.False(contacto.TryGetProperty("nif", out _));
        Assert.Equal(1, await AuditoriaAsync(AccoesAuditoria.RevelarContacto, _agricultor));
        Assert.Equal(HttpStatusCode.NotFound, (await Inspector(_inspB).GetAsync($"/api/v1/missoes/{m.Id}/contacto")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Gestor").GetAsync($"/api/v1/missoes/{m.Id}/contacto")).StatusCode);

        await PaineisCenario.JsonAsync(await Como("Operador").PostAsJsonAsync($"/api/v1/missoes/{m.Id}/cancelar", new { motivo = "Já não é preciso." }));
        var depois = await insp.GetAsync($"/api/v1/missoes/{m.Id}/contacto");
        Assert.Equal(HttpStatusCode.Forbidden, depois.StatusCode);
        Assert.Equal("CONTACTO_INDISPONIVEL", await PaineisCenario.CodigoAsync(depois));
    }

    // ---------- B5 ----------

    [Fact]
    public async Task Idempotencia_Repeticao_Conflito_EDuasChamadasConcorrentes()
    {
        var m = await MissaoAsync();
        var url = $"/api/v1/missoes/{m.Id}/relatorio";
        HttpRequestMessage Pedido(string chave, object corpo, HttpMethod metodo, string destino)
        {
            var req = new HttpRequestMessage(metodo, destino) { Content = JsonContent.Create(corpo) };
            req.Headers.Add("Idempotency-Key", chave);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _tokens[_inspA]);
            return req;
        }
        var http = _factory.CreateClient();
        var corpo = new { causaProvavel = "Seca", observacoes = "Primeira versão do rascunho." };
        var r1 = await http.SendAsync(Pedido("rel-0001-abcdef", corpo, HttpMethod.Put, url));
        var r2 = await http.SendAsync(Pedido("rel-0001-abcdef", corpo, HttpMethod.Put, url));
        Assert.Equal(HttpStatusCode.OK, r2.StatusCode);
        Assert.Equal("true", r2.Headers.GetValues("Idempotent-Replay").First());
        Assert.Equal(await r1.Content.ReadAsStringAsync(), await r2.Content.ReadAsStringAsync());
        var outro = await http.SendAsync(Pedido("rel-0001-abcdef", new { causaProvavel = "Pragas" }, HttpMethod.Put, url));
        Assert.Equal(HttpStatusCode.Conflict, outro.StatusCode);
        Assert.Equal("IDEMPOTENCY_CONFLICT", await PaineisCenario.CodigoAsync(outro));
        Assert.Equal(HttpStatusCode.BadRequest, (await http.SendAsync(Pedido("curta", corpo, HttpMethod.Put, url))).StatusCode);

        // Duas chamadas iguais ao mesmo tempo: um só check-in registado.
        var checkin = new { latitude = LatFazenda, longitude = LonFazenda };
        var concorrentes = await Task.WhenAll(
            http.SendAsync(Pedido("chk-0001-abcdef", checkin, HttpMethod.Post, $"/api/v1/missoes/{m.Id}/check-in")),
            http.SendAsync(Pedido("chk-0001-abcdef", checkin, HttpMethod.Post, $"/api/v1/missoes/{m.Id}/check-in")));
        Assert.All(concorrentes, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(1, await AuditoriaAsync(AccoesAuditoria.CheckInVisita, m.Id));

        var estado = await PaineisCenario.JsonAsync(await Inspector(_inspA).GetAsync("/api/v1/sincronizacao/estado"));
        Assert.True(estado.GetProperty("operacoesRegistadas").GetInt32() >= 2);
        Assert.Equal(7, estado.GetProperty("idempotenciaDias").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Gestor").GetAsync("/api/v1/sincronizacao/estado")).StatusCode);
    }

    // ---------- B3 (casos) ----------

    [Fact]
    public async Task AnexosDoCaso_DonoEStaff_OutroAgricultor404()
    {
        var dono = Como("Cliente", _agricultor);
        var caso = await PaineisCenario.JsonAsync(await dono.PostAsJsonAsync("/api/v1/casos",
            new { agricultorId = _agricultor, assunto = "Pragas no milho", descricao = "Lagarta do cartucho no talhão norte." }), HttpStatusCode.Created);
        var url = $"/api/v1/casos/{caso.GetProperty("id").GetGuid()}/anexos";
        var anexo = await PaineisCenario.JsonAsync(await dono.PostAsync(url, Form(Png(), "praga.png", "image/png")), HttpStatusCode.Created);
        Assert.Equal("image/png", anexo.GetProperty("tipoConteudo").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Cliente").GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Cliente").PostAsync(url, Form(Png(), "x.png"))).StatusCode);
        Assert.Equal(1, (await PaineisCenario.JsonAsync(await Como("Operador").GetAsync(url))).GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await Inspector(_inspA).GetAsync(url)).StatusCode);
    }
}
