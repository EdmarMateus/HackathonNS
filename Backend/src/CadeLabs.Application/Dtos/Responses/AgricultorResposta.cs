namespace CadeLabs.Application.Dtos.Responses;

public sealed record AgricultorResposta(Guid Id, string Nome, string Telefone, string? Email, DateTimeOffset CriadoEm);
