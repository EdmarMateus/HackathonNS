using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Regras;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Tests;

/// <summary>Fluxo real: excesso de chuva, pagamento da diferença e explicação da cotação.</summary>
public class FluxoRealEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        await CoberturaTeste.EstacaoHuilaAsync(_factory); // a cobertura mínima pede uma estação com série em Huíla
    }
    public Task DisposeAsync() { _factory.Dispose(); return Task.CompletedTask; }

    private HttpClient Gestor()
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        return http;
    }

    [Fact]
    public async Task ExcessoChuva_DePontaAPonta_AprovadoEPago_SoADiferenca_EExplicacaoDaCotacao()
    {
        var http = Gestor();
        var r = await http.PostAsync("/api/v1/demo/fluxo/ExcessoChuva", null);
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == HttpStatusCode.OK, corpo);
        var fluxo = JsonSerializer.Deserialize<DemoFluxoResponse>(corpo, Json)!;

        // Excesso ligeiro (25 %) e depois moderado: paga-se só a diferença, até 50 % do capital.
        Assert.Equal(2, fluxo.Eventos.Count);
        Assert.All(fluxo.Eventos, e => Assert.Equal(EstadoEventoSinistro.Pago, e.Estado));
        Assert.Equal([(1, 0.25m, 0m), (2, 0.25m, 0.25m)], fluxo.Eventos.Select(e => (e.Nivel!.Value, e.ValorCalculado / fluxo.Apolice.Capital, e.JaPago / fluxo.Apolice.Capital)));
        Assert.Equal(165m, fluxo.Evento.IndicePct);
        Assert.Equal("demonstracao", fluxo.Evento.OrigemDados);
        Assert.Contains(fluxo.Evento.Passos, p => p.StartsWith("Demonstração:"));
        foreach (var e in fluxo.Eventos)
            Assert.True((await http.GetFromJsonAsync<RecalculoEventoResponse>($"/api/v1/eventos/{e.Id}/reproduzir", Json))!.Igual);
        var texto = await http.GetStringAsync($"/api/v1/explicacao?tipo=evento&id={fluxo.Evento.Id}&formato=texto");
        Assert.Contains("Excesso moderado", texto);
        Assert.Contains("demonstração", texto);

        // Explicação da cotação sem proposta: os parâmetros da cotação em vez de um id.
        var exp = (await http.GetFromJsonAsync<ExplicacaoCadeiaResponse>($"/api/v1/explicacao?tipo=cotacao&parcelaId={fluxo.Proposta.ParcelaId}", Json))!;
        Assert.Equal("cotacao", exp.Tipo);
        Assert.Equal(fluxo.Proposta.PremioTotal, exp.Resultado.Valor);
        Assert.Contains(exp.Parametros, p => p.Codigo == CodigosParametros.SecaLimitePct(1));
        var semParcela = await http.GetAsync("/api/v1/explicacao?tipo=cotacao");
        Assert.Equal(HttpStatusCode.BadRequest, semParcela.StatusCode);
    }
}
