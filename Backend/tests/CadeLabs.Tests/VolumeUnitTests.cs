using System.IO.Compression;
using System.Text;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Application.Uploads;
using CadeLabs.Application.Volume;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Tests;

public static class ZipsTeste
{
    public static byte[] Zip(params (string Nome, byte[] Conteudo)[] entradas)
    {
        using var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var (nome, conteudo) in entradas)
            {
                var e = z.CreateEntry(nome, CompressionLevel.SmallestSize);
                using var s = e.Open();
                s.Write(conteudo);
            }
        return ms.ToArray();
    }

    /// <summary>Zip pequeno que descomprime em <paramref name="mb"/> MB de zeros (razão > 1000).</summary>
    public static byte[] Bomba(int mb = 20) => Zip(("dados.csv", new byte[mb * 1024 * 1024]));

    public static byte[] Xlsx() => Zip(("[Content_Types].xml", "<Types/>"u8.ToArray()), ("xl/workbook.xml", "<workbook/>"u8.ToArray()));
}

public class VerificacaoUploadTests
{
    private static readonly OpcoesUploads Opcoes = new() { MaxFicheirosZip = 5, MaxBytesDescomprimidos = 50 * 1024 * 1024, MaxRazaoCompressao = 100 };

    [Fact]
    public async Task ZipBomba_ERecusadaPelaRazaoDeCompressao_ContadaAoLer()
    {
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => VerificacaoUpload.PercorrerZipAsync(new MemoryStream(ZipsTeste.Bomba()), Opcoes, null, default));
        Assert.Equal("ZIP_BOMBA", e.Codigo);
    }

    [Fact]
    public async Task ZipComTotalDescomprimidoAcimaDoLimite_ERecusado()
    {
        // Cada entrada respeita a razão (dados pouco compressíveis), mas a soma passa o limite.
        var aleatorio = new byte[3 * 1024 * 1024];
        new Random(7).NextBytes(aleatorio);
        var zip = ZipsTeste.Zip(("a.csv", aleatorio), ("b.csv", aleatorio));
        var e = await Assert.ThrowsAsync<ValidacaoException>(() =>
            VerificacaoUpload.PercorrerZipAsync(new MemoryStream(zip), new OpcoesUploads { MaxBytesDescomprimidos = 4 * 1024 * 1024 }, null, default));
        Assert.Equal("ZIP_GRANDE_DEMAIS", e.Codigo);
    }

    [Theory]
    [InlineData("../../etc/passwd")]
    [InlineData("pasta/../../fora.csv")]
    [InlineData("/abs/olut.csv")]
    [InlineData("C:/Windows/x.csv")]
    [InlineData("..\\..\\x.csv")]
    public async Task ZipComCaminhoParaFora_ERecusado(string nome)
    {
        var zip = ZipsTeste.Zip(("ok.csv", "a,b\n1,2\n"u8.ToArray()), (nome, "a,b\n"u8.ToArray()));
        var e = await Assert.ThrowsAsync<ValidacaoException>(() => VerificacaoUpload.PercorrerZipAsync(new MemoryStream(zip), Opcoes, null, default));
        Assert.Equal("ZIP_CAMINHO_INVALIDO", e.Codigo);
    }

    [Fact]
    public async Task ZipDentroDeZip_EDemasiadosFicheiros_SaoRecusados()
    {
        var aninhado = ZipsTeste.Zip(("interior.zip", ZipsTeste.Zip(("a.csv", "a\n"u8.ToArray()))));
        Assert.Equal("ZIP_ANINHADO",
            (await Assert.ThrowsAsync<ValidacaoException>(() => VerificacaoUpload.PercorrerZipAsync(new MemoryStream(aninhado), Opcoes, null, default))).Codigo);

        var muitos = ZipsTeste.Zip(Enumerable.Range(1, 6).Select(i => ($"f{i}.csv", "a,b\n"u8.ToArray())).ToArray());
        Assert.Equal("ZIP_DEMASIADOS_FICHEIROS",
            (await Assert.ThrowsAsync<ValidacaoException>(() => VerificacaoUpload.PercorrerZipAsync(new MemoryStream(muitos), Opcoes, null, default))).Codigo);
    }

    [Fact]
    public async Task ZipValido_DevolveAsEntradasComAPastaENomeSaneado_EIgnoraLixoDoMacOS()
    {
        var zip = ZipsTeste.Zip(("Huila/Mapunda.csv", "a,b\n1,2\n"u8.ToArray()), ("__MACOSX/Huila/._Mapunda.csv", [0, 1, 2]));
        var lista = await VerificacaoUpload.PercorrerZipAsync(new MemoryStream(zip), Opcoes, null, default);
        var e = Assert.Single(lista);
        Assert.Equal(("Mapunda.csv", "Huila", TipoConteudo.Csv), (e.Nome, e.Pasta, e.Tipo));
    }

    [Theory]
    [InlineData("../../x/mau\0.csv", "mau_.csv")]
    [InlineData("C:\\Users\\a\\dados.csv", "dados.csv")]
    [InlineData("..", "ficheiro")]
    [InlineData(".bashrc", "bashrc")]
    [InlineData("Estação Zango (1).csv", "Estação Zango (1).csv")]
    [InlineData("a;rm -rf $HOME.csv", "a_rm -rf _HOME.csv")]
    public void NomeSeguro_NuncaTemCaminhoNemCaracteresPerigosos(string nome, string esperado) =>
        Assert.Equal(esperado, VerificacaoUpload.NomeSeguro(nome));

    [Fact]
    public void TipoPeloConteudo_NaoPelaExtensao()
    {
        Assert.Equal(TipoConteudo.Csv, VerificacaoUpload.Detectar("Station Name,Lat.,Lon.\nZANGO,-9.07,13.42\n"u8));
        Assert.Equal(TipoConteudo.GeoJson, VerificacaoUpload.Detectar("{\"type\":\"FeatureCollection\",\"features\":[]}"u8));
        Assert.Equal(TipoConteudo.Json, VerificacaoUpload.Detectar("{\"contrato\":\"observacao_v1\"}"u8));
        Assert.Equal(TipoConteudo.Binario, VerificacaoUpload.Detectar([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0]));
        Assert.Equal(TipoConteudo.Zip, VerificacaoUpload.Detectar(ZipsTeste.Zip(("a.csv", "a"u8.ToArray()))));
        Assert.Equal(TipoConteudo.Xlsx, VerificacaoUpload.Detectar(ZipsTeste.Xlsx(), () => true));
        var e = Assert.Throws<ValidacaoException>(() => VerificacaoUpload.Exigir(TipoConteudo.Xlsx, TipoConteudo.Csv, TipoConteudo.Zip));
        Assert.Equal("XLSX_PELO_EXTRACTOR", e.Codigo);
    }
}

public class CsvSeguroTests
{
    [Theory]
    [InlineData("=SUM(A1:A9)", "'=SUM(A1:A9)")]
    [InlineData("+cmd|' /C calc'!A0", "'+cmd|' /C calc'!A0")]
    [InlineData("-2+3+cmd", "'-2+3+cmd")]
    [InlineData("@SUM(1)", "'@SUM(1)")]
    [InlineData("\t=1", "'\t=1")]
    [InlineData("-14.9177", "-14.9177")]
    [InlineData("+3.5", "+3.5")]
    [InlineData("ZANGO", "ZANGO")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("=\"x\",1", "\"'=\"\"x\"\",1\"")]
    public void CelulaComFormula_SaiNeutralizada_NumerosFicamComoEstao(string valor, string esperado) =>
        Assert.Equal(esperado, CsvSeguro.Celula(valor));
}

public class CalculosVolumeTests
{
    private static readonly Guid Local = Guid.NewGuid(), Fonte = Guid.NewGuid(), Versao = Guid.NewGuid();
    private static readonly DateTime Agora = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    private static ObservacaoPrecipitacao Dia(string data, decimal? mm) => new()
    {
        LocalObservacaoId = Local, FonteDadosId = Fonte, VersaoId = Versao, Inicio = DateOnly.Parse(data), Fim = DateOnly.Parse(data),
        Granularidade = Granularidade.Diaria, Milimetros = mm, IngeridaEm = Agora
    };

    [Theory]
    [InlineData("2026-01-01", 1)]
    [InlineData("2026-02-06", 8)]
    [InlineData("2026-12-26", 72)]
    [InlineData("2024-02-29", 12)]
    public void PentadaDoAno_DeUmaA72(string inicio, int esperado) =>
        Assert.Equal(esperado, AcumuladoPentadaCalculator.PentadaDoAno(DateOnly.Parse(inicio)));

    [Fact]
    public void Pentada_SomaSoOsDiasComValor_ECompletudeDiz_NuncaTransformaFaltaEmZero()
    {
        var obs = new[] { Dia("2026-01-01", 2.5m), Dia("2026-01-02", null), Dia("2026-01-03", 0m), Dia("2026-01-06", null) };
        var r = AcumuladoPentadaCalculator.Calcular(Local, Fonte, obs, new Dictionary<Guid, EstadoVersao> { [Versao] = EstadoVersao.Preliminar }, Agora);
        var p1 = r.Single(p => p.PentadaDoAno == 1);
        Assert.Equal((2.5m, 2, 5, 40m), (p1.Milimetros!.Value, p1.DiasComDado, p1.DiasEsperados, p1.CompletudePct));
        var p2 = r.Single(p => p.PentadaDoAno == 2);
        Assert.Null(p2.Milimetros);           // só falta: nulo, nunca 0
        Assert.Equal(0, p2.DiasComDado);
        Assert.Equal(2, r.Count);             // pêntadas sem observações não geram linha
    }

    [Fact]
    public void Percentil_Tipo7_InterpolacaoLinear()
    {
        decimal[] v = [1m, 2m, 3m, 4m];
        Assert.Equal(1m, ClimatologiaCalculator.Percentil(v, 0));
        Assert.Equal(2.5m, ClimatologiaCalculator.Percentil(v, 50));
        Assert.Equal(4m, ClimatologiaCalculator.Percentil(v, 100));
        Assert.Equal(1.3m, ClimatologiaCalculator.Percentil(v, 10));
    }

    [Fact]
    public void Climatologia_SoComPentadasCompletasNaJanela_ESemAnosSuficientesNaoTemEstatisticas()
    {
        var o = new OpcoesClimatologia { AnoInicio = 2001, AnoFim = 2004, MinimoAnos = 3, Percentis = [50] };
        AcumuladoPentada P(int ano, decimal mm, decimal completude = 100m) => new()
        {
            LocalObservacaoId = Local, FonteDadosId = Fonte, Inicio = new DateOnly(ano, 1, 1), Fim = new DateOnly(ano, 1, 5), PentadaDoAno = 1,
            Milimetros = mm, DiasComDado = 5, DiasEsperados = 5, CompletudePct = completude
        };
        var r = ClimatologiaCalculator.Calcular(Local, Fonte, [P(2000, 99m), P(2001, 10m), P(2002, 20m), P(2003, 30m), P(2004, 40m, 80m)], o, Agora);
        Assert.Equal(72, r.Count);
        var p1 = r.Single(c => c.PentadaDoAno == 1);
        Assert.Equal((3, 20m), (p1.AnosComDado, p1.MediaMm!.Value)); // 2000 fora da janela; 2004 incompleta
        Assert.Contains("\"50\":20", p1.PercentisJson);
        Assert.Null(r.Single(c => c.PentadaDoAno == 2).MediaMm);
    }

    [Theory]
    [InlineData(1, 15)]
    [InlineData(2, 30)]
    [InlineData(3, 60)]
    [InlineData(10, 900)]
    public void EsperaCrescente_DobraATeAoMaximo(int tentativa, int segundos) =>
        Assert.Equal(TimeSpan.FromSeconds(segundos), EsperaCrescente.Calcular(tentativa, 15, 900));

    [Fact]
    public void Cursor_IdaEVolta_ECursorInvalidoDa400()
    {
        var id = Guid.NewGuid();
        var quando = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);
        Assert.Equal((quando, id), Cursor.Ler(Cursor.Escrever(quando, id)) is (DateTime a, Guid b) ? (a, b) : default);
        Assert.Equal("CURSOR_INVALIDO", Assert.Throws<ValidacaoException>(() => Cursor.Ler("lixo!")).Codigo);
    }
}

public class LeitorCanonicoStreamingTests
{
    private static async Task<List<LinhaCanonica>> Ler(string csv)
    {
        var r = new List<LinhaCanonica>();
        await foreach (var l in LeitorCanonicoStreaming.LerAsync(new StringReader(csv), ["NA", "-999"], default)) r.Add(l);
        return r;
    }

    [Fact]
    public async Task LinhasValidas_FaltaNuncaEZero_EErrosTemCodigo()
    {
        var csv = string.Join("\n", ContratoV1Teste.Cabecalho,
            ContratoV1Teste.Linha("CHIRPS", "E1", "2026-11-01", "2026-11-01", "12.5", "v1"),
            ContratoV1Teste.Linha("CHIRPS", "E1", "2026-11-02", "2026-11-02", "NA", "v1"),
            ContratoV1Teste.Linha("CHIRPS", "E1", "2026-11-03", "2026-11-03", "-1", "v1", qualidade: "Preliminar"),
            ContratoV1Teste.Linha("CHIRPS", "E1", "2026-11-04", "2026-11-04", "3", "v1", qualidade: "EmFalta"));
        var r = await Ler(csv);
        Assert.Equal(12.5m, r[0].Observacao!.Milimetros);
        Assert.Null(r[1].Observacao!.Milimetros);
        Assert.Equal(QualidadeObservacao.EmFalta, r[1].Observacao!.Qualidade);
        Assert.Contains(r[2].Erros, e => e.Campo == "milimetros" && e.Mensagem.StartsWith("ESQUEMA_INVALIDO"));
        Assert.Contains(r[3].Erros, e => e.Campo == "qualidade");
    }

    [Fact]
    public async Task CabecalhoSemColunas_ParaLogo()
    {
        var r = await Ler("Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation,\nZANGO,-9.07,13.42,AGO,149,1991-01-01,0.0,\n");
        var l = Assert.Single(r);
        Assert.StartsWith("COLUNAS_EM_FALTA", l.Erros[0].Mensagem);
    }
}
