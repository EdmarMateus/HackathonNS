using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.ValueObjects;

namespace CadeLabs.Application.Mappers;

public static class AreaMapper
{
    /// <summary>Lê { valor, unidade } ou, para compatibilidade, o campo antigo areaHectares.</summary>
    public static Area Ler(AreaRequest? area, decimal? areaHectares, decimal maximoHectares)
    {
        if (area is not null)
            return Area.De(area.Valor, Area.LerUnidade(area.Unidade), maximoHectares);
        if (areaHectares is not null)
            return Area.DeHectares(areaHectares.Value, maximoHectares);
        throw new DomainException("Indique a área: { \"area\": { \"valor\": 2.5, \"unidade\": \"ha\" } } (unidades: ha, m2, km2).");
    }

    public static AreaResponse Original(decimal hectares, UnidadeArea unidade, decimal? valorOriginal)
    {
        var valor = valorOriginal ?? Area.DeHectaresPara(hectares, unidade);
        var sigla = Area.Sigla(unidade);
        var texto = unidade == UnidadeArea.Ha ? $"{hectares.ToArea()} ha" : $"{valor.ToArea()} {sigla} = {hectares.ToArea()} ha";
        return new AreaResponse(valor, Area.Codigo(unidade), sigla, hectares, texto);
    }

    /// <summary>Uma fracção da área (consórcio), na mesma unidade da parcela.</summary>
    public static AreaResponse Fraccao(decimal hectaresParcela, UnidadeArea unidade, decimal percentagem)
    {
        var ha = Math.Round(hectaresParcela * percentagem / 100m, Area.CasasHectares, MidpointRounding.AwayFromZero);
        return Original(ha, unidade, Math.Round(Area.DeHectaresPara(ha, unidade), 4, MidpointRounding.AwayFromZero));
    }
}
