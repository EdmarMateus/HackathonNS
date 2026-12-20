using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Tests;

/// <summary>Anexo A.5 a A.7 pela API: os cenários da demonstração, o gráfico do índice, a conta de pagamento e a quarentena.</summary>
public class AnexoAEventosEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = FechoUtilizadoresCarteiraTests.Json;
    private readonly ApiFactory _factory = new();

    public Task InitializeAsync() => _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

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

    private async Task<(DemoFluxoResponse Fluxo, Guid Agricultor)> Correr(string cenario)
    {
        var gestor = Como("Gestor");
        var f = await Ler<DemoFluxoResponse>(await gestor.PostAsync($"/api/v1/demo/fluxo/{cenario}", null));
        return (f, f.Apolice.Condicoes!.Cliente.AgricultorId);
    }

    [Fact]
    public async Task Seca_Paga_ComPrazoContaNdviEGraficoDoCliente()
    {
        var (f, agricultor) = await Correr("Seca");
        Assert.Equal(EstadoEventoSinistro.Pago, f.Evento.Estado);
        Assert.NotNull(f.Evento.PrazoPagamento);
        Assert.Contains("NDVI da parcela está normal", f.Evento.AlertaRiscoBase);
        Assert.Contains(await Ler<List<RiscoBaseResponse>>(await Como("Gestor").GetAsync("/api/v1/eventos/risco-base")), x => x.EventoId == f.Evento.Id);
        Assert.Equal(["Principal", "Comparação"], f.Evento.Fontes.Select(x => x.Papel));

        var i = await Ler<IndiceApoliceResponse>(await Como("Cliente", agricultor).GetAsync($"/api/v1/apolices/{f.Apolice.Id}/indice"));
        Assert.Equal("Resultado final: 55% da normal, seca moderada", i.Frase);
        Assert.Equal((55m, 55m, true), (i.IndicePct, i.Serie[^1].IndicePct, i.Demonstracao));
        Assert.Equal(6, i.Limites.Count);
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Cliente", Guid.NewGuid()).GetAsync($"/api/v1/apolices/{f.Apolice.Id}/indice")).StatusCode);

        var ev = await Ler<EvidenciaEventoResponse>(await Como("Gestor").GetAsync($"/api/v1/eventos/{f.Evento.Id}/evidencia"));
        Assert.Equal(i.Serie.Count, ev.Dados.GetProperty("dias").GetArrayLength());
        var notas = await Ler<List<NotificacaoResponse>>(await Como("Cliente", agricultor).GetAsync($"/api/v1/notificacoes?agricultorId={agricultor}"));
        Assert.Contains(notas, n => n.Titulo == "Seca moderada: indemnização aprovada" && n.Mensagem.Contains("Regra:"));
    }

    [Fact]
    public async Task SemEvento_EFalhaDeDados()
    {
        var (sem, _) = await Correr("SemActivacao");
        Assert.Equal((EstadoEventoSinistro.Rejeitado, 0m, (TipoEventoIndice?)null), (sem.Evento.Estado, sem.Evento.ValorCalculado, sem.Evento.Tipo));
        var (falha, agricultor) = await Correr("FalhaDeDados");
        Assert.Equal(EstadoEventoSinistro.EmRevisao, falha.Evento.Estado);
        Assert.Contains(falha.Evento.Condicoes, c => c.Codigo == SinistroCalculator.Codigos.FontePrincipal && !c.Cumprida);
        Assert.Equal(8, falha.Evento.Qualidade!.MaiorFalhaDias);
        var i = await Ler<IndiceApoliceResponse>(await Como("Cliente", agricultor).GetAsync($"/api/v1/apolices/{falha.Apolice.Id}/indice"));
        Assert.Equal(8, i.Serie.Count(p => p.Origem != OrigemDia.Principal));
    }

    /// <summary>Prejuízo sem limite atingido nas leituras recebidas: reclamação, leituras anuladas, e só o Operador pode aprovar o pagamento.</summary>
    [Fact]
    public async Task PrejuizoAnaliseManual_OperadorAprova_ENaoContaNosTotais()
    {
        var antes = await (await Como("Gestor").GetAsync("/api/v1/painel/resumo")).Content.ReadFromJsonAsync<JsonElement>();
        var (f, _) = await Correr("PrejuizoAnaliseManual");
        Assert.Equal((EstadoEventoSinistro.EmRevisao, TipoEventoIndice.Seca), (f.Evento.Estado, f.Evento.Tipo!.Value));
        Assert.True(f.Evento.ValorCalculado > 0);
        Assert.Contains("não havia indemnização", f.Mensagem);
        Assert.Null(f.Evento.OrdemPagamentoEm);
        var casos = (await Como("Gestor").GetFromJsonAsync<List<CasoResumoResponse>>("/api/v1/casos", Json))!;
        Assert.Contains(casos, x => x.ApoliceId == f.Apolice.Id && x.Tipo == TipoCaso.Reclamacao);

        var depois = await (await Como("Gestor").GetAsync("/api/v1/painel/resumo")).Content.ReadFromJsonAsync<JsonElement>();
        foreach (var campo in new[] { "agricultores", "apolicesActivas", "premios", "pedidosPendentes" })
            Assert.Equal(antes.GetProperty(campo).ToString(), depois.GetProperty(campo).ToString());

        var decidido = await Ler<EventoSinistroResponse>(await Como("Operador").PostAsJsonAsync($"/api/v1/eventos/{f.Evento.Id}/decisao",
            new { aprovar = true, motivo = "Visita ao campo e leituras erradas confirmadas." }));
        Assert.Equal(EstadoEventoSinistro.Aprovado, decidido.Estado);
        Assert.Equal(f.Evento.ValorCalculado, decidido.ValorCalculado);
    }

    [Fact]
    public async Task CampanhaEmCurso_EstadoProvisorio_NaoGeraEvento()
    {
        var (agricultor, _, apolice) = await _factory.EmitirDemoAsync(terminada: false);
        var i = await Ler<IndiceApoliceResponse>(await Como("Cliente", agricultor).GetAsync($"/api/v1/apolices/{apolice.Id}/indice"));
        Assert.True(i.Provisorio);
        Assert.Null(i.Nivel);
        var r = await Como("Gestor").PostAsJsonAsync("/api/v1/eventos/gerar", new { apoliceId = apolice.Id });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("EVENTO_POR_DETERMINAR", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ContaDePagamento_SoOProprioOuOOperador_EMascarada()
    {
        var (agricultor, _, _) = await _factory.EmitirDemoAsync(terminada: false);
        var rota = $"/api/v1/agricultores/{agricultor}/conta-pagamento";
        var eu = Como("Cliente", agricultor);
        var iban = new { tipo = "Iban", numero = "AO06 0044 0000 6729 5030 1010 2" };
        Assert.Equal("AO06004400006729503010102", (await Ler<ContaPagamentoResponse>(await eu.PutAsJsonAsync(rota, iban))).Numero);
        Assert.EndsWith("102", (await Ler<ContaPagamentoResponse>(await Como("Gestor").GetAsync(rota))).Numero);
        Assert.StartsWith("****", (await Ler<ContaPagamentoResponse>(await Como("Gestor").GetAsync(rota))).Numero);
        Assert.Equal(HttpStatusCode.BadRequest, (await eu.PutAsJsonAsync(rota, new { tipo = "Iban", numero = "AO06" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Gestor").PutAsJsonAsync(rota, iban)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Cliente", Guid.NewGuid()).GetAsync(rota)).StatusCode);
    }

    [Fact]
    public async Task Quarentena_OOperadorConfirmaOuApaga()
    {
        var op = Como("Operador");
        var leitura = new { fonteTipo = "CHIRPS_GRADE", fonteId = "-14.125,16.425", data = new DateOnly(2026, 1, 12), milimetros = 350m };
        Assert.True((await Ler<IngestaoResponse>(await op.PostAsJsonAsync("/api/v1/eventos/inamet/chuva", leitura))).EmQuarentena);
        var l = Assert.Single(await Ler<List<LeituraQuarentenaResponse>>(await op.GetAsync("/api/v1/eventos/inamet/quarentena")));
        var rota = $"/api/v1/eventos/inamet/quarentena/{l.Id}/decisao";
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Gestor").PostAsJsonAsync(rota, new { confirmar = true, motivo = "Confirmado." })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await op.PostAsJsonAsync(rota, new { confirmar = true, motivo = "O INAMET confirmou." })).StatusCode);
        Assert.Empty(await Ler<List<LeituraQuarentenaResponse>>(await op.GetAsync("/api/v1/eventos/inamet/quarentena")));
    }
}
