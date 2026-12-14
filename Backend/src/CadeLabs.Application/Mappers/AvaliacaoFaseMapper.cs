using System.Text.Encodings.Web;
using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Calculators.Indicadores;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Mappers;

public static class AvaliacaoFaseMapper
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string SerializarPassos(IReadOnlyList<string> passos) => JsonSerializer.Serialize(passos, Json);

    public static IReadOnlyList<string> LerPassos(string passosJson) =>
        JsonSerializer.Deserialize<List<string>>(passosJson, Json) ?? [];

    /// <summary>Reconstrói o resultado a partir da avaliação gravada (mesmas mensagens que o cálculo).</summary>
    /// <remarks>
    /// Fases com outro índice (CDD, SPI): a gravação só guarda mm, por isso a frase simples, o resumo e o valor do
    /// índice vêm do cálculo do índice com as mesmas leituras. Estado, valor, explicação e passos são os gravados.
    /// </remarks>
    public static ResultadoFase ToResultado(FaseCobertura f, AvaliacaoFase a, DateOnly sementeira, decimal capital,
        decimal coberturaMinima, IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras, DateOnly hoje, string nomeFonte)
    {
        var r = ToResultado(f, a, sementeira, capital, coberturaMinima);
        if (f.Indice == TipoIndice.AcumuladaMm)
            return r;
        var vivo = IndemnizacaoCalculator.AvaliarFase(f, capital, sementeira, leituras, hoje, nomeFonte, coberturaMinima);
        return r with
        {
            MensagemSimples = vivo.Estado == a.Estado ? vivo.MensagemSimples : a.Explicacao,
            PassoResumo = vivo.Estado == a.Estado ? vivo.PassoResumo : r.PassoResumo,
            Indice = vivo.Indice,
            ValorIndice = vivo.ValorIndice,
            UnidadeIndice = vivo.UnidadeIndice,
        };
    }

    public static ResultadoFase ToResultado(FaseCobertura f, AvaliacaoFase a, DateOnly sementeira, decimal capital,
        decimal coberturaMinima = IndemnizacaoCalculator.CoberturaMinima)
    {
        var (p, g, s) = (a.AcumuladoMm, f.GatilhoMm, f.SaidaMm);
        var severidade = IndemnizacaoCalculator.Severidade(p, g, s);
        var valorIndicativo = Math.Round(capital * f.PesoCapital * severidade, 2, MidpointRounding.AwayFromZero);
        var fechada = a.Estado == EstadoAvaliacaoFase.Fechada;
        decimal? valor = fechada ? a.ValorCalculado : null;

        return new ResultadoFase(
            sementeira.AddDays(f.DiaInicio), sementeira.AddDays(f.DiaFim), a.Estado, p, a.DiasComDados, a.DiasJanela,
            a.Estado == EstadoAvaliacaoFase.SuspensaDadosInsuficientes ? null : a.Severidade,
            Math.Round(capital * f.PesoCapital, 2, MidpointRounding.AwayFromZero),
            valor,
            a.Explicacao,
            IndemnizacaoCalculator.MensagemSimples(a.Estado, p, g, s, a.DiasComDados, a.DiasJanela, valor),
            IndemnizacaoCalculator.PassoResumo(f, a.Estado, p, capital, severidade, fechada ? a.ValorCalculado : valorIndicativo, a.DiasComDados, a.DiasJanela, coberturaMinima),
            LerPassos(a.PassosJson));
    }

    public static IReadOnlyList<LeituraResponse> Leituras(IEnumerable<ObservacaoChuva> leituras, DateOnly inicio, DateOnly fim) =>
        leituras.Where(l => l.Data >= inicio && l.Data <= fim).OrderBy(l => l.Data)
            .Select(l => new LeituraResponse(l.Data, l.Milimetros, l.Fonte)).ToList();

    public static AvaliacaoFaseResponse ToResponse(FaseCobertura f, ResultadoFase r, IEnumerable<ObservacaoChuva> leituras) =>
        new(f.Id, f.Nome, r.DataInicio, r.DataFim, f.PesoCapital, r.ValorMaximo, f.GatilhoMm, f.SaidaMm,
            r.AcumuladoMm, r.DiasComDados, r.DiasJanela, r.Estado, r.Estado.GetDescription(), r.Severidade,
            r.ValorCalculado, r.Explicacao, r.MensagemSimples, r.PassoResumo, r.Passos,
            Leituras(leituras, r.DataInicio, r.DataFim),
            SerieDiaria(leituras, r.DataInicio, r.DataFim),
            r.Indice, CatalogoIndicadores.Para(r.Indice).Nome, r.ValorIndice, r.UnidadeIndice);

    /// <summary>Do início da janela até à última leitura recebida (máximo: fim da janela), dia a dia.</summary>
    public static IReadOnlyList<PontoSerieResponse> SerieDiaria(IEnumerable<ObservacaoChuva> leituras, DateOnly inicio, DateOnly fim)
    {
        var porDia = leituras.Where(l => l.Data >= inicio && l.Data <= fim)
            .GroupBy(l => l.Data).ToDictionary(g => g.Key, g => g.Last().Milimetros);
        if (porDia.Count == 0)
            return [];
        var ultimo = porDia.Keys.Max();
        var serie = new List<PontoSerieResponse>();
        var acumulado = 0m;
        for (var d = inicio; d <= ultimo; d = d.AddDays(1))
        {
            decimal? mm = porDia.TryGetValue(d, out var v) ? v : null;
            acumulado += mm ?? 0m;
            serie.Add(new PontoSerieResponse(d, mm, acumulado));
        }
        return serie;
    }
}
