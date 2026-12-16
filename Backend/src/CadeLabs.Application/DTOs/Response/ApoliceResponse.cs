using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record ApoliceResponse(
    Guid Id,
    string Numero,
    Guid ParcelaId,
    Guid? ProdutoId,
    Guid? EstacaoId,
    decimal Capital,
    DateOnly DataSementeira,
    EstadoApolice Estado,
    string EstadoNome,
    string? MotivoRecusa,
    decimal PremioPuro,
    decimal Margem,
    decimal Imposto,
    decimal PremioTotal,
    DateOnly DataAdesao,
    DateOnly? DataActivacao,
    Guid? ParcelaCulturaId = null,
    Cultura? Cultura = null,
    string? CulturaNome = null,
    string? FonteTipo = null,
    double? DistanciaFonteKm = null,
    bool LocalizacaoAproximada = false,
    string? RegiaoCodigo = null)
{
    /// <summary>Avisos PARAMETRO_ILUSTRATIVO: parâmetros usados que ainda não são Oficial nem Calibrado.</summary>
    public IReadOnlyList<string> Avisos { get; init; } = [];
}
