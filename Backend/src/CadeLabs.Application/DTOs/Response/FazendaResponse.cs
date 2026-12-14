namespace CadeLabs.Application.DTOs.Response;

/// <param name="AreaHectares">Igual a <paramref name="AreaHa"/> (campo antigo, mantido).</param>
public record FazendaResponse(
    Guid Id,
    Guid AgricultorId,
    string Nome,
    decimal AreaHectares,
    LocalizacaoResponse Localizacao,
    decimal AreaHa,
    AreaResponse AreaOriginal);
