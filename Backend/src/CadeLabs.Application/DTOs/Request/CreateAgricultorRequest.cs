namespace CadeLabs.Application.DTOs.Request;

public record CreateAgricultorRequest(string Nome, string Email, string Nif, string? Telefone);