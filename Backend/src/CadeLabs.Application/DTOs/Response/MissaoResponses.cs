using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <summary>O que o Inspector precisa da parcela: fazenda, localização, cultura e área. Nunca telefone nem NIF do agricultor.</summary>
public record ParcelaMissaoResponse(Guid ParcelaId, string NomeParcela, string NomeFazenda, LocalizacaoResponse Localizacao,
    Cultura Cultura, decimal AreaHectares);

public record MissaoResponse(
    Guid Id,
    TipoMissao Tipo,
    EstadoMissao Estado,
    Guid ParcelaId,
    Guid? EventoSinistroId,
    Guid InspectorId,
    string? InspectorNome,
    Guid? CriadaPorId,
    DateOnly DataLimite,
    string Instrucoes,
    string? Relatorio,
    double? RelatorioLatitude,
    double? RelatorioLongitude,
    string? MotivoCancelamento,
    DateTime CriadoEm,
    DateTime? IniciadaEm,
    DateTime? ConcluidaEm,
    ParcelaMissaoResponse? Parcela,
    IReadOnlyList<AccaoDisponivelResponse> ProximasAccoes);
