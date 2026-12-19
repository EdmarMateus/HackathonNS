using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

/// <summary>Passos da vistoria pela API, para os testes que precisam de uma proposta já validada.</summary>
public static class VistoriaTeste
{
    private static readonly JsonSerializerOptions Json = PaineisCenario.Json;

    public static HttpClient Como(ApiFactory factory, string perfil, Guid? agricultorId = null)
    {
        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        if (agricultorId is { } a) http.DefaultRequestHeaders.Add("X-Demo-AgricultorId", a.ToString());
        return http;
    }

    public static async Task<T> LerAsync<T>(HttpResponseMessage r, HttpStatusCode esperado = HttpStatusCode.OK)
    {
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == esperado, $"{(int)r.StatusCode}: {corpo}");
        return JsonSerializer.Deserialize<T>(corpo, Json)!;
    }

    public static async Task<(Guid Id, HttpClient Http)> InspectorAsync(ApiFactory factory, string email)
    {
        var u = await LerAsync<UtilizadorResponse>(await Como(factory, "Gestor").PostAsJsonAsync("/api/v1/utilizadores",
            new { email, nomeCompleto = "Inspector Vistoria", perfil = "Inspector", palavraPasse = PaineisCenario.Senha }), HttpStatusCode.Created);
        var s = await LerAsync<SessaoResponse>(await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/entrar",
            new { email, palavraPasse = PaineisCenario.Senha }));
        var http = factory.CreateClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", s.AccessToken);
        return (u.Id, http);
    }

    public static async Task<PropostaResponse> AtribuirAsync(ApiFactory factory, Guid proposta, Guid inspector) =>
        await LerAsync<PropostaResponse>(await Como(factory, "Gestor").PostAsJsonAsync($"/api/v1/propostas/{proposta}/vistoria",
            new { inspectorId = inspector, dataLimite = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10) }));

    public static async Task EnviarRelatorioAsync(HttpClient inspector, Guid missao, bool conferem = true)
    {
        await LerAsync<CheckInResponse>(await inspector.PostAsJsonAsync($"/api/v1/missoes/{missao}/check-in", new { latitude = -14.95, longitude = 13.55 }));
        await SoEnviarAsync(inspector, missao, conferem);
    }

    public static async Task SoEnviarAsync(HttpClient inspector, Guid missao, bool conferem)
    {
        // Sem danos nem causa provável: não é um sinistro.
        await LerAsync<JsonElement>(await inspector.PutAsJsonAsync($"/api/v1/missoes/{missao}/relatorio",
            new { observacoes = "Localização, área e cultura vistas no local.", dadosConfirmados = conferem }));
        await LerAsync<JsonElement>(await inspector.PostAsync($"/api/v1/missoes/{missao}/relatorio/enviar", null));
    }

    public static async Task AprovarAsync(ApiFactory factory, Guid proposta)
    {
        var (id, http) = await InspectorAsync(factory, $"vistoria-{proposta:N}@nossa.ao");
        var missao = (await AtribuirAsync(factory, proposta, id)).Vistoria!.MissaoId!.Value;
        await EnviarRelatorioAsync(http, missao);
    }
}

/// <summary>Proposta confirmada → aviso ao Gestor → Inspector → visita à fazenda → dados validados pelo Inspector → pagamento.</summary>
public class VistoriaPropostaTests : IAsyncLifetime
{
    private readonly ApiFactory _factory = new();
    private Guid _agricultor, _proposta;
    private HttpClient _cliente = null!, _gestor = null!;

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        await CoberturaTeste.EstacaoHuilaAsync(_factory);
        _gestor = VistoriaTeste.Como(_factory, "Gestor");
        _agricultor = (await Ler<AgricultorResponse>(await _gestor.PostAsJsonAsync("/api/v1/agricultores",
            new { nome = "Rosa Vistoria", email = "rosa.v@exemplo.ao", nif = "009000002LA019", telefone = "923456780" }), HttpStatusCode.Created)).Id;
        var fazenda = await Ler<FazendaResponse>(await _gestor.PostAsJsonAsync("/api/v1/fazendas", new
        {
            agricultorId = _agricultor, nome = "Fazenda Humpata", areaHectares = 4m,
            localizacao = new { provincia = "Huila", municipio = "Mapunda", latitude = -14.95, longitude = 13.55, origem = "Gps" }
        }), HttpStatusCode.Created);
        var parcela = await Ler<ParcelaResponse>(await _gestor.PostAsJsonAsync("/api/v1/parcelas",
            new { fazendaId = fazenda.Id, nome = "Milho", cultura = "Milho", areaHectares = 2m }), HttpStatusCode.Created);
        _cliente = VistoriaTeste.Como(_factory, "Cliente", _agricultor);
        _proposta = (await Ler<PropostaResponse>(await _cliente.PostAsJsonAsync("/api/v1/propostas",
            new { parcelaId = parcela.Id, dataSementeira = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1) }), HttpStatusCode.Created)).Id;
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private static Task<T> Ler<T>(HttpResponseMessage r, HttpStatusCode esperado = HttpStatusCode.OK) => VistoriaTeste.LerAsync<T>(r, esperado);
    private async Task<PropostaResponse> AceitarAsync() =>
        await Ler<PropostaResponse>(await _cliente.PostAsJsonAsync($"/api/v1/propostas/{_proposta}/aceitar", new { aceitoCondicoes = true }));
    private async Task<PropostaResponse> PropostaAsync(HttpClient http) => await Ler<PropostaResponse>(await http.GetAsync($"/api/v1/propostas/{_proposta}"));
    private async Task<List<NotificacaoEquipaResponse>> AvisosAsync(bool porLer = false) =>
        await Ler<List<NotificacaoEquipaResponse>>(await _gestor.GetAsync($"/api/v1/notificacoes-equipa?porLer={porLer}"));
    private async Task<JsonElement> FilaAsync() => (await Ler<JsonElement>(await _gestor.GetAsync("/api/v1/fila-trabalho?tipo=Proposta"))).GetProperty("itens");
    private static async Task RecusadoAsync(HttpResponseMessage r, HttpStatusCode estado, string codigo) =>
        Assert.Equal(codigo, (await Ler<JsonElement>(r, estado)).GetProperty("codigo").GetString());

    [Fact]
    public async Task FluxoCompleto_AvisaOGestor_InspectorMarcaVisita_ESoDepoisDeValidarSePaga()
    {
        Assert.Empty(await AvisosAsync());
        var aceite = await AceitarAsync();
        await AceitarAsync(); // repetir não avisa duas vezes
        Assert.Equal(EstadoVistoria.PorAtribuir, aceite.Vistoria!.Estado);
        Assert.DoesNotContain(aceite.ProximasAccoes, a => a.Accao is "pagamento" or "atribuirVistoria");

        var aviso = Assert.Single(await AvisosAsync(porLer: true));
        Assert.Equal(_proposta, aviso.PropostaId);
        Assert.Contains("Rosa Vistoria", aviso.Mensagem);
        Assert.Equal(1, (await FilaAsync()).GetArrayLength());
        await Ler<NotificacaoEquipaResponse>(await _gestor.PostAsync($"/api/v1/notificacoes-equipa/{aviso.Id}/lida", null));
        Assert.Empty(await AvisosAsync(porLer: true));

        await RecusadoAsync(await _cliente.PostAsync($"/api/v1/propostas/{_proposta}/pagamento", null), HttpStatusCode.Conflict, "VISTORIA_POR_APROVAR");

        var (inspectorId, inspector) = await VistoriaTeste.InspectorAsync(_factory, "vistoria.a@nossa.ao");
        var atribuida = await VistoriaTeste.AtribuirAsync(_factory, _proposta, inspectorId);
        Assert.Equal(EstadoVistoria.PorMarcar, atribuida.Vistoria!.Estado);
        Assert.Equal("Inspector Vistoria", atribuida.Vistoria.InspectorNome);
        Assert.Equal(0, (await FilaAsync()).GetArrayLength());
        await RecusadoAsync(await _gestor.PostAsJsonAsync($"/api/v1/propostas/{_proposta}/vistoria",
            new { inspectorId, dataLimite = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(5) }), HttpStatusCode.Conflict, "VISTORIA_JA_ATRIBUIDA");

        // O Inspector marca a visita e o agricultor confirma-a na própria proposta.
        var missao = atribuida.Vistoria.MissaoId!.Value;
        await Ler<MissaoResponse>(await inspector.PostAsJsonAsync($"/api/v1/missoes/{missao}/proposta-visita", new { data = DateTime.UtcNow.AddDays(2) }));
        var vista = (await PropostaAsync(_cliente)).Vistoria!;
        Assert.Equal((EstadoVistoria.DataProposta, true), (vista.Estado, vista.PodeResponder));
        Assert.Null(vista.InspectorNome);
        await Ler<MissaoResponse>(await _cliente.PostAsJsonAsync($"/api/v1/missoes/{missao}/visita/responder", new { aceitar = true }));
        Assert.Equal(EstadoVistoria.Marcada, (await PropostaAsync(_cliente)).Vistoria!.Estado);

        // Sem ir à fazenda não há validação; sem dizer se os dados conferem também não.
        var rascunho = new { observacoes = "Localização, área e cultura vistas no local." };
        await Ler<JsonElement>(await inspector.PutAsJsonAsync($"/api/v1/missoes/{missao}/relatorio", rascunho));
        await RecusadoAsync(await inspector.PostAsync($"/api/v1/missoes/{missao}/relatorio/enviar", null), HttpStatusCode.Conflict, "VISITA_POR_FAZER");
        await Ler<CheckInResponse>(await inspector.PostAsJsonAsync($"/api/v1/missoes/{missao}/check-in", new { latitude = -14.95, longitude = 13.55 }));
        await RecusadoAsync(await inspector.PostAsync($"/api/v1/missoes/{missao}/relatorio/enviar", null), HttpStatusCode.BadRequest, "RELATORIO_INCOMPLETO");

        // Dados que não conferem: continua sem poder pagar e nem o Gestor o desbloqueia.
        await VistoriaTeste.SoEnviarAsync(inspector, missao, conferem: false);
        Assert.Equal(EstadoVistoria.EmAnalise, (await PropostaAsync(_gestor)).Vistoria!.Estado);
        Assert.Contains(await AvisosAsync(porLer: true), a => a.Titulo.StartsWith("Dados não conferem"));
        await RecusadoAsync(await _gestor.PostAsJsonAsync($"/api/v1/missoes/{missao}/relatorio/revisao", new { decisao = "Aprovar" }), HttpStatusCode.Conflict, "DADOS_NAO_CONFIRMADOS");
        await RecusadoAsync(await _cliente.PostAsync($"/api/v1/propostas/{_proposta}/pagamento", null), HttpStatusCode.Conflict, "VISTORIA_POR_APROVAR");
        await Ler<JsonElement>(await _gestor.PostAsJsonAsync($"/api/v1/missoes/{missao}/relatorio/revisao", new { decisao = "PedirComplemento", texto = "Volte a medir a área." }));
        await RecusadoAsync(await _cliente.PostAsync($"/api/v1/propostas/{_proposta}/pagamento", null), HttpStatusCode.Conflict, "VISTORIA_POR_APROVAR");

        // O Inspector valida: o agricultor é avisado e já pode pagar.
        await VistoriaTeste.SoEnviarAsync(inspector, missao, conferem: true);
        Assert.Contains(await AvisosAsync(porLer: true), a => a.Titulo.StartsWith("Dados validados"));
        Assert.Contains(await Ler<List<NotificacaoResponse>>(await _cliente.GetAsync($"/api/v1/notificacoes?agricultorId={_agricultor}")), n => n.Titulo.StartsWith("Dados validados"));

        var aprovada = await PropostaAsync(_cliente);
        Assert.Equal(EstadoVistoria.Aprovada, aprovada.Vistoria!.Estado);
        Assert.Contains(aprovada.ProximasAccoes, a => a.Accao == "pagamento");
        await Ler<PagamentoPremioResponse>(await _cliente.PostAsync($"/api/v1/propostas/{_proposta}/pagamento", null));
        var lista = (await Ler<JsonElement>(await _cliente.GetAsync("/api/v1/propostas?pagina=1"))).GetProperty("itens")[0];
        Assert.Equal("Aprovada", lista.GetProperty("estadoVistoria").GetString());
    }

    [Fact]
    public async Task Cancelar_PermiteOutroInspector_ERecusarFechaAPropostaEAMissao()
    {
        await AceitarAsync();
        var (inspectorId, _) = await VistoriaTeste.InspectorAsync(_factory, "vistoria.b@nossa.ao");
        var primeira = (await VistoriaTeste.AtribuirAsync(_factory, _proposta, inspectorId)).Vistoria!.MissaoId!.Value;
        await Ler<MissaoResponse>(await _gestor.PostAsJsonAsync($"/api/v1/missoes/{primeira}/cancelar", new { motivo = "Inspector doente" }));
        Assert.Equal(EstadoVistoria.PorAtribuir, (await PropostaAsync(_gestor)).Vistoria!.Estado);
        Assert.Equal(1, (await FilaAsync()).GetArrayLength());
        var segunda = (await VistoriaTeste.AtribuirAsync(_factory, _proposta, inspectorId)).Vistoria!.MissaoId!.Value;
        Assert.NotEqual(primeira, segunda);

        var recusada = await Ler<PropostaResponse>(await _gestor.PostAsJsonAsync($"/api/v1/propostas/{_proposta}/recusar", new { motivo = "A área não corresponde." }));
        Assert.Equal((EstadoProposta.Recusada, "A área não corresponde."), (recusada.Estado, recusada.MotivoRecusa));
        Assert.Equal(EstadoMissao.Cancelada, (await Ler<MissaoResponse>(await _gestor.GetAsync($"/api/v1/missoes/{segunda}"))).Estado);
        await RecusadoAsync(await _cliente.PostAsync($"/api/v1/propostas/{_proposta}/pagamento", null), HttpStatusCode.Conflict, "PROPOSTA_ESTADO_INVALIDO");
    }

    [Fact]
    public async Task SoAEquipaVeAvisos_AtribuiERecusa_ESoDepoisDeAceite()
    {
        var atribuir = new { inspectorId = Guid.NewGuid(), dataLimite = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(5) };
        await RecusadoAsync(await _gestor.PostAsJsonAsync($"/api/v1/propostas/{_proposta}/vistoria", atribuir), HttpStatusCode.Conflict, "PROPOSTA_ESTADO_INVALIDO");
        Assert.Equal(HttpStatusCode.Forbidden, (await _cliente.GetAsync("/api/v1/notificacoes-equipa")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _cliente.PostAsJsonAsync($"/api/v1/propostas/{_proposta}/vistoria", atribuir)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _cliente.PostAsJsonAsync($"/api/v1/propostas/{_proposta}/recusar", new { motivo = "qualquer" })).StatusCode);
    }

    [Fact]
    public async Task Inspector_RecebeAvisos_RegistaImpedimento_EVeAPreparacaoEOsEnvios()
    {
        await AceitarAsync();
        var (id, inspector) = await VistoriaTeste.InspectorAsync(_factory, "vistoria.c@nossa.ao");
        var (_, outro) = await VistoriaTeste.InspectorAsync(_factory, "vistoria.d@nossa.ao");
        var missao = (await VistoriaTeste.AtribuirAsync(_factory, _proposta, id)).Vistoria!.MissaoId!.Value;
        var rota = $"/api/v1/missoes/{missao}";
        async Task<List<NotificacaoEquipaResponse>> Meus(HttpClient http) =>
            await Ler<List<NotificacaoEquipaResponse>>(await http.GetAsync("/api/v1/notificacoes-inspector?porLer=true"));

        var nova = Assert.Single(await Meus(inspector));
        Assert.Equal(missao, nova.MissaoId);
        Assert.Empty(await Meus(outro));
        Assert.Equal(HttpStatusCode.NotFound, (await outro.PostAsync($"/api/v1/notificacoes-inspector/{nova.Id}/lida", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _gestor.PostAsync($"/api/v1/notificacoes-equipa/{nova.Id}/lida", null)).StatusCode);
        Assert.DoesNotContain(await AvisosAsync(), a => a.Id == nova.Id);
        await Ler<NotificacaoEquipaResponse>(await inspector.PostAsync($"/api/v1/notificacoes-inspector/{nova.Id}/lida", null));
        Assert.Empty(await Meus(inspector));

        async Task MarcarAsync()
        {
            await Ler<MissaoResponse>(await inspector.PostAsJsonAsync($"{rota}/proposta-visita", new { data = DateTime.UtcNow.AddDays(2) }));
            await Ler<MissaoResponse>(await _cliente.PostAsJsonAsync($"{rota}/visita/responder", new { aceitar = true }));
        }
        await MarcarAsync();
        Assert.Contains(await Meus(inspector), a => a.Titulo.StartsWith("Visita confirmada"));
        var preparada = await Ler<MissaoResponse>(await inspector.PostAsJsonAsync($"{rota}/preparacao",
            new { checklist = new[] { "Contacto confirmado" }, notas = "Levar água" }));
        Assert.Equal(["Contacto confirmado"], preparada.Preparacao!.Checklist);
        Assert.Equal("Levar água", preparada.Preparacao.Notas);

        // Chegou, mas não conseguiu entrar: a visita deixa de contar e volta a precisar de data.
        var posicao = new { latitude = -14.95, longitude = 13.55, precisaoM = 8 };
        await Ler<CheckInResponse>(await inspector.PostAsJsonAsync($"{rota}/check-in", posicao));
        await RecusadoAsync(await inspector.PostAsJsonAsync($"{rota}/impedimento", new { tipo = "Acesso", descricao = "x" }), HttpStatusCode.BadRequest, "IMPEDIMENTO_INVALIDO");
        Assert.Equal(HttpStatusCode.NotFound, (await outro.PostAsJsonAsync($"{rota}/impedimento", new { tipo = "Acesso", descricao = "Estrada cortada" })).StatusCode);
        var impedida = await Ler<MissaoResponse>(await inspector.PostAsJsonAsync($"{rota}/impedimento", new { tipo = "Acesso", descricao = "Estrada cortada" }));
        Assert.Equal(TipoImpedimento.Acesso, impedida.Impedimento!.Tipo);
        Assert.Null(impedida.CheckIn);
        Assert.Null(impedida.EstadoVisita);
        Assert.Contains(await AvisosAsync(), a => a.MissaoId == missao && a.Mensagem.Contains("Estrada cortada"));
        Assert.Equal(EstadoVistoria.PorMarcar, (await PropostaAsync(_gestor)).Vistoria!.Estado);

        await MarcarAsync();
        await Ler<CheckInResponse>(await inspector.PostAsJsonAsync($"{rota}/check-in", posicao));
        var feita = await Ler<MissaoResponse>(await inspector.GetAsync(rota));
        Assert.Null(feita.Impedimento);
        Assert.NotNull(feita.CheckIn);

        // Complemento: o Inspector é avisado e responde com uma versão nova.
        await VistoriaTeste.SoEnviarAsync(inspector, missao, conferem: false);
        await Ler<JsonElement>(await _gestor.PostAsJsonAsync($"{rota}/relatorio/revisao", new { decisao = "PedirComplemento", texto = "Falta a área medida." }));
        Assert.Contains(await Meus(inspector), a => a.Mensagem == "Falta a área medida.");
        var inicio = await Ler<InspectorInicioResponse>(await inspector.GetAsync("/api/v1/ecras/inspector-inicio"));
        Assert.Equal("Fazenda Humpata", Assert.Single(inicio.ProximasTarefas).FazendaNome);
        await VistoriaTeste.SoEnviarAsync(inspector, missao, conferem: true);
        var recente = Assert.Single((await Ler<SincronizacaoEstadoResponse>(await inspector.GetAsync("/api/v1/sincronizacao/estado"))).Recentes);
        Assert.Equal((missao, 2), (recente.MissaoId, recente.Versao));
    }
}
