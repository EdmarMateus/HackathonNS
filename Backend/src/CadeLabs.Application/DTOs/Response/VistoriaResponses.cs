using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <summary>Vistoria presencial da proposta. InspectorNome só vai para a equipa da NOSSA.</summary>
/// <param name="PodeResponder">O agricultor pode confirmar a data ou pedir outra (POST /missoes/{missaoId}/visita/responder).</param>
public record VistoriaPropostaResponse(EstadoVistoria Estado, string EstadoNome, Guid? MissaoId, string? MissaoReferencia, string? InspectorNome,
    DateOnly? DataLimite, DateTime? DataVisita, EstadoVisita? EstadoVisita, DateTime? VisitadaEm, bool PodeResponder);

public record NotificacaoEquipaResponse(Guid Id, string Titulo, string Mensagem, Guid? PropostaId, bool Lida, DateTime CriadaEm,
    Guid? MissaoId = null);
