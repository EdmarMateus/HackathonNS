using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IRiscoService
{
    Task<RiscoLocalizacoesResponse> LocalizacoesAsync(CancellationToken ct);
    Task<AcumulacaoResponse> AcumulacaoAsync(CancellationToken ct);
}

/// <summary>Painel do Gestor: risco por localização (as estações com série e as células já cotadas) e acumulação de capital.</summary>
public class RiscoService(IRiscoRepository riscos, IReferenciaService referencias, ICalculoRisco calculo, IParametroActuarialRepository parametros, IClock clock) : IRiscoService
{
    private const Cultura CulturaPiloto = Cultura.Milho;

    public async Task<RiscoLocalizacoesResponse> LocalizacoesAsync(CancellationToken ct)
    {
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        var r = new Dictionary<string, RiscoLocalizacaoResponse>();
        foreach (var e in await riscos.EstacoesComSerieAsync(ct))
            if (e.Provincia is { } p && CatalogoProvincias.Suportada(p) && regras.Periodo(CulturaPiloto, p) is { } d)
                r[e.Codigo] = ToResponse(await calculo.CalcularAsync(referencias.DaEstacao(e, p, 0, "Estação com série."), CulturaPiloto, d.Periodo, regras, ct));
        foreach (var p in CatalogoProvincias.Suportadas)
            foreach (var g in await riscos.ListAsync(regras.Versao(CulturaPiloto, p), ct))
                if (g.Provincia == p && !r.ContainsKey(g.ReferenciaCodigo) && CalculoRisco.Ler(g) is { } res)
                    r[g.ReferenciaCodigo] = ToResponse(res);
        return new(CulturaPiloto, regras.V(CodigosParametros.TaxaComercialMaxPct), r.Values.OrderBy(x => x.ProvinciaNome).ThenBy(x => x.Tipo).ThenBy(x => x.Nome).ToList());
    }

    public async Task<AcumulacaoResponse> AcumulacaoAsync(CancellationToken ct)
    {
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        decimal limiteCelula = regras.V(CodigosParametros.AcumulacaoCelulaAoa), limiteRegiao = regras.V(CodigosParametros.AcumulacaoRegiaoAoa);
        var linhas = new List<LinhaAcumulacao>();
        foreach (var p in CatalogoProvincias.Suportadas)
            if (regras.Periodo(CulturaPiloto, p) is { } d)
                linhas.AddRange((await riscos.AcumulacaoAsync(d.Periodo.ProximoAVenda(clock.Hoje, regras.FechoDias).Inicio, null, ct)).Where(l => l.Provincia == p));
        static decimal Uso(decimal capital, decimal limite) => limite <= 0 ? 100m : Math.Round(capital / limite * 100m, 1, MidpointRounding.AwayFromZero);
        return new(
            linhas.GroupBy(l => l.CelulaCodigo).Select(g => (g.Key, Capital: g.Sum(x => x.Capital), N: g.Sum(x => x.Contratos)))
                .OrderByDescending(x => x.Capital).Select(x => new AcumulacaoLinhaResponse(x.Key, Models.FonteChuva.NomeCelula(x.Key), x.Capital, x.N, limiteCelula, Uso(x.Capital, limiteCelula))).ToList(),
            CatalogoProvincias.Suportadas.Select(p =>
            {
                var da = linhas.Where(l => l.Provincia == p).ToList();
                var capital = da.Sum(l => l.Capital);
                return new AcumulacaoLinhaResponse(p.ToString(), p.GetDescription(), capital, da.Sum(l => l.Contratos), limiteRegiao, Uso(capital, limiteRegiao));
            }).ToList());
    }

    private static RiscoLocalizacaoResponse ToResponse(ResultadoRisco r)
    {
        var (c, i) = (r.Referencia, r.Indicadores);
        return new(c.Codigo, c.Nome, c.Tipo, c.Provincia, c.Provincia.GetDescription(), c.Latitude, c.Longitude, c.Virtual, r.Estado, r.Estado.GetDescription(),
            i?.PerdaEsperada, i?.DesvioPadrao, i?.Frequencia, i?.AnosTotal ?? r.AnosCompletos, i?.PiorAno.Ano, i?.NormalMm, r.TaxaComercialPct, r.Lambda,
            r.Confirmacao.Estado, r.Confirmacao.Texto, r.Nota);
    }
}
