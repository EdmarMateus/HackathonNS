using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>
/// Fecho dos dados (D11): as 10 "Demonstrações Obrigatórias" do enunciado do hackathon (Hackathon Nossa Seguros 3.ª edição), uma a uma
/// pela API (BD em memória, sem rede). Matriz em docs/requisitos-nossa.md.
/// </summary>
public class DemonstracoesObrigatoriasTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        await CoberturaTeste.EstacaoHuilaAsync(_factory);
    }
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

    private async Task<Guid> AgricultorDe(ApoliceResponse a)
    {
        var gestor = Como("Gestor");
        var parcela = await Ler<ParcelaResponse>(await gestor.GetAsync($"/api/v1/parcelas/{a.ParcelaId}"));
        return (await Ler<FazendaResponse>(await gestor.GetAsync($"/api/v1/fazendas/{parcela.FazendaId}"))).AgricultorId;
    }

    private async Task<DemoFluxoResponse> Fluxo(string cenario) =>
        await Ler<DemoFluxoResponse>(await Como("Gestor").PostAsync($"/api/v1/demo/fluxo/{cenario}", null));

    /// <summary>Demonstrações 1 a 4: cliente e localização, simulação, aceitação e pagamento do prémio, apólice digital.</summary>
    [Fact]
    public async Task Demo1a4_Cliente_Simulacao_Aceitacao_Apolice()
    {
        var gestor = Como("Gestor");
        // 1. Cliente fictício e localização (GPS).
        var ag = await Ler<AgricultorResponse>(await gestor.PostAsJsonAsync("/api/v1/agricultores",
            new { nome = "[DEMO] Maria Kalandula", email = "demo1@exemplo.ao", nif = "009000777LA041", telefone = "923000777" }), HttpStatusCode.Created);
        var fz = await Ler<FazendaResponse>(await gestor.PostAsJsonAsync("/api/v1/fazendas", new
        {
            agricultorId = ag.Id, nome = "Lavra da Maria", areaHectares = 4m,
            localizacao = new { provincia = "Huila", municipio = "Chipindo", latitude = -14.12, longitude = 16.43, origem = "Gps" }
        }), HttpStatusCode.Created);
        var pc = await Ler<ParcelaResponse>(await gestor.PostAsJsonAsync("/api/v1/parcelas",
            new { fazendaId = fz.Id, nome = "Milho", cultura = "Milho", areaHectares = 2m }), HttpStatusCode.Created);

        // 2. Simulação: cobertura, prémio e indemnização possível por nível (limite, % do capital, AOA).
        var cliente = Como("Cliente", ag.Id);
        var cot = await Ler<CotacaoResponse>(await cliente.PostAsJsonAsync("/api/v1/cotacoes", new { parcelaId = pc.Id }));
        Assert.True(cot.Elegivel, string.Join("; ", cot.MotivosRecusa));
        Assert.NotNull(cot.Premio);
        Assert.Equal(6, cot.Limites.Count); // seca e excesso, três níveis cada
        Assert.All(cot.Limites, n => Assert.Equal(Math.Round(cot.Capital * n.IndemnizacaoPct / 100m, 2), n.ValorAoa));
        Assert.Equal(Math.Round(cot.NormalMm!.Value * 0.45m, 0), Math.Round(cot.Limites.Single(n => n.Nome == "Seca severa").LimiteMm, 0));
        Assert.Contains("anos com dados teria recebido algo", cot.Risco!.Frase);
        Assert.Equal("sugerido pelo sistema", cot.Referencia!.Sugestao);

        // 3. Aceitar as condições e simular o pagamento do prémio.
        var prop = await Ler<PropostaResponse>(await cliente.PostAsJsonAsync("/api/v1/propostas", new { parcelaId = pc.Id }),
            HttpStatusCode.Created);
        await Ler<PropostaResponse>(await cliente.PostAsJsonAsync($"/api/v1/propostas/{prop.Id}/aceitar", new { aceitoCondicoes = true }));
        await VistoriaTeste.AprovarAsync(_factory, prop.Id); // a fazenda é validada presencialmente antes do pagamento
        var pag = await Ler<PagamentoPremioResponse>(await cliente.PostAsync($"/api/v1/propostas/{prop.Id}/pagamento", null));
        await Ler<PagamentoPremioResponse>(await gestor.PostAsync($"/api/v1/pagamentos-premio/{pag.Id}/simular-confirmacao", null));

        // 4. Emitir e consultar a apólice digital (o cliente vê a sua).
        var apolice = await Ler<ApoliceResponse>(await gestor.PostAsync($"/api/v1/propostas/{prop.Id}/emitir", null));
        Assert.Matches(@"^NS-\d{4}-\d{6}$", apolice.Numero);
        var vista = await Ler<ApoliceResponse>(await cliente.GetAsync($"/api/v1/apolices/{apolice.Id}"));
        Assert.Equal(apolice.Numero, vista.Numero);
        // Outro cliente não vê a apólice (404, não 403: não revela que existe).
        Assert.Equal(HttpStatusCode.NotFound, (await Como("Cliente", Guid.NewGuid()).GetAsync($"/api/v1/apolices/{apolice.Id}")).StatusCode);
    }

    /// <summary>Demonstração 5: dado climático externo recebido (INAMET) e guardado com fonte, data e localização.</summary>
    [Fact]
    public async Task Demo5_DadoClimaticoExterno()
    {
        var r = await Ler<IngestaoResponse>(await Como("Operador").PostAsJsonAsync("/api/v1/eventos/inamet/chuva", new
        {
            fonteTipo = "CHIRPS_GRADE", fonteId = "-14.925,13.475", data = new DateOnly(2026, 1, 12), milimetros = 4.5m, idExterno = "DEMO5-1"
        }));
        Assert.False(r.Duplicado);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente", Guid.NewGuid()).PostAsJsonAsync("/api/v1/eventos/inamet/chuva",
            new { fonteTipo = "CHIRPS_GRADE", fonteId = "-14.925,13.475", data = new DateOnly(2026, 1, 12), milimetros = 4.5m })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().PostAsJsonAsync("/api/v1/eventos/inamet/chuva", new { })).StatusCode);
    }

    /// <summary>Demonstrações 6, 7, 8 e 9: sem activação e com activação; indemnização automática; pagamento e notificação; evidência no painel.</summary>
    [Fact]
    public async Task Demo6a9_SemEComActivacao_Indemnizacao_Pagamento_Evidencia()
    {
        // 6. Sem activação: 95 % da normal → nenhum nível → sem indemnização.
        var sem = await Fluxo("SemActivacao");
        Assert.Null(sem.Evento.Nivel);
        Assert.Equal(0m, sem.Evento.ValorCalculado);
        Assert.NotEqual(EstadoEventoSinistro.Pago, sem.Evento.Estado);

        // 6, 7 e 8. Com activação: 55 % da normal → seca moderada → 50 % do capital, aprovado automaticamente, pago (simulação).
        var seca = await Fluxo("Seca");
        Assert.Equal(2, seca.Evento.Nivel);
        Assert.Equal(seca.Apolice.Capital / 2, seca.Evento.ValorCalculado);
        Assert.Equal(EstadoEventoSinistro.Pago, seca.Evento.Estado);
        Assert.NotNull(seca.Evento.ReferenciaPagamento);
        var agricultor = await AgricultorDe(seca.Apolice);
        var notas = await Ler<List<NotificacaoResponse>>(await Como("Gestor").GetAsync($"/api/v1/notificacoes?agricultorId={agricultor}"));
        Assert.NotEmpty(notas);

        // 9. Evento, regra aplicada e evidência no painel da NOSSA.
        var gestor = Como("Gestor");
        var ev = await Ler<EvidenciaEventoResponse>(await gestor.GetAsync($"/api/v1/eventos/{seca.Evento.Id}/evidencia"));
        Assert.Equal(seca.Apolice.Numero, ev.ApoliceNumero);
        Assert.Equal(55m, ev.PctNormal);
        Assert.Equal("demonstracao", ev.OrigemDados); // dados da demonstração ficam marcados
        Assert.NotEmpty(ev.Passos);
        Assert.Contains(ev.Auditoria, a => a.Accao == "GerarEventoSinistro");
        Assert.Contains(ev.Auditoria, a => a.Accao == "PagarEventoSinistro");
        var painel = await Ler<EcraPainelGestorResponse>(await gestor.GetAsync("/api/v1/ecras/painel-gestor"));
        Assert.NotNull(painel.Exposicao);
        Assert.True(painel.Exposicao!.ApolicesActivas >= 2);
        Assert.True(painel.Exposicao.CapitalExpostoAoa > 0);
        Assert.Equal(painel.Exposicao.CapitalExpostoAoa, painel.Exposicao.PerdaMaximaAoa); // nível 3 = 100 % do capital
        Assert.NotNull(painel.Indicadores);

        // Evidência: 401 sem sessão, 403 para o cliente, 404 para um evento que não existe.
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync($"/api/v1/eventos/{seca.Evento.Id}/evidencia")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente", agricultor).GetAsync($"/api/v1/eventos/{seca.Evento.Id}/evidencia")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await gestor.GetAsync($"/api/v1/eventos/{Guid.NewGuid()}/evidencia")).StatusCode);
    }

    /// <summary>Demonstração 10: evento duplicado e falha de dados.</summary>
    [Fact]
    public async Task Demo10_EventoDuplicado_EFalhaDeDados()
    {
        var dup = await Fluxo("EventoDuplicado");
        Assert.True(dup.Evento.Duplicado);
        var lista = await Ler<List<EventoSinistroResponse>>(await Como("Gestor").GetAsync($"/api/v1/eventos/sinistros?apoliceId={dup.Apolice.Id}"));
        Assert.Single(lista);

        var falha = await Fluxo("FalhaDeDados");
        Assert.Equal(EstadoEventoSinistro.EmRevisao, falha.Evento.Estado);
        Assert.Contains(falha.Evento.Motivos, m => m.Contains("8 dias seguidos"));
        Assert.Null(falha.Evento.PagoEm);
        var painel = await Ler<EcraPainelGestorResponse>(await Como("Gestor").GetAsync("/api/v1/ecras/painel-gestor"));
        Assert.Contains(painel.EventosEmRevisao, e => e.Id == falha.Evento.Id);
        var pedidos = await Ler<List<PedidoDuplicadoResponse>>(await Como("Gestor").GetAsync("/api/v1/eventos/duplicados"));
        Assert.Contains(pedidos, p => p.EventoId == dup.Evento.Id);
    }

    /// <summary>D11 b: dois pedidos de geração ao mesmo tempo dão um só evento (o segundo devolve o primeiro, Duplicado).</summary>
    [Fact]
    public async Task GeracaoConcorrente_UmSoEvento()
    {
        var (_, _, apolice) = await _factory.EmitirDemoAsync(terminada: true, ano: 2020); // terminada, com a série CHIRPS completa, e ainda sem evento
        var pedido = new { apoliceId = apolice.Id };
        var tarefas = Enumerable.Range(0, 8).Select(_ => Como("Gestor").PostAsJsonAsync("/api/v1/eventos/gerar", pedido)).ToArray();
        var respostas = await Task.WhenAll(tarefas);
        var eventos = new List<EventoSinistroResponse>();
        foreach (var r in respostas) eventos.Add(await Ler<EventoSinistroResponse>(r));
        Assert.Single(eventos.Select(e => e.Id).Distinct());
        Assert.Equal(7, eventos.Count(e => e.Duplicado));
        var lista = await Ler<List<EventoSinistroResponse>>(await Como("Gestor").GetAsync($"/api/v1/eventos/sinistros?apoliceId={apolice.Id}"));
        Assert.Single(lista);
    }

    /// <summary>D11 b: o ciclo automático é idempotente; 401 e 403 no endpoint manual do ciclo.</summary>
    [Fact]
    public async Task GeracaoAutomatica_Idempotente()
    {
        await Fluxo("Seca");
        using (var s = _factory.Services.CreateScope())
        {
            var auto = s.ServiceProvider.GetRequiredService<IEventosAutomaticosService>();
            var c1 = await auto.CicloAsync(CancellationToken.None);
            var c2 = await auto.CicloAsync(CancellationToken.None);
            Assert.Equal(0, c2.Gerados); // repetir nunca gera de novo
            Assert.Equal(c1.JanelasFechadas, c2.JanelasFechadas);
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().PostAsync("/api/v1/eventos/gerar-automatico", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente", Guid.NewGuid()).PostAsync("/api/v1/eventos/gerar-automatico", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Inspector").PostAsync("/api/v1/eventos/gerar-automatico", null)).StatusCode);
        var r = await Ler<CicloGeracaoResponse>(await Como("Operador").PostAsync("/api/v1/eventos/gerar-automatico", null));
        Assert.Equal(0, r.Gerados);
    }

    /// <summary>D11 f: todas as operações de pagamento ficam na auditoria (prémio e indemnização: ordem e confirmação).</summary>
    [Fact]
    public async Task Pagamentos_Auditados()
    {
        var seca = await Fluxo("Seca");
        var aud = await Ler<List<RegistoAuditoriaResponse>>(await Como("Gestor").GetAsync("/api/v1/auditoria?limit=500"));
        var accoes = aud.Select(a => a.Accao).ToHashSet();
        Assert.Contains("ConfirmarPagamentoPremio", accoes);
        Assert.Contains("PagarEventoSinistro", accoes);
        // Ordem de pagamento e confirmação: duas entradas PagarEventoSinistro do mesmo evento.
        Assert.Equal(2, aud.Count(a => a.EntidadeId == seca.Evento.Id && a.Accao == "PagarEventoSinistro"));
    }
}
