using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

/// <summary>T6 da noite: cenários do fluxo novo de ponta a ponta pela API (BD em memória) e monitorização.</summary>
public class NoiteFluxoEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        await CoberturaTeste.EstacaoHuilaAsync(_factory); // a cobertura mínima pede uma estação com série em Huíla
    }
    public Task DisposeAsync() { _factory.Dispose(); return Task.CompletedTask; }

    private HttpClient Cliente(string perfil)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        return http;
    }

    private async Task<DemoFluxoResponse> Correr(string cenario)
    {
        var r = await Cliente("Gestor").PostAsync($"/api/v1/demo/fluxo/{cenario}", null);
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == HttpStatusCode.OK, corpo);
        return JsonSerializer.Deserialize<DemoFluxoResponse>(corpo, Json)!;
    }

    [Fact]
    public async Task TresCenarios_DePontaAPonta_EMonitorizacao()
    {
        var seca = await Correr("Seca");
        Assert.Equal(EstadoProposta.Emitida, seca.Proposta.Estado);
        Assert.Matches(@"^NS-\d{4}-\d{6}$", seca.Apolice.Numero);
        Assert.Equal(EstadoEventoSinistro.Pago, seca.Evento.Estado);
        Assert.Equal(2, seca.Evento.Nivel);
        Assert.Equal(seca.Apolice.Capital / 2, seca.Evento.ValorCalculado);

        // Fluxo real: o excesso usa o produto de excesso de chuva e termina pago (ver FluxoRealTests).
        Assert.Equal(EstadoEventoSinistro.Pago, (await Correr("ExcessoChuva")).Evento.Estado);
        var div = await Correr("Divergencia");
        Assert.Equal(EstadoEventoSinistro.EmRevisao, div.Evento.Estado);

        var gestor = Cliente("Gestor");
        var mon = (await gestor.GetFromJsonAsync<MonitorizacaoResponse>("/api/v1/eventos/monitorizacao", Json))!;
        Assert.Contains(mon.Pendentes, e => e.Id == div.Evento.Id);

        // Decisão só do Operador, com motivo; o Gestor recebe 403.
        Assert.Equal(HttpStatusCode.Forbidden, (await gestor.PostAsJsonAsync($"/api/v1/eventos/{div.Evento.Id}/decisao", new { aprovar = true, motivo = "Visto no terreno." })).StatusCode);
        var dec = await Cliente("Operador").PostAsJsonAsync($"/api/v1/eventos/{div.Evento.Id}/decisao", new { aprovar = true, motivo = "Confirmado com a estação vizinha." });
        Assert.Equal(HttpStatusCode.OK, dec.StatusCode);

        var rec = (await gestor.GetFromJsonAsync<RecalculoEventoResponse>($"/api/v1/eventos/{seca.Evento.Id}/recalculo", Json))!;
        Assert.True(rec.Igual);

        var texto = await gestor.GetStringAsync($"/api/v1/explicacao?tipo=evento&id={seca.Evento.Id}&formato=texto");
        Assert.StartsWith("1. Medido:", texto);

        // Emitir outra vez dá 409.
        var outra = await gestor.PostAsync($"/api/v1/propostas/{seca.Proposta.Id}/emitir", null);
        Assert.Equal(HttpStatusCode.Conflict, outra.StatusCode);
    }
}
