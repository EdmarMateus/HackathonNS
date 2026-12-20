using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="P50Mm">Em metade dos anos chove isto ou mais neste mês; nulo sem dados (nunca zero).</param>
public record MesChuvaResponse(int Mes, string Nome, decimal? P50Mm, int Anos);

public record IntervaloDatasResponse(DateOnly Inicio, DateOnly Fim);

/// <summary>Melhor época para semear: início típico das chuvas, média ± desvio-padrão.</summary>
/// <param name="Estacao">Estação do INAMET com a chuva diária usada; pode não ser a referência da parcela.</param>
public record EpocaSementeiraResponse(DateOnly Inicio, DateOnly Fim, DateOnly Media, int DesvioDias, int Anos, string Estacao, bool Virtual, double DistanciaKm);

/// <summary>Chuva típica mês a mês onde se mede a chuva da parcela, com o período de cobertura e a época de sementeira da campanha à venda.</summary>
/// <param name="Cobertura">Nulo se a cultura não se segura nesta província.</param>
public record ClimaMensalResponse(Guid ParcelaId, Cultura Cultura, string CulturaNome, string Fonte, int AnoInicio, int AnoFim, IReadOnlyList<MesChuvaResponse> Meses,
    IntervaloDatasResponse? Cobertura, EpocaSementeiraResponse? Sementeira, IReadOnlyList<string> Frases);
