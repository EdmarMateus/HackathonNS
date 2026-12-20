using CadeLabs.Application.Calculators;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="P50Mm">Em metade dos anos chove isto ou mais neste mês; nulo sem dados (nunca zero).</param>
public record MesChuvaResponse(int Mes, string Nome, decimal? P50Mm, int Anos);

public record IntervaloDatasResponse(DateOnly Inicio, DateOnly Fim);

/// <summary>Início típico das chuvas, média ± desvio-padrão. Diz quando a terra costuma ter água para semear; não é a melhor data para cada cultura.</summary>
/// <param name="Estacao">Estação do INAMET com a chuva diária usada; pode não ser a referência da parcela.</param>
public record EpocaSementeiraResponse(DateOnly Inicio, DateOnly Fim, DateOnly Media, int DesvioDias, int Anos, string Estacao, bool Virtual, double DistanciaKm)
{
    /// <summary>A estação fica fora do raio de referência: as datas são só uma indicação.</summary>
    public bool Longe { get; init; }
}

/// <summary>Uma data de sementeira: chuva média somada até à colheita e em quantos anos ficou fora do que a cultura precisa.</summary>
/// <param name="ATempo">A chuva chega a tempo em todas as fases da planta.</param>
/// <param name="Coberta">O ciclo cabe inteiro no período do seguro.</param>
public record EpocaAguaResponse(DateOnly Sementeira, DateOnly Colheita, decimal TotalMm, SituacaoAgua Situacao, string SituacaoNome, bool ATempo, bool Coberta,
    int AnosAbaixo, int AnosAcima, int Anos);

/// <summary>Chuva do ciclo face à água de que a cultura precisa (mínimo e máximo do ciclo inteiro). Só informa.</summary>
/// <param name="Principal">Sementeira no primeiro dia do seguro.</param>
public record AguaCulturaResponse(decimal MinMm, decimal MaxMm, int CicloDias, string Titulo, IReadOnlyList<string> Explicacao, EpocaAguaResponse Principal,
    IReadOnlyList<EpocaAguaResponse> Epocas, string Origem);

/// <summary>Chuva típica mês a mês onde se mede a chuva da parcela, com o período de cobertura e a época de sementeira da campanha à venda.</summary>
/// <param name="Cobertura">Nulo se a cultura não se segura nesta província.</param>
public record ClimaMensalResponse(Guid ParcelaId, Cultura Cultura, string CulturaNome, string Fonte, int AnoInicio, int AnoFim, IReadOnlyList<MesChuvaResponse> Meses,
    IntervaloDatasResponse? Cobertura, EpocaSementeiraResponse? Sementeira, IReadOnlyList<string> Frases)
{
    /// <summary>Nulo se a cultura não se segura aqui, ou sem dados ou parâmetros que cheguem.</summary>
    public AguaCulturaResponse? Agua { get; init; }
    /// <summary>A parcela fica longe do local escolhido na lista; nulo se bate certo.</summary>
    public string? AvisoLocal { get; init; }
}
