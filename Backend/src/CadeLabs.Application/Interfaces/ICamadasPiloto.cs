using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <param name="AreaHa">Área do polígono da máscara que contém o ponto.</param>
/// <param name="SoProvincia">A camada entregue pelo GGPEN só tem o contorno da província, não os talhões cultivados.</param>
public record PoligonoMascara(Provincia Provincia, decimal AreaHa, int Ano, bool SoProvincia);

/// <summary>
/// Camadas das três províncias do piloto, pré-processadas em tools/ (chirps_celulas.py e ggpen_prep.py) e lidas de Backend/dados.
/// Só leitura; um ponto fora das camadas devolve nulo.
/// </summary>
public interface ICamadasPiloto
{
    /// <summary>Versão da série mensal CHIRPS por célula de 0,05°.</summary>
    string VersaoChirps { get; }
    /// <summary>Chuva do mês (mm) na célula que contém o ponto; nulo se o mês faltar.</summary>
    decimal? ChuvaMensal(double latitude, double longitude, int ano, int mes);
    double? Altitude(double latitude, double longitude);
    Provincia? ProvinciaEm(double latitude, double longitude);
    PoligonoMascara? AreaAgricola(double latitude, double longitude);
    /// <summary>Aptidão do solo para o milho segundo o GGPEN ("Muito boa", "Boa", "Nao satisfatorio").</summary>
    string? AptidaoMilho(double latitude, double longitude);
}
