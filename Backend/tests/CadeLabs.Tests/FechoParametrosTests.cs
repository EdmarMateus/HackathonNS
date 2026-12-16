using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Services;

namespace CadeLabs.Tests;

/// <summary>Fecho T4: importação de parâmetros por CSV (prévia/aplicar), pendentes, versões e modelo.</summary>
public class FechoParametrosTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = FechoUtilizadoresCarteiraTests.Json;
    private const string Cab = "codigo,valor,unidade,estado,origem,justificacao,referencia,fonte,vigencia";
    private static readonly string Validade = CodigosParametros.CotacaoValidadeDias;
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync() => await _factory.SemearAsync();
    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Como(string perfil)
    {
        var http = _factory.CreateClient();
        http.DefaultRequestHeaders.Add("X-Demo-Perfil", perfil);
        return http;
    }

    private static MultipartFormDataContent Ficheiro(byte[] bytes, string nome = "parametros.csv", string tipo = "text/csv")
    {
        var form = new MultipartFormDataContent();
        var f = new ByteArrayContent(bytes);
        f.Headers.ContentType = new MediaTypeHeaderValue(tipo);
        form.Add(f, "ficheiro", nome);
        return form;
    }

    private Task<HttpResponseMessage> ImportarAsync(string csv, string modo, string perfil = "Gestor") =>
        Como(perfil).PostAsync($"/api/v1/parametros/importar?modo={modo}", Ficheiro(Encoding.UTF8.GetBytes(csv)));

    private async Task<ParametroActuarialResponse> ParametroAsync(string codigo) =>
        (await Como("Gestor").GetFromJsonAsync<ParametroActuarialResponse>($"/api/v1/parametros/{codigo}", Json))!;

    [Fact]
    public async Task Previa_NaoGrava_EMostraActualNovoEAvisos()
    {
        var antes = await ParametroAsync(Validade);
        var r = await ImportarAsync($"{Cab}\n{Validade},21,dias,Provisorio,NOSSA,Proposta comercial,Ref 1,Tabela NOSSA 2027,2027-01-01", "previa");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var corpo = (await r.Content.ReadFromJsonAsync<ImportacaoParametrosResponse>(Json))!;
        var l = Assert.Single(corpo.Resultado);
        Assert.Equal(("previa", false, true), (corpo.Modo, corpo.Gravado, l.Ok));
        Assert.Equal((antes.Valor, 21m), (l.ValorActual!.Value, l.ValorNovo!.Value));
        var depois = await ParametroAsync(Validade);
        Assert.Equal((antes.Valor, antes.Versao), (depois.Valor, depois.Versao));
    }

    [Fact]
    public async Task Aplicar_TudoOuNada_ECriaVersao()
    {
        var antes = await ParametroAsync(Validade);
        var comErro = $"{Cab}\n{Validade},21,dias,Provisorio,NOSSA,Proposta comercial,,,\nNAO_EXISTE,1,%,Provisorio,NOSSA,J,,,";
        var r1 = await ImportarAsync(comErro, "aplicar");
        Assert.Equal(HttpStatusCode.BadRequest, r1.StatusCode);
        Assert.Equal(antes.Versao, (await ParametroAsync(Validade)).Versao);

        var r2 = await ImportarAsync($"{Cab}\n{Validade},21,dias,Provisorio,NOSSA,Proposta comercial,,Tabela NOSSA 2027,", "aplicar");
        Assert.Equal(HttpStatusCode.OK, r2.StatusCode);
        var depois = await ParametroAsync(Validade);
        Assert.Equal((21m, antes.Versao + 1, "Tabela NOSSA 2027"), (depois.Valor, depois.Versao, depois.Origem));
        var versoes = (await Como("Gestor").GetFromJsonAsync<List<ParametroVersaoResponse>>($"/api/v1/parametros/{Validade}/versoes", Json))!;
        Assert.Equal(depois.Versao, versoes[0].Versao);
    }

    [Theory]
    [InlineData("Oficial", ParametroActuarialService.EstadoSoPorHomologacao)]
    [InlineData("Calibrado", ParametroActuarialService.EstadoSoPorHomologacao)]
    public async Task CsvNaoDefineOficialNemCalibrado(string estado, string codigo)
    {
        var r = await ImportarAsync($"{Cab}\n{Validade},21,dias,{estado},NOSSA,Tabela,Ref,,", "previa");
        var l = Assert.Single((await r.Content.ReadFromJsonAsync<ImportacaoParametrosResponse>(Json))!.Resultado);
        Assert.False(l.Ok);
        Assert.Contains(l.Erros, e => e.StartsWith(codigo));
    }

    [Fact]
    public async Task ProvisorioSemJustificacao_Recusado()
    {
        var r = await ImportarAsync($"{Cab}\n{Validade},21,dias,Provisorio,NOSSA,,,,", "previa");
        var l = Assert.Single((await r.Content.ReadFromJsonAsync<ImportacaoParametrosResponse>(Json))!.Resultado);
        Assert.Contains(l.Erros, e => e.StartsWith(ParametroActuarialService.SemJustificacao));
    }

    [Fact]
    public async Task FicheirosMaliciosos_ZipEBinarioRecusados_FormulaNeutralizada()
    {
        var zip = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        var r1 = await Como("Gestor").PostAsync("/api/v1/parametros/importar?modo=previa", Ficheiro(zip, "p.csv"));
        Assert.Equal(HttpStatusCode.BadRequest, r1.StatusCode);
        var bin = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00, 0x04, 0x00 };
        Assert.Equal(HttpStatusCode.BadRequest, (await Como("Gestor").PostAsync("/api/v1/parametros/importar", Ficheiro(bin, "p.csv"))).StatusCode);

        var r = await ImportarAsync($"{Cab}\n{Validade},21,dias,Provisorio,NOSSA,\"=HYPERLINK(\"\"http://x\"\")\",,,", "aplicar");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var l = Assert.Single((await r.Content.ReadFromJsonAsync<ImportacaoParametrosResponse>(Json))!.Resultado);
        Assert.Contains(l.Avisos!, a => a.StartsWith(CsvParametros.FormulaNeutralizada));
        Assert.StartsWith("'=", (await ParametroAsync(Validade)).Justificacao);

        var muitas = Cab + "\n" + string.Concat(Enumerable.Repeat($"{Validade},21,dias,Provisorio,NOSSA,J,,,\n", CsvParametros.MaxLinhas + 1));
        Assert.Equal(HttpStatusCode.BadRequest, (await ImportarAsync(muitas, "previa")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ImportarAsync($"{Cab}\n", "talvez")).StatusCode);
    }

    [Fact]
    public async Task PendentesResumoEModelo()
    {
        var resumo = (await Como("Gestor").GetFromJsonAsync<ParametrosPendentesResumoResponse>("/api/v1/parametros/pendentes/resumo", Json))!;
        Assert.True(resumo.Total > 0);
        Assert.Equal(resumo.Total, resumo.PorEstado.Values.Sum());
        var modelo = await Como("Gestor").GetAsync("/api/v1/parametros/modelo.csv");
        Assert.Equal("text/csv", modelo.Content.Headers.ContentType!.MediaType);
        var texto = await modelo.Content.ReadAsStringAsync();
        Assert.StartsWith(Cab, texto);
        Assert.Contains(Validade, texto);
    }

    [Fact]
    public async Task Perfis_Operador403_SemToken401()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await ImportarAsync($"{Cab}\n", "previa", "Operador")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Operador").GetAsync("/api/v1/parametros/modelo.csv")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Como("Cliente").GetAsync("/api/v1/parametros/pendentes")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/parametros/pendentes/resumo")).StatusCode);
    }
}
