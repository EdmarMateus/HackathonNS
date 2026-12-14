using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Mappers;

public static class FonteChuvaMapper
{
    public static string Codigo(TipoFonteChuva t) => t == TipoFonteChuva.ChirpsGrade ? "CHIRPS_GRADE" : "ESTACAO";

    public static TipoFonteChuva? Ler(string? texto) => texto?.Trim().ToUpperInvariant().Replace("-", "_") switch
    {
        "ESTACAO" or "ESTAÇÃO" => TipoFonteChuva.Estacao,
        "CHIRPS_GRADE" or "CHIRPS" or "CHIRPSGRADE" or "GRELHA" => TipoFonteChuva.ChirpsGrade,
        _ => null
    };

    public static FonteChuvaResponse ToResponse(FonteChuva f)
    {
        var regiao = CatalogoRegioes.Obter(f.RegiaoCodigo);
        return new FonteChuvaResponse(Codigo(f.Tipo), f.Id, f.Codigo, f.Nome, f.DistanciaKm,
            f.LocalizacaoAproximada ? "aproximada" : "exacta", f.Descricao(), f.Demo, f.RegiaoCodigo, regiao?.Nome ?? "");
    }

    public static RegiaoResponse ToResponse(RegiaoChuva r) =>
        new(r.Codigo, r.Nome, r.InicioEpoca.ToString(), r.FimEpoca.ToString(),
            "Janela da época chuvosa apresentada pelo INAMET; ligação linha ↔ região a confirmar.");
}
