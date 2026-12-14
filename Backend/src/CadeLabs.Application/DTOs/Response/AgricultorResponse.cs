namespace CadeLabs.Application.DTOs.Response;

// TODO(P13f): telefone e documento (Nif) mascarados nas respostas e nos logs.
public record AgricultorResponse(Guid Id, string Nome, string Email, string Nif, string? Telefone);