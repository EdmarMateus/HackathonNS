namespace CadeLabs.Application.DTOs.Response;

/// <summary>Nif e Telefone vêm mascarados (últimos 3 caracteres) para quem não é o próprio Cliente nem o Operador.</summary>
public record AgricultorResponse(Guid Id, string Nome, string Email, string Nif, string? Telefone);