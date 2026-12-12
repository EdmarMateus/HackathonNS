using System.Text.Encodings.Web;
using System.Text.Json;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Mappers;

public static class AvaliacaoFaseMapper
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string SerializarPassos(IReadOnlyList<string> passos) => JsonSerializer.Serialize(passos, Json);

    public static IReadOnlyList<string> LerPassos(string passosJson) =>
        JsonSerializer.Deserialize<List<string>>(passosJson, Json) ?? [];

    public static IReadOnlyList<LeituraResponse> Leituras(IEnumerable<ObservacaoChuva> leituras, DateOnly inicio, DateOnly fim) =>
        leituras.Where(l => l.Data >= inicio && l.Data <= fim).OrderBy(l => l.Data)
            .Select(l => new LeituraResponse(l.Data, l.Milimetros, l.Fonte)).ToList();

    public static AvaliacaoFaseResponse ToResponse(
        FaseCobertura f, AvaliacaoFase a, DateOnly sementeira, decimal capital, IEnumerable<ObservacaoChuva> leituras)
    {
        var inicio = sementeira.AddDays(f.DiaInicio);
        var fim = sementeira.AddDays(f.DiaFim);
        return new AvaliacaoFaseResponse(
            f.Id, f.Nome, inicio, fim, f.PesoCapital,
            Math.Round(capital * f.PesoCapital, 2, MidpointRounding.AwayFromZero),
            f.GatilhoMm, f.SaidaMm, a.AcumuladoMm, a.DiasComDados, a.DiasJanela,
            a.Estado, a.Estado.GetDescription(), a.Severidade, a.ValorCalculado, a.Explicacao,
            LerPassos(a.PassosJson), Leituras(leituras, inicio, fim));
    }

    public static AvaliacaoFaseResponse ToResponse(
        FaseCobertura f, ResultadoFase r, IEnumerable<ObservacaoChuva> leituras) =>
        new(f.Id, f.Nome, r.DataInicio, r.DataFim, f.PesoCapital, r.ValorMaximo, f.GatilhoMm, f.SaidaMm,
            r.AcumuladoMm, r.DiasComDados, r.DiasJanela, r.Estado, r.Estado.GetDescription(), r.Severidade,
            r.ValorCalculado, r.Explicacao, r.Passos, Leituras(leituras, r.DataInicio, r.DataFim));
}
