using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IIngestaoService
{
    Task<IngestaoResponse> ReceberChuvaAsync(ChuvaRecebidaRequest request, CancellationToken ct);
    Task<IReadOnlyList<EventoResponse>> ListEventosAsync(int limite, CancellationToken ct);
}
