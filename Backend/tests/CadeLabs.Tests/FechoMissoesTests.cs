using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Fecho T3: missões do Inspector (perfis, transições, isolamento entre Inspectores, mascaramento).</summary>
public class FechoMissoesTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = FechoUtilizadoresCarteiraTests.Json;
    private readonly ApiFactory _factory = new();
    private Guid _parcela, _inspA, _inspB;

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        var gestor = Como("Gestor");
        var ag = await gestor.PostAsJsonAsync("/api/v1/agricultores",
            new { nome = "Joana Lavra", email = "joana@exemplo.ao", nif = "009000001LA009", telefone = "923456789" });
        var agricultor = (await ag.Content.ReadFromJsonAsync<AgricultorResponse>(Json))!.Id;
        var f = await gestor.PostAsJsonAsync("/api/v1/fazendas", new
        {
            agricultorId = agricultor, nome = "Fazenda Kalima", areaHectares = 20m,
            localizacao = new { provincia = "Huila", municipio = "Mapunda", latitude = -14.9, longitude = 13.5, origem = "Gps" }
        });
        var fazenda = (await f.Content.ReadFromJsonAsync<FazendaResponse>(Json))!.Id;
        var p = await gestor.PostAsJsonAsync("/api/v1/parcelas", new { fazendaId = fazenda, nome = "Talhão 1", cultura = "Milho", areaHectares = 5m });
        _parcela = (await p.Content.ReadFromJsonAsync<ParcelaResponse>(Json))!.Id;
        _inspA = await InspectorAsync("insp.a@nossa.ao");
        _inspB = await InspectorAsync("insp.b@nossa.ao");
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private readonly Dictionary<Guid, string> _tokens = [];

    /// <summary>O Inspector entra com a sua conta (o sub do token é o id do utilizador); os outros com X-Demo-Perfil.</summary>
    private HttpClient Como(string perfil, Guid? sub = null)
    {
        var http = _factory.CreateClient();
        if (sub is { } s)
        {
            http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _tokens[s]);
            return http;
        }
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (perfil == "Cliente") http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", Guid.NewGuid().ToString());
        return http;
    }

    private async Task<Guid> InspectorAsync(string email)
    {
        var r = await Como("Gestor").PostAsJsonAsync("/api/v1/utilizadores",
            new { email, nomeCompleto = "Inspector Teste", perfil = "Inspector", palavraPasse = "Uma-Senha-Longa-2026" });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await r.Content.ReadFromJsonAsync<UtilizadorResponse>(Json))!.Id;
        var entrar = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/entrar", new { email, palavraPasse = "Uma-Senha-Longa-2026" });
        Assert.True(entrar.IsSuccessStatusCode, await entrar.Content.ReadAsStringAsync());
        _tokens[id] = (await entrar.Content.ReadFromJsonAsync<SessaoResponse>(Json))!.AccessToken;
        return id;
    }

    private async Task<MissaoResponse> CriarAsync(Guid inspector, string perfil = "Operador")
    {
        var r = await Como(perfil).PostAsJsonAsync("/api/v1/missoes", new
        {
            tipo = "VistoriaDeParcela", parcelaId = _parcela, inspectorId = inspector, dataLimite = "2027-01-31", instrucoes = "Ver o milho."
        });
        Assert.True(r.StatusCode == HttpStatusCode.Created, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<MissaoResponse>(Json))!;
    }

    [Fact]
    public async Task CicloCompleto_Transicoes_EAuditoria()
    {
        var m = await CriarAsync(_inspA);
        Assert.Equal(EstadoMissao.Atribuida, m.Estado);
        Assert.Equal(["cancelar"], m.ProximasAccoes.Select(a => a.Accao));

        var insp = Como("Inspector", _inspA);
        var vista = (await insp.GetFromJsonAsync<MissaoResponse>($"/api/v1/missoes/{m.Id}", Json))!;
        Assert.Equal(["iniciar"], vista.ProximasAccoes.Select(a => a.Accao));

        // Relatório antes de iniciar: 409.
        var cedo = await insp.PostAsJsonAsync($"/api/v1/missoes/{m.Id}/relatorio", new { relatorio = "Milho em bom estado, sem danos visíveis." });
        Assert.Equal(HttpStatusCode.Conflict, cedo.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await insp.PostAsync($"/api/v1/missoes/{m.Id}/iniciar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await insp.PostAsync($"/api/v1/missoes/{m.Id}/iniciar", null)).StatusCode);

        var curto = await insp.PostAsJsonAsync($"/api/v1/missoes/{m.Id}/relatorio", new { relatorio = "Tudo bem." });
        Assert.Equal(HttpStatusCode.BadRequest, curto.StatusCode);
        var ok = await insp.PostAsJsonAsync($"/api/v1/missoes/{m.Id}/relatorio",
            new { relatorio = "Milho em bom estado, sem danos visíveis.", latitude = -14.91, longitude = 13.49 });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var concluida = (await ok.Content.ReadFromJsonAsync<MissaoResponse>(Json))!;
        Assert.Equal(EstadoMissao.Concluida, concluida.Estado);
        Assert.NotNull(concluida.ConcluidaEm);
        Assert.Empty(concluida.ProximasAccoes);

        // Concluída não se cancela.
        Assert.Equal(HttpStatusCode.Conflict, (await Como("Gestor").PostAsJsonAsync($"/api/v1/missoes/{m.Id}/cancelar", new { motivo = "já não" })).StatusCode);

        using var scope = _factory.Services.CreateScope();
        var accoes = await scope.ServiceProvider.GetRequiredService<AppDbContext>().RegistosAuditoria
            .Where(a => a.EntidadeId == m.Id).Select(a => a.Accao).ToListAsync();
        Assert.Equal(["MissaoConcluida", "MissaoCriada", "MissaoIniciada"], accoes.Order());
    }

    [Fact]
    public async Task Cancelar_ComMotivo_PeloGestor()
    {
        var m = await CriarAsync(_inspA, "Gestor");
        Assert.Equal(HttpStatusCode.BadRequest, (await Como("Gestor").PostAsJsonAsync($"/api/v1/missoes/{m.Id}/cancelar", new { motivo = "" })).StatusCode);
        var r = await Como("Gestor").PostAsJsonAsync($"/api/v1/missoes/{m.Id}/cancelar", new { motivo = "Parcela vendida." });
        var c = (await r.Content.ReadFromJsonAsync<MissaoResponse>(Json))!;
        Assert.Equal((EstadoMissao.Cancelada, "Parcela vendida."), (c.Estado, c.MotivoCancelamento));
        Assert.Equal(HttpStatusCode.Conflict, (await Como("Inspector", _inspA).PostAsync($"/api/v1/missoes/{m.Id}/iniciar", null)).StatusCode);
    }

    [Fact]
    public async Task IsolamentoEntreInspectores_EMascaramento()
    {
        var deA = await CriarAsync(_inspA);
        var deB = await CriarAsync(_inspB);
        var inspA = Como("Inspector", _inspA);

        var lista = (await inspA.GetFromJsonAsync<List<MissaoResponse>>($"/api/v1/missoes?inspectorId={_inspB}", Json))!;
        Assert.Equal([deA.Id], lista.Select(m => m.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await inspA.GetAsync($"/api/v1/missoes/{deB.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await inspA.PostAsync($"/api/v1/missoes/{deB.Id}/iniciar", null)).StatusCode);

        var corpo = await inspA.GetStringAsync($"/api/v1/missoes/{deA.Id}");
        Assert.Contains("Fazenda Kalima", corpo);
        Assert.Contains("Mapunda", corpo);
        Assert.DoesNotContain("923456789", corpo);
        Assert.DoesNotContain("009000001LA009", corpo);
        Assert.DoesNotContain("nif", corpo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("telefone", corpo, StringComparison.OrdinalIgnoreCase);

        // O Inspector continua sem chegar à parcela directamente.
        Assert.Equal(HttpStatusCode.Forbidden, (await inspA.GetAsync($"/api/v1/parcelas/{_parcela}")).StatusCode);
        // Gestor e Operador vêem todas.
        Assert.Equal(2, (await Como("Operador").GetFromJsonAsync<List<MissaoResponse>>("/api/v1/missoes", Json))!.Count);
    }

    [Fact]
    public async Task Outro_ExigeObjectivoEInstrucoes_EAtribuicaoApareceNoPainelDoInspector()
    {
        var gestor = Como("Gestor");
        var semObjectivo = await gestor.PostAsJsonAsync("/api/v1/missoes", new
        {
            tipo = "Outro", parcelaId = _parcela, inspectorId = _inspA, dataLimite = "2027-01-31", instrucoes = "Visitar a parcela."
        });
        Assert.Equal(HttpStatusCode.BadRequest, semObjectivo.StatusCode);

        var semInstrucoes = await gestor.PostAsJsonAsync("/api/v1/missoes", new
        {
            tipo = "Outro", parcelaId = _parcela, inspectorId = _inspA, dataLimite = "2027-01-31", objectivo = "Verificar o estado da cultura."
        });
        Assert.Equal(HttpStatusCode.BadRequest, semInstrucoes.StatusCode);

        var criada = await gestor.PostAsJsonAsync("/api/v1/missoes", new
        {
            tipo = "Outro", parcelaId = _parcela, inspectorId = _inspA, dataLimite = "2027-01-31",
            objectivo = "Verificar o estado da cultura.", instrucoes = "Registar a situação e recolher evidências."
        });
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var missao = (await criada.Content.ReadFromJsonAsync<MissaoResponse>(Json))!;
        Assert.Equal(TipoMissao.Outro, missao.Tipo);
        Assert.Equal("Verificar o estado da cultura.", missao.Objectivo);

        var inspector = Como("Inspector", _inspA);
        var painel = (await inspector.GetFromJsonAsync<InspectorInicioResponse>("/api/v1/ecras/inspector-inicio", Json))!;
        Assert.Contains(painel.Atribuidas, m => m.Id == missao.Id && m.Tipo == TipoMissao.Outro && m.Objectivo == missao.Objectivo);
        var detalhes = (await inspector.GetFromJsonAsync<MissaoResponse>($"/api/v1/missoes/{missao.Id}", Json))!;
        Assert.Equal("Registar a situação e recolher evidências.", detalhes.Instrucoes);
    }

    [Fact]
    public async Task OpcoesDeInspector_RestritasAQuemPodeGerirMissoes()
    {
        var opcoes = await Como("Operador").GetFromJsonAsync<List<InspectorOpcaoResponse>>("/api/v1/missoes/inspectores", Json);
        Assert.Contains(opcoes!, x => x.Id == _inspA);
        Assert.DoesNotContain(opcoes!, x => x.NomeCompleto.Contains('@'));
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Inspector", _inspA).GetAsync("/api/v1/missoes/inspectores")).StatusCode);
    }

    [Fact]
    public async Task Validacoes_InspectorErradoEParcelaInexistente()
    {
        var operador = (await Como("Gestor").GetFromJsonAsync<PaginaNumeradaResponse<UtilizadorResponse>>("/api/v1/utilizadores?perfil=Operador", Json))!.Itens[0].Id;
        var naoInspector = await Como("Gestor").PostAsJsonAsync("/api/v1/missoes",
            new { tipo = "VistoriaDeParcela", parcelaId = _parcela, inspectorId = operador, dataLimite = "2027-01-31" });
        Assert.Equal(HttpStatusCode.BadRequest, naoInspector.StatusCode);
        var semParcela = await Como("Gestor").PostAsJsonAsync("/api/v1/missoes",
            new { tipo = "VistoriaDeParcela", parcelaId = Guid.NewGuid(), inspectorId = _inspA, dataLimite = "2027-01-31", instrucoes = "Verificar a parcela." });
        Assert.Equal(HttpStatusCode.NotFound, semParcela.StatusCode);
        var semEvento = await Como("Gestor").PostAsJsonAsync("/api/v1/missoes",
            new { tipo = "VerificacaoDeEvento", parcelaId = _parcela, inspectorId = _inspA, dataLimite = "2027-01-31", instrucoes = "Verificar o evento." });
        Assert.Equal(HttpStatusCode.BadRequest, semEvento.StatusCode);
    }

    [Fact]
    public async Task Perfis_401e403()
    {
        var m = await CriarAsync(_inspA);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/missoes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente").GetAsync("/api/v1/missoes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Inspector", _inspA).PostAsJsonAsync("/api/v1/missoes", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Inspector", _inspA).PostAsJsonAsync($"/api/v1/missoes/{m.Id}/cancelar", new { motivo = "não quero" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Gestor").PostAsync($"/api/v1/missoes/{m.Id}/iniciar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Operador").PostAsJsonAsync($"/api/v1/missoes/{m.Id}/relatorio", new { relatorio = new string('x', 30) })).StatusCode);
    }

    [Fact]
    public void ProximasAccoes_UsamPoliticasDaMatriz() =>
        Assert.All(AccoesDisponiveis.P.Todas, p => Assert.True(Politicas.Matriz.ContainsKey(p), p));
}
