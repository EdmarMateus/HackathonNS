using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CadeLabs.Tests;

/// <summary>Ficheiros de teste gerados em memória a partir de uma semente (nunca ficheiros de dados no repositório).</summary>
public static class FicheirosTeste
{
    public const string CabecalhoNossa = "Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation";

    /// <summary>Chuva diária plausível: época das chuvas (Nov–Mar) com 55 % de dias de chuva; época seca quase sempre 0.</summary>
    public static decimal Valor(Random r, DateOnly d) =>
        d.Month is 11 or 12 or 1 or 2 or 3
            ? r.NextDouble() < 0.55 ? Math.Round((decimal)(r.Next(1, 600) / 10.0), 1) : 0m
            : r.NextDouble() < 0.04 ? Math.Round((decimal)(r.Next(1, 120) / 10.0), 1) : 0m;

    /// <summary>Série só com data e precipitação (o local vem do formulário).</summary>
    public static byte[] Serie(int semente, DateOnly inicio, int dias)
    {
        var r = new Random(semente);
        var sb = new StringBuilder("Date,Precipitation\n");
        for (var i = 0; i < dias; i++)
        {
            var d = inicio.AddDays(i);
            sb.Append(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
              .Append(Valor(r, d).ToString("0.0", CultureInfo.InvariantCulture)).Append('\n');
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    /// <summary>Formato dos ficheiros da NOSSA, com a estação e as coordenadas em cada linha.</summary>
    public static byte[] SerieNossa(int semente, string estacao, double lat, double lon, DateOnly inicio, int dias)
    {
        var r = new Random(semente);
        var sb = new StringBuilder(CabecalhoNossa).Append('\n');
        var prefixo = $"{estacao},{lat.ToString(CultureInfo.InvariantCulture)},{lon.ToString(CultureInfo.InvariantCulture)},AGO,1200,";
        for (var i = 0; i < dias; i++)
        {
            var d = inicio.AddDays(i);
            sb.Append(prefixo).Append(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
              .Append(Valor(r, d).ToString("0.0", CultureInfo.InvariantCulture)).Append('\n');
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}

public class ApiFactoryImportacao : ApiFactory
{
    public RelogioAjustavel Relogio { get; } = new();
    public int? MaxLinhas { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        if (MaxLinhas is { } m) builder.UseSetting("Importacao:MaxLinhas", m.ToString(CultureInfo.InvariantCulture));
        builder.ConfigureTestServices(s =>
        {
            s.RemoveAll<IClock>();
            s.AddSingleton<IClock>(Relogio);
        });
    }
}

/// <summary>Importação de um ficheiro de cada vez (F1, F2 e F3), pela API, sem rede.</summary>
public class ImportacaoFicheiroTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private readonly ApiFactoryImportacao _factory = new();
    private Guid _fonte;

    public async Task InitializeAsync()
    {
        await _factory.SemearAsync();
        var fontes = (await Como("Gestor").GetFromJsonAsync<List<FonteResponse>>("/api/v1/fontes", Json))!;
        _fonte = fontes.Single(f => f.Codigo == "NOSSA_ESTACOES").Id;
    }
    public Task DisposeAsync() { _factory.Dispose(); return Task.CompletedTask; }

    private HttpClient Como(string? perfil)
    {
        var http = _factory.CreateClient();
        if (perfil is not null) http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        return http;
    }

    private static MultipartFormDataContent Formulario(Guid fonte, byte[]? ficheiro, string? provincia, string? municipio,
        double? lat = null, double? lon = null, byte[]? segundo = null, string nome = "serie.csv")
    {
        var f = new MultipartFormDataContent { { new StringContent(fonte.ToString()), "fonteId" } };
        if (provincia is not null) f.Add(new StringContent(provincia), "provincia");
        if (municipio is not null) f.Add(new StringContent(municipio), "municipio");
        if (lat is { } la) f.Add(new StringContent(la.ToString(CultureInfo.InvariantCulture)), "latitude");
        if (lon is { } lo) f.Add(new StringContent(lo.ToString(CultureInfo.InvariantCulture)), "longitude");
        if (ficheiro is not null) f.Add(new ByteArrayContent(ficheiro), "ficheiro", nome);
        if (segundo is not null) f.Add(new ByteArrayContent(segundo), "ficheiro", "outro.csv");
        return f;
    }

    private async Task<HttpResponseMessage> Enviar(string perfil, byte[]? ficheiro, string? provincia = "Huila", string? municipio = "Mapunda",
        double? lat = null, double? lon = null, byte[]? segundo = null) =>
        await Como(perfil).PostAsync("/api/v1/ficheiros-dados", Formulario(_fonte, ficheiro, provincia, municipio, lat, lon, segundo));

    private static async Task<T> Ler<T>(HttpResponseMessage r, HttpStatusCode esperado = HttpStatusCode.OK)
    {
        var corpo = await r.Content.ReadAsStringAsync();
        Assert.True(r.StatusCode == esperado, $"{(int)r.StatusCode}: {corpo}");
        return JsonSerializer.Deserialize<T>(corpo, Json)!;
    }

    private static async Task<string> Codigo(HttpResponseMessage r) =>
        JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("codigo").GetString()!;

    private async Task<AceitacaoLoteResponse> Aceitar(Guid lote, string perfil = "Gestor") =>
        await Ler<AceitacaoLoteResponse>(await Como(perfil).PostAsync($"/api/v1/lotes/{lote}/aceitar", null));

    // ------------------------------------------------------------------------------------------------------------------ F1 --

    [Theory]
    [InlineData("POST", "/api/v1/lotes/pacote")]
    [InlineData("GET", "/api/v1/pacotes/00000000-0000-0000-0000-000000000001/resumo")]
    [InlineData("POST", "/api/v1/pacotes/00000000-0000-0000-0000-000000000001/aceitar")]
    [InlineData("POST", "/api/v1/observacoes/importar-massa")]
    public async Task EntradaEmMassa_DesligadaPorOmissao_410_Depois401E403(string metodo, string url)
    {
        HttpRequestMessage Pedido() => new(new HttpMethod(metodo), url) { Content = metodo == "POST" ? new ByteArrayContent([1, 2, 3]) : null };
        var r = await Como("Gestor").SendAsync(Pedido());
        Assert.Equal(HttpStatusCode.Gone, r.StatusCode);
        Assert.Equal("IMPORTACAO_EM_MASSA_DESACTIVADA", await Codigo(r));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Como(null).SendAsync(Pedido())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente").SendAsync(Pedido())).StatusCode);
    }

    [Fact]
    public async Task Swagger_SemAEntradaEmMassa_ComOFormulario()
    {
        using var f = new ApiFactory().WithWebHostBuilder(b => b.UseSetting("Swagger:Enabled", "true"));
        var doc = JsonDocument.Parse(await f.CreateClient().GetStringAsync("/swagger/v1/swagger.json")).RootElement.GetProperty("paths");
        Assert.False(doc.TryGetProperty("/api/v1/lotes/pacote", out _));
        Assert.False(doc.TryGetProperty("/api/v1/observacoes/importar-massa", out _));
        Assert.False(doc.TryGetProperty("/api/v1/pacotes/{id}/resumo", out _));
        Assert.True(doc.TryGetProperty("/api/v1/ficheiros-dados", out _));
        Assert.True(doc.TryGetProperty("/api/v1/lotes/{id}/aceitar", out _)); // a maquinaria de lotes continua no contrato
    }

    // ------------------------------------------------------------------------------------------------------------------ F2 --

    [Fact]
    public async Task Perfis_401_403_EOperadorPode()
    {
        var f = FicheirosTeste.Serie(1, new DateOnly(2000, 1, 1), 60);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Como(null).PostAsync("/api/v1/ficheiros-dados", Formulario(_fonte, f, "Huila", "Mapunda"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Enviar("Cliente", f)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Enviar("Inspector", f)).StatusCode);
        var p = await Ler<PreviaFicheiroDadosResponse>(await Enviar("Operador", f));
        Assert.Equal(EstadoLote.Validado, p.EstadoLote);
    }

    [Fact]
    public async Task Erros_DoFormulario_ComCodigos()
    {
        var f = FicheirosTeste.Serie(2, new DateOnly(2000, 1, 1), 30);
        var r = await Enviar("Gestor", f, provincia: "Atlantida");
        Assert.Equal((HttpStatusCode.BadRequest, "PROVINCIA_INVALIDA"), (r.StatusCode, await Codigo(r)));
        r = await Enviar("Gestor", f, municipio: "   ");
        Assert.Equal((HttpStatusCode.BadRequest, "MUNICIPIO_OBRIGATORIO"), (r.StatusCode, await Codigo(r)));
        r = await Enviar("Gestor", f, segundo: f);
        Assert.Equal((HttpStatusCode.BadRequest, "FICHEIRO_UNICO"), (r.StatusCode, await Codigo(r)));
        r = await Enviar("Gestor", Encoding.UTF8.GetBytes("Dia;Chuva;Notas\n01/01/2000;3;ok\n"));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "FORMATO_NAO_RECONHECIDO"), (r.StatusCode, await Codigo(r)));
        var erros = JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.GetProperty("errors");
        Assert.Contains("Chuva", erros.GetProperty("colunasEncontradas").EnumerateArray().Select(x => x.GetString()));
        Assert.NotEmpty(erros.GetProperty("camposEsperados").EnumerateArray());
        r = await Enviar("Gestor", Encoding.UTF8.GetBytes("Date,Precipitation\n2000-01-01,=1+1\n"));
        Assert.Equal((HttpStatusCode.BadRequest, "FICHEIRO_COM_FORMULAS"), (r.StatusCode, await Codigo(r)));
        Assert.Equal(HttpStatusCode.BadRequest, (await Enviar("Gestor", [0x50, 0x4B, 0x03, 0x04, 0, 0, 0, 0, 1, 2, 3])).StatusCode); // zip
        Assert.Equal(HttpStatusCode.BadRequest, (await Enviar("Gestor", [0, 1, 2, 3, 0, 0, 0, 255, 254, 0])).StatusCode);         // binário
        r = await Enviar("Gestor", f, lat: -14.9);
        Assert.Equal((HttpStatusCode.BadRequest, "COORDENADAS_INCOMPLETAS"), (r.StatusCode, await Codigo(r)));
    }

    [Fact]
    public async Task FicheiroDemasiadoGrande_413()
    {
        await using var pequeno = new ApiFactoryImportacao { MaxLinhas = 100 };
        await pequeno.SemearAsync();
        var http = pequeno.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", "Gestor");
        var r = await http.PostAsync("/api/v1/ficheiros-dados",
            Formulario(_fonte, FicheirosTeste.Serie(3, new DateOnly(2000, 1, 1), 101), "Huila", "Mapunda"));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, r.StatusCode);
        Assert.Equal("FICHEIRO_DEMASIADO_GRANDE", await Codigo(r));
        Assert.Contains("um ficheiro de cada vez", await r.Content.ReadAsStringAsync());
    }

    // ------------------------------------------------------------------------------------------------------------------ F3 --

    [Fact]
    public async Task LocalNovo_CoordenadasAproximadas_PorValidar_ESeriesAcrescentadas()
    {
        var a = FicheirosTeste.Serie(10, new DateOnly(1991, 1, 1), 400);
        var p = await Ler<PreviaFicheiroDadosResponse>(await Enviar("Gestor", a, "Huila", "càcônda"));
        Assert.True(p.Local.CriadoAgora);
        Assert.True(p.Local.CoordenadasAproximadas);
        Assert.Equal(OrigemCoordenadas.CentroideProvincia, p.Local.OrigemCoordenadas);
        Assert.Equal("nossa_serie_csv", p.Formato);
        Assert.Equal(400, p.Ficheiro.Linhas);
        Assert.Equal(new DateOnly(1991, 1, 1), p.Periodo!.Inicio);
        Assert.Equal(400, p.Resumo.Validas + p.Resumo.Suspeitas + p.Resumo.Rejeitadas + p.Resumo.EmFalta);
        Assert.Equal(0, p.Resumo.DuplicadasIgnoradas + p.Resumo.ConflitosEmQuarentena);
        Assert.Contains(p.Avisos, x => x.StartsWith("COORDENADAS_APROXIMADAS"));
        Assert.True(p.PodeAceitar);

        var ac = await Aceitar(p.LoteId);
        Assert.Equal(400, ac.Ingestao.Gravadas);
        Assert.NotNull(ac.TrabalhoId);
        Assert.NotNull(ac.CoberturaProvincia);
        Assert.Contains("por validar", ac.CoberturaProvincia!.Explicacao); // coordenadas aproximadas: nunca validada sozinha

        // Mesmo município escrito de outra maneira (acentos, maiúsculas, espaços): o mesmo local; a série acrescenta-se.
        var b = FicheirosTeste.Serie(11, new DateOnly(1992, 2, 5), 200);
        var p2 = await Ler<PreviaFicheiroDadosResponse>(await Enviar("Operador", b, "Huila", "  CACONDA "));
        Assert.False(p2.Local.CriadoAgora);
        Assert.Equal(p.Local.Codigo, p2.Local.Codigo);
        Assert.NotNull(p2.Local.Id);
        var ac2 = await Aceitar(p2.LoteId, "Operador");
        Assert.Equal(200, ac2.Ingestao.Gravadas);
        Assert.Equal(0, ac2.Ingestao.LocaisCriados);

        var locais = (await Como("Gestor").GetFromJsonAsync<List<LocalObservacaoResponse>>("/api/v1/locais-observacao", Json))!;
        var local = locais.Single(l => l.Codigo == p.Local.Codigo);
        Assert.Equal(EstadoLocalObservacao.PorValidar, local.Estado);
        Assert.Equal(Provincia.Huila, local.Provincia);

        // Auditoria da prévia e da aceitação.
        var aud = await Ler<List<RegistoAuditoriaResponse>>(await Como("Gestor").GetAsync("/api/v1/auditoria?entidade=LoteImportacao&limit=200"));
        Assert.Contains(aud, x => x.Accao == "PreverFicheiroDados" && x.EntidadeId == p.LoteId);
        Assert.Contains(aud, x => x.Accao == "AceitarLote" && x.EntidadeId == p.LoteId);
    }

    [Fact]
    public async Task MesmoFicheiroDuasVezes_JaImportado_SemEfeito()
    {
        var a = FicheirosTeste.Serie(20, new DateOnly(1995, 1, 1), 120);
        var p = await Ler<PreviaFicheiroDadosResponse>(await Enviar("Gestor", a, "CuanzaSul", "Calulo"));
        await Aceitar(p.LoteId);
        var p2 = await Ler<PreviaFicheiroDadosResponse>(await Enviar("Gestor", a, "CuanzaSul", "Calulo"));
        Assert.True(p2.JaImportado);
        Assert.False(p2.PodeAceitar);
        Assert.Equal(p.LoteId, p2.LoteId);
        var ac = await Aceitar(p2.LoteId);
        Assert.True(ac.JaImportado);
        Assert.Equal(0, ac.Ingestao.Gravadas);
        // O mesmo ficheiro para outro local: recusado.
        var r = await Enviar("Gestor", a, "CuanzaSul", "Gabela");
        Assert.Equal((HttpStatusCode.Conflict, "FICHEIRO_JA_IMPORTADO_NOUTRO_LOCAL"), (r.StatusCode, await Codigo(r)));
    }

    [Fact]
    public async Task Sobreposicao_ComValoresDiferentes_VaiParaAQuarentena()
    {
        var a = FicheirosTeste.Serie(30, new DateOnly(1993, 1, 1), 200);
        await Aceitar((await Ler<PreviaFicheiroDadosResponse>(await Enviar("Gestor", a, "CuanzaSul", "Cela"))).LoteId);
        var b = FicheirosTeste.Serie(31, new DateOnly(1993, 3, 1), 200); // sobrepõe Março–Julho com outros valores
        var p = await Ler<PreviaFicheiroDadosResponse>(await Enviar("Gestor", b, "CuanzaSul", "Céla"));
        Assert.True(p.Resumo.ConflitosEmQuarentena > 0, $"conflitos: {p.Resumo.ConflitosEmQuarentena}");
        Assert.True(p.Resumo.DuplicadasIgnoradas > 0); // os zeros da época seca coincidem
        var ac = await Aceitar(p.LoteId);
        Assert.True(ac.Ingestao.EmQuarentena > 0);
        var conflitos = await Como("Gestor").GetStringAsync("/api/v1/qualidade/conflitos");
        Assert.Contains("Pendente", conflitos);
    }

    [Fact]
    public async Task FicheiroComEstacao_DeOutraProvincia_AvisoNaoBloqueia()
    {
        // Coordenadas da Huíla num formulário que diz Icolo e Bengo: a coluna da estação manda; só aviso.
        var f = FicheirosTeste.SerieNossa(40, "MAPUNDA", -14.92, 13.52, new DateOnly(1998, 1, 1), 90);
        var p = await Ler<PreviaFicheiroDadosResponse>(await Enviar("Gestor", f, "IcoloEBengo", "Zango"));
        Assert.Equal("nossa_estacao_csv", p.Formato);
        Assert.Equal("MAPUNDA", p.Local.Nome);
        Assert.False(p.Local.CoordenadasAproximadas);
        Assert.Contains(p.Avisos, x => x.StartsWith("COORDENADA_FORA_DA_PROVINCIA") || x.StartsWith("PROVINCIA_DUVIDOSA"));
        Assert.True(p.PodeAceitar);
    }

    [Fact]
    public async Task GestorComCoordenadas_SerieLonga_ProvinciaSobeParaEstacaoParcial()
    {
        // 12 700 dias (cerca de 35 anos) em Icolo e Bengo, que começa sem estação (Sem dados ou Só grelha).
        var f = FicheirosTeste.Serie(50, new DateOnly(1991, 1, 1), 12_700);
        var p = await Ler<PreviaFicheiroDadosResponse>(await Enviar("Gestor", f, "IcoloEBengo", "Quiminha", -8.98, 13.78));
        Assert.True(p.CoberturaProvincia.EstadoActual < EstadoCobertura.EstacaoParcial, p.CoberturaProvincia.EstadoActual.ToString());
        Assert.Equal(EstadoCobertura.EstacaoParcial, p.CoberturaProvincia.EstadoEstimado);
        Assert.False(string.IsNullOrEmpty(p.CoberturaProvincia.CorTokenEstimado));
        Assert.Equal(12_700, p.Ficheiro.Linhas);

        var ac = await Aceitar(p.LoteId);
        Assert.Equal(p.CoberturaProvincia.EstadoActual, ac.CoberturaProvincia!.EstadoActual);
        Assert.Equal(EstadoCobertura.EstacaoParcial, ac.CoberturaProvincia.EstadoEstimado);
        var zona = (await Como("Operador").GetFromJsonAsync<ZonaCoberturaResponse>("/api/v1/cobertura/zonas/IcoloEBengo", Json))!;
        Assert.Equal(EstadoCobertura.EstacaoParcial, zona.Estado);
    }

    [Fact]
    public async Task PreviaExpirada_409_ERejeitar()
    {
        var p = await Ler<PreviaFicheiroDadosResponse>(await Enviar("Gestor", FicheirosTeste.Serie(60, new DateOnly(2001, 1, 1), 50), "CuanzaSul", "Mussende"));
        _factory.Relogio.AgoraUtc = _factory.Relogio.AgoraUtc.AddHours(25);
        var r = await Como("Gestor").PostAsync($"/api/v1/lotes/{p.LoteId}/aceitar", null);
        Assert.Equal((HttpStatusCode.Conflict, "PREVIA_EXPIRADA"), (r.StatusCode, await Codigo(r)));

        var outra = await Ler<PreviaFicheiroDadosResponse>(await Enviar("Gestor", FicheirosTeste.Serie(61, new DateOnly(2001, 1, 1), 50), "CuanzaSul", "Mussende"));
        var rej = await Como("Operador").PostAsJsonAsync($"/api/v1/lotes/{outra.LoteId}/rejeitar", new { motivo = "Estação errada." });
        Assert.Equal(HttpStatusCode.OK, rej.StatusCode);
        var aud = await Ler<List<RegistoAuditoriaResponse>>(await Como("Gestor").GetAsync("/api/v1/auditoria?entidade=LoteImportacao&limit=200"));
        Assert.Contains(aud, x => x.Accao == "RejeitarLote" && x.EntidadeId == outra.LoteId);
    }
}
