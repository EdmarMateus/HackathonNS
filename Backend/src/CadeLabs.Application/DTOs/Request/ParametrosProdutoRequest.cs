using CadeLabs.Application.Models;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Parâmetros propostos para simular (nunca grava).</summary>
public record ParametrosProdutoRequest(
    decimal TaxaPremio,
    decimal MargemPercentual,
    decimal ImpostoPercentual,
    decimal CapitalPorHectare,
    int PrazoAdesaoDiasAposSementeira,
    decimal MinimoCoberturaDadosPercentual,
    decimal LimiteAutorizacaoAutomatica,
    IReadOnlyList<FaseParametroRequest>? Fases,
    decimal? RaioMaximoEstacaoKm = null)
{
    public ParametrosProduto ToModel() => new(TaxaPremio, MargemPercentual, ImpostoPercentual, CapitalPorHectare,
        PrazoAdesaoDiasAposSementeira, MinimoCoberturaDadosPercentual, LimiteAutorizacaoAutomatica,
        (Fases ?? []).Select(f => f.ToModel()).ToList(), RaioMaximoEstacaoKm);
}

/// <param name="Indice">Por omissão, chuva acumulada (mm). Com "Cdd", gatilho e saída são dias.</param>
public record FaseParametroRequest(string? Nome, int DiaInicio, int DiaFim, decimal PesoCapital, decimal GatilhoMm, decimal SaidaMm,
    TipoIndice? Indice = null)
{
    public ParametrosFase ToModel() => new(Nome?.Trim() ?? string.Empty, DiaInicio, DiaFim, PesoCapital, GatilhoMm, SaidaMm,
        Indice ?? TipoIndice.AcumuladaMm);
}

/// <summary>
/// Parâmetros da nova versão + motivo da alteração (obrigatório).
/// <paramref name="RegiaoCodigo"/>: se for diferente da região da versão de origem, cria um produto só para essa região
/// ("R5"), que convive com o nacional; nas outras regiões continua a valer o nacional.
/// </summary>
public record NovaVersaoProdutoRequest(
    decimal TaxaPremio,
    decimal MargemPercentual,
    decimal ImpostoPercentual,
    decimal CapitalPorHectare,
    int PrazoAdesaoDiasAposSementeira,
    decimal MinimoCoberturaDadosPercentual,
    decimal LimiteAutorizacaoAutomatica,
    IReadOnlyList<FaseParametroRequest>? Fases,
    string? Motivo,
    decimal? RaioMaximoEstacaoKm = null,
    string? RegiaoCodigo = null,
    IReadOnlyDictionary<string, string>? MotivosParametros = null)
{
    public ParametrosProduto ToModel() => new ParametrosProdutoRequest(TaxaPremio, MargemPercentual, ImpostoPercentual,
        CapitalPorHectare, PrazoAdesaoDiasAposSementeira, MinimoCoberturaDadosPercentual, LimiteAutorizacaoAutomatica, Fases,
        RaioMaximoEstacaoKm).ToModel();
}
