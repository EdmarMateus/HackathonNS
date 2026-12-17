using System.Text.Json;
using System.Text.RegularExpressions;
using CadeLabs.Application.Adapters;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Contratos;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Infrastructure.Adapters;

namespace CadeLabs.Tests;

/// <summary>
/// Testes de contrato por adaptador: cada ficheiro de exemplo em Contratos/ tem o resultado esperado ao lado.
/// O adaptador lê, o esquema observacao_v1 valida, e o resultado normalizado tem de ser exactamente o esperado.
/// </summary>
public class ContratosAdaptadoresTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Forma comparável de uma observação normalizada (decimal compara 12.5 = 12.50).</summary>
    public record Esperada(string Fonte, string VersaoConjunto, string LocalTipo, string LocalCodigo, double Latitude, double Longitude,
        double? Altitude, string Inicio, string Fim, string Granularidade, decimal? Milimetros, string Qualidade, string HashBruto,
        string DataInicio, string DataFim);

    private static string Ficheiro(string nome) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Contratos", nome));

    private static List<Esperada> EsperadoDe(string nome) => JsonSerializer.Deserialize<List<Esperada>>(Ficheiro(nome), Json)!;

    private static Esperada Comparavel(ObservacaoContrato o) => new(o.Fonte, o.VersaoConjunto, o.Local.Tipo.ToString(), o.Local.Codigo,
        o.Local.Latitude, o.Local.Longitude, o.Local.Altitude, ContratoObservacaoV1.Formatar(o.InicioUtc), ContratoObservacaoV1.Formatar(o.FimUtc),
        o.Granularidade.ToString(), o.Milimetros, o.Qualidade.ToString(), o.HashBruto, o.DataInicio.ToString("yyyy-MM-dd"), o.DataFim.ToString("yyyy-MM-dd"));

    /// <summary>O que o serviço de ingestão faz antes das regras: ler com o adaptador e validar cada documento no contrato.</summary>
    private static (List<ObservacaoContrato> Obs, Dictionary<string, string[]> Erros) LerEValidar(LeituraFonte leitura)
    {
        var contrato = ContratoV1Teste.Contratos().Obter(leitura.Contrato);
        var erros = leitura.Erros.ToDictionary(e => e.Key, e => e.Value);
        var obs = new List<ObservacaoContrato>();
        foreach (var d in leitura.Documentos)
        {
            var (o, e) = contrato.Converter(d);
            foreach (var (k, v) in e) erros[k] = v;
            if (o is not null) obs.Add(o);
        }
        return (obs, erros);
    }

    [Theory]
    [InlineData("importador_v1_valido.csv")]
    [InlineData("importador_v1_valido.json")]
    public async Task ImportadorFicheiro_CsvEJsonDaoOResultadoEsperado(string exemplo)
    {
        var leitura = await new ImportadorFicheiroAdapter(new OpcoesObservacoes()).LerAsync(new PedidoLeitura(null, Ficheiro(exemplo)), CancellationToken.None);
        var (obs, erros) = LerEValidar(leitura);

        Assert.Empty(erros);
        Assert.Equal("observacao_v1", leitura.Contrato);
        Assert.Equal(EsperadoDe("importador_v1.esperado.json"), obs.Select(Comparavel).ToList());
    }

    [Fact]
    public async Task ImportadorFicheiro_LinhasInvalidasDaoOsCodigosEsperados()
    {
        var leitura = await new ImportadorFicheiroAdapter(new OpcoesObservacoes()).LerAsync(
            new PedidoLeitura(null, Ficheiro("importador_v1_invalido.csv")), CancellationToken.None);
        var (obs, erros) = LerEValidar(leitura);
        var esperado = JsonSerializer.Deserialize<Dictionary<string, string>>(Ficheiro("importador_v1_invalido.esperado.json"))!
            .Where(e => !e.Key.StartsWith('_'));

        Assert.Empty(obs);
        foreach (var (chave, codigo) in esperado)
        {
            Assert.True(erros.ContainsKey(chave), $"Falta o erro em \"{chave}\". Erros: {string.Join(" | ", erros.Keys)}");
            Assert.Contains(erros[chave], m => m.StartsWith(codigo));
        }
    }

    [Fact]
    public async Task FonteSimulada_ComConfigJsonDaOResultadoEsperado()
    {
        var fonte = new FonteDados { Codigo = "SIMULADA", TipoAdapter = FonteSimuladaAdapter.Chave, ConfigJson = Ficheiro("fonte_simulada.config.json") };
        var lubango = new LocalObservacao { Codigo = "INAMET-LUBANGO", Tipo = TipoLocalObservacao.Estacao, Latitude = -14.9177, Longitude = 13.4925 };

        var leitura = await new FonteSimuladaAdapter(new OpcoesFonteSimulada())
            .LerAsync(new PedidoLeitura(fonte, null, lubango, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)), CancellationToken.None);
        var (obs, erros) = LerEValidar(leitura);

        Assert.Empty(erros);
        Assert.Equal(EsperadoDe("fonte_simulada.esperado.json"), obs.Select(Comparavel).ToList());
    }

    [Fact]
    public async Task FonteSimulada_SemConfigJsonUsaOsCenariosDaDemo()
    {
        var lubango = new LocalObservacao { Codigo = "INAMET-LUBANGO", Tipo = TipoLocalObservacao.Estacao, Latitude = -14.9177, Longitude = 13.4925 };
        var leitura = await new FonteSimuladaAdapter(new OpcoesFonteSimulada())
            .LerAsync(new PedidoLeitura(null, null, lubango, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)), CancellationToken.None);
        var (obs, erros) = LerEValidar(leitura);

        Assert.Empty(erros);
        Assert.Equal(30, obs.Count);
        Assert.Equal(74m, obs.Sum(o => o.Milimetros)); // Fase 1 da demo: 74 mm
    }

    [Fact]
    public void EsquemaEmbutido_EOMesmoDeDocsContratos()
    {
        var docs = Path.Combine(Raiz(), "docs", "contratos", "observacao_v1.json");
        Assert.Equal(File.ReadAllText(docs), ContratoObservacaoV1.TextoEsquema("observacao_v1"));
    }

    [Fact]
    public void ContratoDesconhecido_ERecusadoComCodigo()
    {
        var ex = Assert.Throws<ValidacaoException>(() => ContratoV1Teste.Contratos().Obter("observacao_v9"));
        Assert.Equal("CONTRATO_DESCONHECIDO", ex.Codigo);
    }

    [Fact]
    public void AdapterFactory_ResolvePelaChaveESemIfPorFonte()
    {
        var fabrica = ContratoV1Teste.Adaptadores();
        Assert.IsType<ImportadorFicheiroAdapter>(fabrica.Criar(new FonteDados { Codigo = "QUALQUER", TipoAdapter = "importadorficheiro" }));
        Assert.IsType<FonteSimuladaAdapter>(fabrica.Criar(new FonteDados { Codigo = "OUTRA", TipoAdapter = "FonteSimulada" }));
        Assert.Equal("ADAPTADOR_DESCONHECIDO", Assert.Throws<ValidacaoException>(() => fabrica.Criar("Inexistente")).Codigo);
        Assert.Equal("ADAPTADOR_EM_FALTA", Assert.Throws<ValidacaoException>(() => fabrica.Criar(new FonteDados { Codigo = "X" })).Codigo);
    }

    /// <summary>
    /// Regra 17 em todo o código (F5): nenhum código de fonte escrito à mão fora de catálogos (Domain/Catalogos, enums), configuração
    /// (Application/Configuracao), seed e migrações. FonteChuvaMapper é o catálogo dos valores do contrato antigo (fonteTipo).
    /// </summary>
    [Fact]
    public void NenhumCodigoDeFonte_EscritoAMao_ForaDeCatalogosEConfiguracao()
    {
        var codigos = new[] { "INAMET", "CHIRPS", "CHIRPS_PENTADAS", "ERA5", "ERA5LAND", "GGPEN", "NASA_POWER", "NOSSA_ESTACOES", "IMERG", "TAMSAT", "SIMULADA" };
        var permitidos = new[] { "/Seed/", "/Migrations/", "/Catalogos/", "/Enums/", "/Configuracao/", "/obj/", "/bin/", "FonteChuvaMapper.cs" };
        var achados = Directory.GetFiles(Path.Combine(Raiz(), "src"), "*.cs", SearchOption.AllDirectories)
            .Select(f => f.Replace('\\', '/'))
            .Where(f => !permitidos.Any(f.Contains))
            .SelectMany(f => File.ReadAllLines(f).Select((l, i) => (Ficheiro: Path.GetFileName(f), Linha: i + 1, Texto: l)))
            .Where(x => !x.Texto.TrimStart().StartsWith("//"))
            .Where(x => codigos.Any(c => x.Texto.Contains($"\"{c}\"", StringComparison.Ordinal)))
            .Select(x => $"{x.Ficheiro}:{x.Linha}")
            .ToList();
        Assert.Empty(achados);
    }

    /// <summary>Regra 17: nenhum service conhece o nome de uma fonte. Procura os códigos do seed nos services e calculators.</summary>
    [Fact]
    public void NenhumServiceTemIfPorNomeDeFonte()
    {
        var codigos = new[] { "INAMET", "CHIRPS", "ERA5LAND", "IMERG", "TAMSAT", "SIMULADA" };
        var pastas = new[] { "Services", "Calculators" }.Select(p => Path.Combine(Raiz(), "src", "CadeLabs.Application", p));
        var achados = pastas.SelectMany(Directory.GetFiles)
            .Where(f => f.EndsWith(".cs"))
            .SelectMany(f => File.ReadAllLines(f).Select((l, i) => (Ficheiro: Path.GetFileName(f), Linha: i + 1, Texto: l)))
            .Where(x => !x.Texto.TrimStart().StartsWith("//"))
            .Where(x => codigos.Any(c => Regex.IsMatch(x.Texto, $"\"{c}\"", RegexOptions.IgnoreCase)))
            .Select(x => $"{x.Ficheiro}:{x.Linha}")
            .ToList();
        Assert.Empty(achados);
    }

    /// <summary>Pasta Backend/ (onde está o CadeLabs.sln).</summary>
    private static string Raiz()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "CadeLabs.sln"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("CadeLabs.sln não encontrado.");
    }
}
