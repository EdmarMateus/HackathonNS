using System.Text.Json;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Onboarding;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Tests;

/// <summary>
/// Os quatro formatos de exemplo em Fontes/: cada ficheiro, o seu mapeamento e o resultado esperado (escrito à mão).
/// Nenhum caso depende do nome da fonte: só do mapeamento.
/// </summary>
public class OnboardingFicheirosTests
{
    private static readonly IReadOnlyDictionary<string, LocalObservacao> SemLocais = new Dictionary<string, LocalObservacao>();

    public static string Caminho(string nome) => Path.Combine(AppContext.BaseDirectory, "Fontes", nome);
    public static byte[] Bruto(string caso) => File.ReadAllBytes(Caminho($"{caso}.csv"));
    public static string Mapeamento(string caso) => File.ReadAllText(Caminho($"{caso}.mapeamento.json"));

    [Theory]
    [InlineData("longo_diario_mm")]
    [InlineData("largo_dias_colunas")]
    [InlineData("acumulado_00h")]
    [InlineData("polegadas_9999")]
    public void Ficheiro_ComOSeuMapeamento_DaOResultadoEsperado(string caso)
    {
        var config = ConfigMapeamento.Ler(Mapeamento(caso), FormatoMapeamento.Csv);
        var r = AplicacaoMapeamento.Aplicar(Bruto(caso), FormatoMapeamento.Csv, config, SemLocais, 5);

        using var esperado = JsonDocument.Parse(File.ReadAllText(Caminho($"{caso}.esperado.json")));
        var erros = r.Ocorrencias.Itens.Where(i => i.Severidade == Severidade.Erro).ToList();
        Assert.True(erros.Count == esperado.RootElement.GetProperty("erros").GetInt32(),
            string.Join("; ", erros.Select(e => $"{e.Codigo}: {string.Join(" | ", e.Exemplos)}")));

        var obtido = r.Observacoes.OrderBy(o => o.Local.Codigo).ThenBy(o => o.Inicio)
            .Select(o => (o.Local.Codigo, o.Inicio.ToString("yyyy-MM-dd"), o.Milimetros)).ToList();
        var lista = esperado.RootElement.GetProperty("observacoes").EnumerateArray()
            .Select(e => (e.GetProperty("local").GetString()!, e.GetProperty("data").GetString()!,
                e.GetProperty("mm").ValueKind == JsonValueKind.Null ? (decimal?)null : e.GetProperty("mm").GetDecimal()))
            .OrderBy(e => e.Item1).ThenBy(e => e.Item2).ToList();
        Assert.Equal(lista, obtido);
        Assert.All(r.Observacoes, o => Assert.Equal(o.Inicio, o.Fim)); // diárias
    }

    [Fact]
    public void Polegadas_EmFaltaNuncaViraZero()
    {
        var config = ConfigMapeamento.Ler(Mapeamento("polegadas_9999"), FormatoMapeamento.Csv);
        var r = AplicacaoMapeamento.Aplicar(Bruto("polegadas_9999"), FormatoMapeamento.Csv, config, SemLocais, 5);
        Assert.Null(r.Observacoes.Single(o => o.Inicio == new DateOnly(2026, 3, 2)).Milimetros);
        Assert.DoesNotContain(r.Observacoes, o => o.Milimetros < 0);
    }

    [Fact]
    public void Acumulado_LidoComoMmPorDia_NaoSomaEmSilencio_DaDiasRepetidos()
    {
        // O mesmo ficheiro lido com a unidade errada: várias leituras no mesmo dia nunca se somam às escondidas.
        var config = ConfigMapeamento.Ler(Mapeamento("acumulado_00h"), FormatoMapeamento.Csv) with { Unidade = UnidadeValor.Mm };
        var r = AplicacaoMapeamento.Aplicar(Bruto("acumulado_00h"), FormatoMapeamento.Csv, config, SemLocais, 5);
        Assert.DoesNotContain(r.Observacoes, o => o.Milimetros == 20m);
    }

    [Theory]
    [InlineData("longo_diario_mm", LayoutTabela.Longo, UnidadeValor.Mm)]
    [InlineData("largo_dias_colunas", LayoutTabela.Largo, UnidadeValor.Mm)]
    [InlineData("acumulado_00h", LayoutTabela.Longo, UnidadeValor.AcumuladoDesde00h)]
    [InlineData("polegadas_9999", LayoutTabela.Longo, UnidadeValor.Polegadas)]
    public void Inspeccao_DetectaLayoutEUnidadeProvavel(string caso, LayoutTabela layout, UnidadeValor unidade)
    {
        var r = InspeccaoFicheiro.Inspeccionar(Bruto(caso), SemLocais, new OpcoesOnboarding(), new OpcoesObservacoes());
        Assert.Equal(FormatoMapeamento.Csv, r.Formato);
        Assert.Equal(layout, r.Layout);
        Assert.True(unidade == r.UnidadeProvavel, $"{r.UnidadeProvavel}: {r.RazaoUnidade}; data {r.FormatoData}; colunas {JsonSerializer.Serialize(r.ColunasProvaveis)}");
        Assert.Equal(unidade, r.MapeamentoProposto.Unidade);
        Assert.NotEmpty(r.PorConfirmar);
    }

    [Fact]
    public void Inspeccao_SuspeitaDoCodigoDeFalta_EPedeCoordenadas()
    {
        var r = InspeccaoFicheiro.Inspeccionar(Bruto("polegadas_9999"), SemLocais, new OpcoesOnboarding(), new OpcoesObservacoes());
        Assert.Contains(r.CodigosFaltaSuspeitos, c => c.Codigo == "-9999");
        Assert.Contains("-9999", r.MapeamentoProposto.CodigosEmFalta);
        Assert.Equal("dd/MM/yyyy", r.FormatoData);
        Assert.False(r.DataAmbigua); // 13/03 e 14/03 só se lêem como dd/MM
        Assert.Contains(r.LocaisDesconhecidos, l => l == "EVT9");
    }

    [Fact]
    public void Inspeccao_DataSoComDiasAte12_EAmbigua()
    {
        var csv = "station_id,obs_date,rain_in\nEVT9,01/03/2026,0.12\nEVT9,02/03/2026,0.50\nEVT9,03/03/2026,1.00\n"u8.ToArray();
        var r = InspeccaoFicheiro.Inspeccionar(csv, SemLocais, new OpcoesOnboarding(), new OpcoesObservacoes());
        Assert.True(r.DataAmbigua);
        Assert.Contains(r.PorConfirmar, p => p.Contains("dd/MM", StringComparison.Ordinal) || p.Contains("MM/dd", StringComparison.Ordinal));
    }

    [Fact]
    public void Inspeccao_Largo_DetectaSeparadorDecimalELinhaDeTitulo()
    {
        var r = InspeccaoFicheiro.Inspeccionar(Bruto("largo_dias_colunas"), SemLocais, new OpcoesOnboarding(), new OpcoesObservacoes());
        Assert.Equal(";", r.Separador);
        Assert.Equal(1, r.LinhasSaltar);
        Assert.Equal(",", r.MapeamentoProposto.Decimal);
        Assert.Contains(r.CodigosFaltaSuspeitos, c => c.Codigo == "-99");
    }
}
