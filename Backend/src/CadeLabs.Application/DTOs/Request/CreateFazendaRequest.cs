namespace CadeLabs.Application.DTOs.Request;

public record CreateFazendaRequest(
    Guid AgricultorId,
    string Nome,
    decimal AreaHectares,
    LocalizacaoRequest Localizacao);
