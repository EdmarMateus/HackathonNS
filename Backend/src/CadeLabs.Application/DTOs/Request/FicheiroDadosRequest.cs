namespace CadeLabs.Application.DTOs.Request;

/// <summary>
/// Formulário do painel (importação por ficheiro, F2): uma fonte nova ou existente, a província, o município (ou outra região
/// dentro da província) e um só ficheiro. Latitude e longitude opcionais (as duas ou nenhuma). Licença por omissão Restrito.
/// </summary>
public record FicheiroDadosRequest(
    Guid? FonteId,
    string? Provincia,
    string? Municipio,
    Guid? MapeamentoId,
    double? Latitude,
    double? Longitude,
    string? Licenca);
