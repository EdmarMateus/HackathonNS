namespace CadeLabs.Application.DTOs.Response;

public record FazendaResponse(
    Guid Id,
    Guid AgricultorId,
    string Nome,
    decimal AreaHectares,
    LocalizacaoResponse Localizacao);
