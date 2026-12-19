using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Subscricao;

public record CulturaProvinciaResponse(Cultura Codigo, string Nome, decimal PctSoloApto);

public record EstacaoProvinciaResponse(string Nome, double Latitude, double Longitude, bool Virtual);

/// <param name="Aviso">Porque não há culturas à venda; nulo se houver.</param>
/// <param name="Estacoes">Estações do INAMET com série: a chuva mede-se mesmo onde não se vende.</param>
public record CulturasProvinciaResponse(Provincia Provincia, string ProvinciaNome, IReadOnlyList<CulturaProvinciaResponse> Culturas, string? Aviso,
    IReadOnlyList<EstacaoProvinciaResponse> Estacoes);

public interface ICulturasProvinciaService
{
    Task<IReadOnlyList<CulturasProvinciaResponse>> ListAsync(CancellationToken ct);
}

/// <summary>Culturas que se oferecem em cada província: as do piloto com solo apto segundo o GGPN (A.4).</summary>
public class CulturasDaProvincia(ICamadasPiloto camadas, IParametroActuarialRepository parametros, IRiscoRepository riscos, IClock clock) : ICulturasProvinciaService
{
    public static IReadOnlyList<Cultura> Com(ICamadasPiloto camadas, Provincia provincia, decimal minimoPct) =>
        CatalogoCulturas.Suportadas.Where(c => camadas.PctSoloApto(c, provincia) >= minimoPct).ToList();

    public async Task<IReadOnlyList<CulturasProvinciaResponse>> ListAsync(CancellationToken ct)
    {
        const string codigo = CodigosParametros.AptidaoProvinciaMinPct;
        var minimo = (await LeitorParametros.ObterAsync(parametros, [codigo], clock.Hoje, ct))[codigo].Valor;
        var estacoes = await riscos.EstacoesComSerieAsync(ct);
        return CatalogoProvincias.Suportadas.Select(p =>
        {
            var culturas = Com(camadas, p, minimo).Select(c => new CulturaProvinciaResponse(c, c.GetDescription(), camadas.PctSoloApto(c, p))).ToList();
            return new CulturasProvinciaResponse(p, p.GetDescription(), culturas, culturas.Count == 0 ? CondicoesSubscricao.SemCulturas : null,
                estacoes.Where(e => e.Provincia == p).OrderBy(e => e.Codigo).Select(e => new EstacaoProvinciaResponse(ReferenciaService.Nome(e), e.Latitude, e.Longitude, e.Virtual)).ToList());
        }).ToList();
    }
}
