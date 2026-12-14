using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface ICamadaGeograficaService
{
    /// <summary>Guarda um GeoJSON (ex.: limites agrícolas do GGPEN) tal como chegou, com hash. O mesmo ficheiro devolve a mesma camada.</summary>
    Task<CamadaGeograficaResponse> ReceberAsync(string nome, string origem, byte[] conteudo, CancellationToken ct);
    Task<IReadOnlyList<CamadaGeograficaResponse>> ListAsync(CancellationToken ct);
    /// <summary>Diz se um ponto cai dentro de algum polígono da camada.</summary>
    Task<PontoNaCamadaResponse> ContemAsync(Guid camadaId, double latitude, double longitude, CancellationToken ct);
    /// <summary>Valida o ponto da parcela (as coordenadas da fazenda) contra os limites da camada.</summary>
    Task<PontoNaCamadaResponse> ValidarParcelaAsync(Guid parcelaId, Guid camadaId, CancellationToken ct);
}
