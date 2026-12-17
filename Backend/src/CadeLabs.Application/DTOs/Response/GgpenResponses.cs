using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Erros">Itens recusados, com o motivo ("itens[2]: VALOR_FORA_DO_INTERVALO: …"). Os outros entram.</param>
public record RecepcaoGgpenResponse(int Recebidos, int Novos, int JaExistentes, IReadOnlyList<string> Erros);

public record IndiceVegetacaoResponse(Guid Id, string IdExterno, string Indice, DateOnly Data, decimal Valor, decimal? Anomalia, int ResolucaoMetros,
    Provincia? Provincia, Guid? ParcelaId, string Fonte, DateTime RecebidoEm, string Nota);

public record AreaAgricolaResponse(Guid Id, string IdExterno, string Nome, Provincia Provincia, string UsoSolo,
    double LatitudeMin, double LatitudeMax, double LongitudeMin, double LongitudeMax, string Fonte, DateTime RecebidoEm);

public record TemperaturaResponse(DateOnly Data, decimal? MinimaC, decimal? MaximaC, DateTime RecebidaEm);
