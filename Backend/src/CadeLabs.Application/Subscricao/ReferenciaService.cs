using CadeLabs.Application.Calculators;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Subscricao;

public interface IReferenciaService
{
    Task<ReferenciaClima> EscolherAsync(double latitude, double longitude, Provincia provincia, RegrasSeguro regras, CancellationToken ct);
    ReferenciaClima DaEstacao(LocalObservacao estacao, Provincia provincia, double distanciaKm, string motivo);
    ReferenciaClima DaCelula(double latitude, double longitude, Provincia provincia, string motivo);
}

/// <summary>
/// Localização de referência (A.1): a estação INAMET mais próxima, a menos de 20 km e na mesma zona agroecológica; senão a célula CHIRPS
/// de 0,05° da parcela. Sem camada de zonas agroecológicas, "mesma zona" é a mesma província com menos de 300 m de diferença de altitude.
/// </summary>
public class ReferenciaService(IRiscoRepository repositorio, ICamadasPiloto camadas) : IReferenciaService
{
    public const double PassoCelula = 0.05;

    public async Task<ReferenciaClima> EscolherAsync(double latitude, double longitude, Provincia provincia, RegrasSeguro regras, CancellationToken ct)
    {
        decimal raio = regras.V(CodigosParametros.ReferenciaRaioKm), difMax = regras.V(CodigosParametros.ReferenciaDifAltitudeM);
        var altitude = camadas.Altitude(latitude, longitude);
        var candidatas = (await repositorio.EstacoesComSerieAsync(ct))
            .Select(e => (Estacao: e, Km: DistanciaCalculator.Km(latitude, longitude, e.Latitude, e.Longitude), Dif: Diferenca(altitude, e)))
            .OrderBy(x => x.Km).ToList();
        var escolhida = candidatas.FirstOrDefault(x => (decimal)x.Km < raio && x.Estacao.Provincia == provincia && x.Dif is { } d && (decimal)d < difMax);
        if (escolhida.Estacao is { } est)
            return DaEstacao(est, provincia, escolhida.Km,
                $"Estação a {escolhida.Km:0.0} km (máximo {raio:0.##} km), na mesma província e com {escolhida.Dif:0} m de diferença de altitude.");

        var perto = candidatas.FirstOrDefault();
        var motivo = perto.Estacao is null ? "Não há estações INAMET com série."
            : (decimal)perto.Km >= raio ? $"A estação mais próxima ({perto.Estacao.Codigo}) fica a {perto.Km:0} km; o máximo é {raio:0.##} km."
            : $"A estação mais próxima ({perto.Estacao.Codigo}, a {perto.Km:0} km) não é da mesma zona (outra província ou {difMax:0} m ou mais de diferença de altitude).";
        return DaCelula(latitude, longitude, provincia, $"{motivo} Usa-se a célula de satélite CHIRPS que contém a parcela.");
    }

    public ReferenciaClima DaEstacao(LocalObservacao e, Provincia provincia, double distanciaKm, string motivo) =>
        new(TipoFonteChuva.Estacao, e.Codigo, $"Estação {Nome(e)}", e.Id, provincia, e.Latitude, e.Longitude, Math.Round(distanciaKm, 1),
            e.Altitude ?? camadas.Altitude(e.Latitude, e.Longitude), e.Virtual, motivo);

    public ReferenciaClima DaCelula(double latitude, double longitude, Provincia provincia, string motivo)
    {
        var (codigo, lat, lon) = FonteChuva.Celula(latitude, longitude, PassoCelula);
        return new(TipoFonteChuva.ChirpsGrade, codigo, FonteChuva.NomeCelula(codigo), null, provincia, lat, lon,
            Math.Round(DistanciaCalculator.Km(latitude, longitude, lat, lon), 1), camadas.Altitude(lat, lon), false, motivo);
    }

    private double? Diferenca(double? altitudeParcela, LocalObservacao e) =>
        altitudeParcela is { } a && (e.Altitude ?? camadas.Altitude(e.Latitude, e.Longitude)) is { } b ? Math.Abs(a - b) : null;

    /// <summary>"INAMET-CELA-BAMBUCA" → "INAMET Cela Bambuca"; as virtuais dizem-no.</summary>
    internal static string Nome(LocalObservacao e)
    {
        var partes = e.Codigo.Split('-', StringSplitOptions.RemoveEmptyEntries).Where(p => p != "VS")
            .Select((p, i) => i == 0 || p.Length <= 1 ? p : p[0] + p[1..].ToLowerInvariant());
        return string.Join(" ", partes) + (e.Virtual ? " (virtual)" : "");
    }
}
