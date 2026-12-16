using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

public interface IContaService
{
    Task<UtilizadorResponse> RegistarClienteAsync(RegistarClienteRequest request, CancellationToken ct);
    Task<SessaoResponse> EntrarAsync(EntrarRequest request, CancellationToken ct);
    Task<SessaoResponse> RenovarAsync(RenovarRequest request, CancellationToken ct);
    Task SairAsync(SairRequest? request, CancellationToken ct);
    Task<EuResponse> EuAsync(CancellationToken ct);
    Task AlterarPalavraPasseAsync(AlterarPalavraPasseRequest request, CancellationToken ct);
    Task<UtilizadorResponse> CriarUtilizadorAsync(CriarUtilizadorRequest request, CancellationToken ct);
    Task<PaginaNumeradaResponse<UtilizadorResponse>> ListarUtilizadoresAsync(PerfilUtilizador? perfil, EstadoUtilizador? estado,
        string? pesquisa, int? pagina, int? tamanho, CancellationToken ct);
    Task<UtilizadorResponse> ObterUtilizadorAsync(Guid id, CancellationToken ct);
    Task<UtilizadorResponse> MudarEstadoAsync(Guid id, MudarEstadoUtilizadorRequest request, CancellationToken ct);
}
