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
    DateOnly? DataActivacao);
