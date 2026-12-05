namespace CadeLabs.Application.DTOs.Response;

public record AgricultorResponse(Guid Id, string Nome, string Email, string Nif, string? Telefone);