using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

public interface IEventoProcessor
{
    /// <summary>Chuva de um dia numa estação: upsert da leitura, evento, recálculo das apólices activas e notificações.</summary>
    Task<IngestaoResponse> ProcessarChuvaAsync(ChuvaInametRequest request, OrigemDados fonte, CancellationToken ct);

    /// <summary>Alerta de seca: guarda e avisa os agricultores com apólice activa na província. Não paga nada.</summary>
    Task<AlertaResponse> ProcessarAlertaGgpenAsync(AlertaGgpenRequest request, CancellationToken ct);

    Task<IReadOnlyList<EventoResponse>> ListEventosAsync(int limit, CancellationToken ct);
}
