using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Models;

/// <summary>Parâmetros editáveis de um produto (o que uma nova versão pode mudar).</summary>
public record ParametrosProduto(
    decimal TaxaPremio,
    decimal MargemPercentual,
    decimal ImpostoPercentual,
    decimal CapitalPorHectare,
    int PrazoAdesaoDiasAposSementeira,
    decimal MinimoCoberturaDadosPercentual,
    decimal LimiteAutorizacaoAutomatica,
    IReadOnlyList<ParametrosFase> Fases,
    decimal? RaioMaximoEstacaoKm = null);

/// <param name="GatilhoMm">Na unidade do índice: mm (chuva acumulada) ou dias (CDD).</param>
public record ParametrosFase(string Nome, int DiaInicio, int DiaFim, decimal PesoCapital, decimal GatilhoMm, decimal SaidaMm,
    TipoIndice Indice = TipoIndice.AcumuladaMm);
