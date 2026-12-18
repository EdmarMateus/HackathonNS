using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <param name="InspectorId">Utilizador com perfil Inspector.</param>
/// <param name="EventoSinistroId">Obrigatório quando o tipo é VerificacaoDeEvento.</param>
public record CriarMissaoRequest(TipoMissao Tipo, Guid ParcelaId, Guid? EventoSinistroId, Guid InspectorId, DateOnly DataLimite,
    string? Instrucoes, string? Objectivo = null);

/// <summary>Relatório do Inspector (pelo menos 20 caracteres) e, opcionalmente, o ponto onde foi feito.</summary>
public record RelatorioMissaoRequest(string? Relatorio, double? Latitude, double? Longitude);

public record CancelarMissaoRequest(string? Motivo);
