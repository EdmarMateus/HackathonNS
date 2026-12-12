using CadeLabs.Application.Models;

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
    IReadOnlyList<FaseParametroRequest>? Fases)
{
    public ParametrosProduto ToModel() => new(TaxaPremio, MargemPercentual, ImpostoPercentual, CapitalPorHectare,
        PrazoAdesaoDiasAposSementeira, MinimoCoberturaDadosPercentual, LimiteAutorizacaoAutomatica,
        (Fases ?? []).Select(f => f.ToModel()).ToList());
}

public record FaseParametroRequest(string? Nome, int DiaInicio, int DiaFim, decimal PesoCapital, decimal GatilhoMm, decimal SaidaMm)
{
    public ParametrosFase ToModel() => new(Nome?.Trim() ?? string.Empty, DiaInicio, DiaFim, PesoCapital, GatilhoMm, SaidaMm);
}

/// <summary>Parâmetros da nova versão + motivo da alteração (obrigatório).</summary>
public record NovaVersaoProdutoRequest(
    decimal TaxaPremio,
    decimal MargemPercentual,
    decimal ImpostoPercentual,
    decimal CapitalPorHectare,
    int PrazoAdesaoDiasAposSementeira,
    decimal MinimoCoberturaDadosPercentual,
    decimal LimiteAutorizacaoAutomatica,
    IReadOnlyList<FaseParametroRequest>? Fases,
    string? Motivo)
{
    public ParametrosProduto ToModel() => new ParametrosProdutoRequest(TaxaPremio, MargemPercentual, ImpostoPercentual,
        CapitalPorHectare, PrazoAdesaoDiasAposSementeira, MinimoCoberturaDadosPercentual, LimiteAutorizacaoAutomatica, Fases).ToModel();
}
