using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record InspectorOpcaoResponse(Guid Id, string NomeCompleto);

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
    IReadOnlyList<AccaoDisponivelResponse> ProximasAccoes)
{
    /// <summary>Referência legível (A1): PROP-AAAA-NNNN, AGP-AAAA-NNNNN, EVT-NNN, PR-NNNN, PAY-NNN, MS-NNN.</summary>
    public string? Referencia { get; init; }
    // B1: missão v2 (campos novos, todos opcionais para o front antigo).
    public Guid? CasoId { get; init; }
    /// <summary>Proposta a validar presencialmente; o relatório não pede danos nem causa.</summary>
    public Guid? PropostaId { get; init; }
    public string? Objectivo { get; init; }
    public DateTime? DataProposta { get; init; }
    public EstadoVisita? EstadoVisita { get; init; }
    public string? MotivoVisita { get; init; }
    public DateTime? PreparadaEm { get; init; }
    public PreparacaoVisitaResponse? Preparacao { get; init; }
    public ImpedimentoVisitaResponse? Impedimento { get; init; }
    public CheckInResponse? CheckIn { get; init; }
    public EstadoRelatorioMissao? EstadoRelatorio { get; init; }
    public int Evidencias { get; init; }
    public IReadOnlyList<PassoMissaoResponse> Passos { get; init; } = [];
}
