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

    public static byte[] Xlsx() => Zip(("[Content_Types].xml", "<Types/>"u8.ToArray()), ("xl/workbook.xml", "<workbook/>"u8.ToArray()));
}

public class VerificacaoUploadTests
{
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
        Assert.Equal("XLSX_NAO_ACEITE", e.Codigo);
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
