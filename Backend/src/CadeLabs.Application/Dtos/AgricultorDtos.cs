using System.Text.Json.Serialization;

namespace CadeLabs.Application.Dtos;

public sealed record CriarAgricultorPedido(
    [property: JsonPropertyName("fullName")] string NomeCompleto,
    [property: JsonPropertyName("phoneNumber")] string Telefone,
    [property: JsonPropertyName("email")] string? Email);
public sealed record AgricultorResposta(
    Guid Id,
    [property: JsonPropertyName("fullName")] string NomeCompleto,
    [property: JsonPropertyName("phoneNumber")] string Telefone,
    string? Email,
    [property: JsonPropertyName("createdAt")] DateTimeOffset CriadoEm);
