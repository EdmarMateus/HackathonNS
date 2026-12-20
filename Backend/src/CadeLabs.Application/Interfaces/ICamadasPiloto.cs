using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>Classe de aptidão do solo para uma cultura e se conta como apta (docs/DADOS_GGPN.md).</summary>
public record AptidaoSolo(string Classe, bool Apto);

/// <summary>Indicadores mensais do GGPN (data/GGPN/agroclima). Todos se referem ao fim do mês.</summary>
public enum IndicadorGgpn
{
    /// <summary>Índice de precipitação padronizado dos 3 meses que acabam no mês.</summary>
    Spi3 = 1,
    /// <summary>Chuva desses 3 meses em % do normal.</summary>
    PctNormal = 2,
    /// <summary>NDVI do mês.</summary>
    Ndvi = 3
}

public record LeituraGgpn(IndicadorGgpn Indicador, int Ano, int Mes, decimal Valor);

/// <summary>
/// Camadas das três províncias do piloto, pré-processadas em tools/ (chirps_celulas.py e ggpen_prep.py) e lidas de Backend/dados.
/// Só leitura; um ponto fora das camadas devolve nulo.
/// </summary>
public interface ICamadasPiloto
{
    /// <summary>Versão da série mensal CHIRPS por célula de 0,05°.</summary>
    string VersaoChirps { get; }
    /// <summary>Primeiro e último ano da série mensal CHIRPS.</summary>
    (int Inicio, int Fim) AnosChirps { get; }
    /// <summary>Camadas entregues pelo GGPN: versão, ficheiros de origem e cobertura.</summary>
    IReadOnlyList<DTOs.Response.CamadaGgpnResponse> CamadasGgpn { get; }
    /// <summary>Chuva do mês (mm) na célula que contém o ponto; nulo se o mês faltar.</summary>
    decimal? ChuvaMensal(double latitude, double longitude, int ano, int mes);
    double? Altitude(double latitude, double longitude);
    /// <summary>Contornos das três províncias (GeoJSON), para o mapa mostrar os mesmos limites que a API usa.</summary>
    string LimitesGeoJson { get; }
    Provincia? ProvinciaEm(double latitude, double longitude);
    /// <summary>Aptidão do solo para a cultura; nula se a cultura não tem camada ou o ponto fica fora dela.</summary>
    AptidaoSolo? Aptidao(Cultura cultura, double latitude, double longitude);
    /// <summary>% da província com solo apto para a cultura; 0 sem camada.</summary>
    decimal PctSoloApto(Cultura cultura, Provincia provincia);
    /// <summary>Mediana do NDVI anual na célula (cerca de 160 m) e o ano; nula onde não há camada.</summary>
    (decimal Valor, int Ano)? NdviAnual(double latitude, double longitude);
    /// <summary>Todas as leituras mensais do GGPN para o ponto.</summary>
    IReadOnlyList<LeituraGgpn> Agroclima(double latitude, double longitude);
}
