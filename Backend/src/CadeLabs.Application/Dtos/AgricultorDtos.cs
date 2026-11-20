namespace CadeLabs.Application.Dtos;

public sealed record CriarAgricultorPedido(
    string Nome,
    string Telefone,
    string? Email);
public sealed record ActualizarAgricultorPedido(
    string Nome,
    string Telefone,
    string? Email);
public sealed record AgricultorResposta(
    Guid Id,
    string Nome,
    string Telefone,
    string? Email,
    DateTimeOffset CriadoEm);
