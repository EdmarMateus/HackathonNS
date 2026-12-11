using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record ProdutoResponse(
    Guid Id,
    string Nome,
    Cultura Cultura,
    string CulturaNome,
    decimal TaxaPremio,
    decimal MargemPercentual,
    decimal ImpostoPercentual,
    decimal CapitalPorHectare,
    int PrazoAdesaoDiasAposSementeira,
    bool Activo,
    IReadOnlyList<FaseCoberturaResponse> Fases);
