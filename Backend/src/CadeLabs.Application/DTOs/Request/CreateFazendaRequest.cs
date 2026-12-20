namespace CadeLabs.Application.DTOs.Request;

/// <param name="AreaHectares">Campo antigo (hectares). Use <paramref name="Area"/> para outras unidades; se vierem os dois, vale Area.</param>
public record CreateFazendaRequest(
    Guid AgricultorId,
    string Nome,
    decimal? AreaHectares,
    LocalizacaoRequest Localizacao,
    AreaRequest? Area = null);

/// <summary>Alterar nome, área e/ou localização (campos nulos ficam como estão).</summary>
public record UpdateFazendaRequest(string? Nome, decimal? AreaHectares, AreaRequest? Area = null, LocalizacaoRequest? Localizacao = null);
