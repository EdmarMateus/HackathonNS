using System.Globalization;
using System.Text;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Onboarding;
using CadeLabs.Application.Onboarding.Pacotes;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Tests;

/// <summary>Lógica pura da importação de pacotes: preset, verificações por estação e duplicados.</summary>
public class PacotesNossaTests
{
    private static readonly OpcoesPacotes Opcoes = new();
    private static readonly OpcoesClimatologia Normal = new();
    private const string Cabecalho = "Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation,";

    private static byte[] Fixture(string caminho) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fontes", "nossa", caminho));

    private static ConfigMapeamento Preset => PacotesSeed.ConfigPreset;

    private static ConfirmacaoPreset Confirmar(byte[] bruto) =>
        PresetFicheiro.Confirmar(Preset, InspeccaoFicheiro.Inspeccionar(bruto, new Dictionary<string, LocalObservacao>(), new OpcoesOnboarding(), new OpcoesObservacoes()), 5);

    private static RelatorioSerieEstacao Verificar(string csv, Provincia? provincia = Provincia.IcoloEBengo, ConfigMapeamento? c = null)
    {
        var config = c ?? Preset;
        return ValidacaoSerieEstacao.Verificar(LeitorTabela.Csv(csv, ",", 0), config, provincia, Opcoes, Normal, 5);
    }

    /// <summary>Série sintética no formato do Zango: uma linha por dia, metadados repetidos, vírgula final.</summary>
    private static string Serie(DateOnly de, int dias, Func<DateOnly, string> valor, string nome = "TESTE", string lat = "-9.076019", string lon = "13.422231",
        Func<DateOnly, string>? latPorDia = null)
    {
        var sb = new StringBuilder(Cabecalho).Append('\n');
        for (var i = 0; i < dias; i++)
        {
            var d = de.AddDays(i);
            sb.Append($"{nome},{latPorDia?.Invoke(d) ?? lat},{lon},AGO,149,{d:yyyy-MM-dd},{valor(d)},\n");
        }
        return sb.ToString();
    }

    private static bool Tem(RelatorioSerieEstacao r, string codigo) => r.Verificacoes.Any(v => v.Codigo == codigo);

    // ------------------------------------------------------------------ preset ----

    [Fact]
    public void Zango_InspeccaoConfirmaOPreset_EIgnoraAColunaVaziaDoFim()
    {
        var c = Confirmar(Fixture("Icolo-e-Bengo/Zango.csv"));
        Assert.True(c.Confirmado);
        Assert.Equal("yyyy-MM-dd", c.Config!.FormatoData);
        Assert.Contains(c.Verificacoes, v => v.Codigo == "COLUNAS_VAZIAS_IGNORADAS" && v.Severidade == Severidade.Aviso);
        Assert.DoesNotContain(c.Verificacoes, v => v.Severidade == Severidade.Erro);
    }

    [Fact]
    public void CaculoVS_DataDiaMesAno_PresetAdaptadoComAviso()
    {
        var c = Confirmar(Fixture("Cuanza-Sul/CaculoVS.csv"));
        Assert.True(c.Confirmado);
        Assert.Equal("dd/MM/yyyy", c.Config!.FormatoData);
        Assert.Contains(c.Verificacoes, v => v.Codigo == "PRESET_FORMATO_DATA_ADAPTADO");
    }

    [Fact]
    public void OutroFormato_PresetNaoConfirmado()
    {
        var csv = "estacao;data;chuva\nX;2020-01-01;1,5\nX;2020-01-02;0\n";
        var c = Confirmar(Encoding.UTF8.GetBytes(csv));
        Assert.False(c.Confirmado);
        Assert.Null(c.Config);
        Assert.Contains(c.Verificacoes, v => v.Codigo == "PRESET_NAO_CONFIRMADO" && v.Severidade == Severidade.Erro);
    }

    [Fact]
    public void Zango_VerificacoesDaEstacao_LeMetadadosEPeriodoSemErros()
    {
        var bruto = Fixture("Icolo-e-Bengo/Zango.csv");
        var config = Confirmar(bruto).Config!;
        var r = ValidacaoSerieEstacao.Verificar(LeitorTabela.Csv(Encoding.UTF8.GetString(bruto), ",", 0), config, Provincia.IcoloEBengo, Opcoes, Normal, 5);
        Assert.False(r.TemErros);
        Assert.Equal(("ZANGO", -9.076019, 13.422231, (double?)149), (r.Estacao!.Nome, r.Estacao.Latitude, r.Estacao.Longitude, r.Estacao.Altitude));
        Assert.Equal((new DateOnly(1991, 1, 1), new DateOnly(1991, 3, 11)), (r.Primeira!.Value, r.Ultima!.Value));
        Assert.Equal(70, r.DiasComValor);
        Assert.Equal(0, r.DiasSemLinha);
        Assert.Equal(5.1m, r.Serie[new DateOnly(1991, 1, 5)]);
        Assert.True(r.DistanciaCapitalKm < Opcoes.DistanciaMaximaCapitalKm);
        Assert.True(Tem(r, "NORMAL_INSUFICIENTE")); // só 70 dias da janela 1991–2020
    }

    // ---------------------------------------------------- 1) metadados constantes ----

    [Fact]
    public void CoordenadasDiferentesEntreLinhas_RejeitaOFicheiro()
    {
        var r = Verificar(Serie(new DateOnly(2000, 1, 1), 10, _ => "0.0", latPorDia: d => d.Day == 5 ? "-9.5" : "-9.076019"));
        Assert.True(r.TemErros);
        Assert.True(Tem(r, "COORDENADAS_INCONSISTENTES"));
    }

    [Fact]
    public void DuasEstacoesNoMesmoFicheiro_Erro()
    {
        var csv = Serie(new DateOnly(2000, 1, 1), 3, _ => "0.0") + Serie(new DateOnly(2000, 1, 4), 3, _ => "0.0", nome: "OUTRA").Split('\n', 2)[1];
        Assert.True(Tem(Verificar(csv), "ESTACOES_MULTIPLAS"));
    }

    // ------------------------------------------------------- 2) Angola e província ----

    [Fact]
    public void ForaDeAngola_Erro_ELongeDaCapitalDaPasta_Aviso()
    {
        Assert.True(Tem(Verificar(Serie(new DateOnly(2000, 1, 1), 3, _ => "0.0", lat: "-25.0")), "FORA_DE_ANGOLA"));
        var longe = Verificar(Serie(new DateOnly(2000, 1, 1), 3, _ => "0.0", lat: "-14.9", lon: "13.5"), Provincia.IcoloEBengo); // Lubango
        Assert.False(longe.TemErros);
        Assert.True(Tem(longe, "PROVINCIA_DUVIDOSA"));
    }

    [Fact]
    public void PastaSemProvinciaConhecida_Erro()
    {
        Assert.Null(CatalogoProvincias.Ler("Pasta Qualquer"));
        Assert.True(Tem(Verificar(Serie(new DateOnly(2000, 1, 1), 3, _ => "0.0"), provincia: null), "PROVINCIA_DA_PASTA_DESCONHECIDA"));
    }

    [Theory]
    [InlineData("Icolo-e-Bengo", Provincia.IcoloEBengo)]
    [InlineData("Cuanza-Sul", Provincia.CuanzaSul)]
    [InlineData("Huila", Provincia.Huila)]
    public void ProvinciaVemDoNomeDaPasta(string pasta, Provincia esperada) => Assert.Equal(esperada, CatalogoProvincias.Ler(pasta));

    // ------------------------------------------------------------- 3) calendário ----

    [Fact]
    public void DiaSemLinha_EValorVazio_FicamEmFaltaNuncaZero()
    {
        var csv = Serie(new DateOnly(2000, 1, 1), 10, d => d.Day == 3 ? "" : "1.0").Replace("2000-01-07", "XXXX");
        var linhas = csv.Split('\n').Where(l => !l.Contains("XXXX"));
        var r = Verificar(string.Join('\n', linhas));
        Assert.Equal(1, r.DiasSemLinha);
        Assert.Equal(1, r.ValoresEmFalta);
        Assert.Null(r.Serie[new DateOnly(2000, 1, 3)]);
        Assert.False(r.Serie.ContainsKey(new DateOnly(2000, 1, 7)));
        Assert.True(Tem(r, "DIAS_SEM_LINHA"));
        Assert.True(Tem(r, "VALORES_EM_FALTA"));
    }

    [Fact]
    public void DataRepetida_IgualAviso_DiferenteErro()
    {
        var baseCsv = Serie(new DateOnly(2000, 1, 1), 3, _ => "1.0");
        var igual = Verificar(baseCsv + "TESTE,-9.076019,13.422231,AGO,149,2000-01-02,1.0,\n");
        Assert.Equal(1, igual.DatasRepetidas);
        Assert.True(Tem(igual, "DATA_REPETIDA"));
        Assert.False(igual.TemErros);
        Assert.True(Tem(Verificar(baseCsv + "TESTE,-9.076019,13.422231,AGO,149,2000-01-02,7.0,\n"), "DATA_REPETIDA_DIFERENTE"));
    }

    // --------------------------------------------------------- 4) zeros suspeitos ----

    [Theory]
    [InlineData(12, 30, true)]   // 30 zeros seguidos em Dezembro
    [InlineData(12, 29, false)]  // 29: abaixo do limiar
    [InlineData(7, 60, false)]   // época seca: zeros normais
    public void ZerosSeguidosNaEpocaDasChuvas(int mes, int zeros, bool suspeito)
    {
        var inicio = new DateOnly(2000, mes, 1);
        var r = Verificar(Serie(inicio.AddDays(-5), zeros + 10, d => d >= inicio && d < inicio.AddDays(zeros) ? "0.0" : "3.0"));
        Assert.Equal(suspeito, Tem(r, "ZEROS_SUSPEITOS"));
        Assert.Equal(suspeito ? zeros : 0, r.DiasSuspeitos.Count);
        if (suspeito) Assert.Equal(new SequenciaZeros(inicio, inicio.AddDays(zeros - 1), zeros), Assert.Single(r.ZerosSuspeitos));
    }

    [Fact]
    public void SequenciaQueAtravessaOAno_ContaInteira()
    {
        var r = Verificar(Serie(new DateOnly(1999, 12, 10), 40, _ => "0.0"));
        Assert.Equal(40, Assert.Single(r.ZerosSuspeitos).Dias);
    }

    [Fact]
    public void ZerosConcentradosNumDiaDaSemana_Aviso()
    {
        var r = Verificar(Serie(new DateOnly(2000, 1, 1), 7 * 120, d => d.DayOfWeek == DayOfWeek.Sunday ? "0.0" : "2.0"));
        Assert.True(Tem(r, "ZEROS_POR_DIA_DA_SEMANA"));
        Assert.Equal(100m, r.ZerosPorDiaSemana.Single(z => z.Dia == DayOfWeek.Sunday).PercentagemZeros);
        Assert.False(Tem(Verificar(Serie(new DateOnly(2000, 1, 1), 7 * 120, d => d.DayNumber % 3 == 0 ? "0.0" : "2.0")), "ZEROS_POR_DIA_DA_SEMANA"));
    }

    // -------------------------------------------------------------- 5) resolução ----

    [Fact]
    public void DegrausRegulares_DescritosSemAlterarValores()
    {
        // Os degraus e os intermédios que se vêem no Zango (5,1; 10,1; 15,1 e 6,8; 15,4; 20,3...), repetidos sinteticamente.
        string[] ciclo = ["5.1", "10.1", "15.1", "5.1", "10.1", "6.8", "15.4", "20.3", "23.6", "15.7"];
        var r = Verificar(Serie(new DateOnly(2000, 1, 1), 200, d => ciclo[d.DayNumber % ciclo.Length]));
        Assert.Equal(5m, r.Resolucao.Degrau);
        Assert.Equal([5.1m, 10.1m, 15.1m], r.Resolucao.ValoresDoDegrau);
        Assert.Equal(50m, r.Resolucao.PercentagemNoDegrau);
        Assert.True(Tem(r, "RESOLUCAO_EM_DEGRAUS"));
        Assert.Equal(6.8m, r.Serie[r.Serie.First(x => x.Value == 6.8m).Key]); // nada alterado
    }

    [Fact]
    public void ValoresContinuosNaResolucaoDoFicheiro_NaoSaoDegraus()
    {
        // 4,0; 4,1; ... 5,9 todos com a mesma frequência: é só a resolução de 0,1 mm, não um degrau.
        var r = Verificar(Serie(new DateOnly(2000, 1, 1), 400, d => (4.0m + d.DayNumber % 20 / 10m).ToString(CultureInfo.InvariantCulture)));
        Assert.Empty(r.Resolucao.SobreRepresentados);
        Assert.Null(r.Resolucao.Degrau);
        Assert.False(Tem(r, "RESOLUCAO_EM_DEGRAUS"));
    }

    [Fact]
    public void ValoresInteiros_ContamZeroCasasDecimais()
    {
        var r = Verificar(Serie(new DateOnly(2000, 1, 1), 10, d => d.Day % 2 == 0 ? "3" : "2.5"));
        Assert.Equal(5, r.Resolucao.CasasDecimais[0]);
        Assert.Equal(5, r.Resolucao.CasasDecimais[1]);
    }

    // ---------------------------------------------------------------- 8) período ----

    [Fact]
    public void JanelaDaNormalCompleta_30AnosSemAviso()
    {
        var de = new DateOnly(1991, 1, 1);
        var r = Verificar(Serie(de, new DateOnly(2020, 12, 31).DayNumber - de.DayNumber + 1, d => d.Day % 4 == 0 ? "2.0" : "0.0"));
        Assert.Equal(30, r.AnosCompletosNormal);
        Assert.Equal(100m, r.CompletudeNormalPct);
        Assert.Equal(30, r.CoberturaPorAno.Count);
        Assert.Equal(366, r.CoberturaPorAno.Single(a => a.Ano == 1992).DiasEsperados);
        Assert.False(Tem(r, "NORMAL_INSUFICIENTE"));
    }

    // -------------------------------------------------------------- 7) duplicados ----

    private static SerieParaComparar Comparar(string chave, double lat, double lon, Func<DateOnly, decimal?> v) =>
        new(chave, chave, lat, lon, Enumerable.Range(0, 1500).Select(i => new DateOnly(2000, 1, 1).AddDays(i)).ToDictionary(d => d, v));

    [Fact]
    public void SeriesQuaseIdenticasLonge_SinalizadasParaRevisao()
    {
        decimal? Chuva(DateOnly d) => d.DayNumber % 3 == 0 ? d.Day % 7 + 1 : 0m;
        var r = DuplicadosEstacoes.Procurar([
            Comparar("Huila/ChipindoVS.csv", -13.83, 15.80, Chuva),
            Comparar("Huila/QuipindoVS.csv", -14.82, 14.53, d => d.Day == 1 ? Chuva(d) + 1 : Chuva(d))
        ], Opcoes);
        var s = Assert.Single(r);
        Assert.True(s.DistanciaKm > Opcoes.DistanciaDuplicadoKm);
        Assert.True(s.PercentagemIguais >= Opcoes.PercentagemIguaisDuplicado);
        Assert.Contains("dias iguais", s.Motivo);
    }

    [Fact]
    public void EstacoesProximas_Sinalizadas_EIndependentesLonge_Nao()
    {
        var proximas = DuplicadosEstacoes.Procurar([Comparar("a", -9.0, 13.4, _ => 1m), Comparar("b", -9.01, 13.4, _ => null)], Opcoes);
        Assert.Contains("km", Assert.Single(proximas).Motivo);
        var independentes = DuplicadosEstacoes.Procurar([
            Comparar("a", -9.0, 13.4, d => d.DayNumber % 2 == 0 ? 5m : 0m),
            Comparar("b", -14.9, 13.5, d => d.DayNumber % 2 == 1 ? 5m : 0m)
        ], Opcoes);
        Assert.Empty(independentes);
    }

    [Fact]
    public void Pearson_Conhecida()
    {
        Assert.Equal(1.0, DuplicadosEstacoes.Pearson([(1m, 2m), (2m, 4m), (3m, 6m)]));
        Assert.Equal(-1.0, DuplicadosEstacoes.Pearson([(1m, 3m), (2m, 2m), (3m, 1m)]));
        Assert.Null(DuplicadosEstacoes.Pearson([(1m, 1m), (1m, 2m), (1m, 3m)]));
    }

    // ----------------------------------------------------------------- nomes ----

    [Theory]
    [InlineData("Calulo (Virtual Station)", "CALULO_VIRTUAL_STATION")]
    [InlineData("  CELA_EEAC ", "CELA_EEAC")]
    [InlineData("Huíla – Estação 2", "HUILA_ESTACAO_2")]
    public void NomeNormalizado(string nome, string esperado)
    {
        Assert.Equal(esperado, NomeEstacao.Normalizar(nome));
        Assert.Equal($"NOSSA_ESTACOES:{esperado}", NomeEstacao.Codigo("NOSSA_ESTACOES", esperado));
    }

    [Fact]
    public void PresetDoSeed_EValido() =>
        Assert.Empty(PacotesSeed.ConfigPreset.Validar(FormatoMapeamento.Csv));
}
