using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <summary>Uma versão de um produto. <paramref name="ApolicesEmVigor"/> conta as apólices Activas ligadas a esta versão.</summary>
public record ProdutoResponse(
    Guid Id,
    Guid ProdutoRaizId,
    int Versao,
    bool Activo,
    string Nome,
    Cultura Cultura,
    string CulturaNome,
    decimal TaxaPremio,
    decimal MargemPercentual,
    decimal ImpostoPercentual,
    decimal CapitalPorHectare,
    int PrazoAdesaoDiasAposSementeira,
    decimal MinimoCoberturaDadosPercentual,
    decimal LimiteAutorizacaoAutomatica,
    string? MotivoAlteracao,
    string CriadoPor,
    DateTime CriadoEm,
    int ApolicesEmVigor,
    IReadOnlyList<FaseCoberturaResponse> Fases,
    string RegiaoCodigo = "",
    string RegiaoNome = "Todas as regiões",
    decimal RaioMaximoEstacaoKm = 30m,
    bool Demo = false)
{
    /// <summary>Avisos PARAMETRO_ILUSTRATIVO: parâmetros usados que ainda não são Oficial nem Calibrado.</summary>
    public IReadOnlyList<string> Avisos { get; init; } = [];
}
