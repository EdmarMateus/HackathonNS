using System.Text.Json;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Parametros;

/// <summary>Parâmetro como estava quando a apólice foi emitida.</summary>
public record ParametroFotografado(string Codigo, int Versao, EstadoParametro Estado, decimal Valor, string Unidade);

/// <summary>Regras fotografadas na emissão da apólice: versão do produto e parâmetros (código, versão, estado, valor).</summary>
public record SnapshotRegras(Guid? ProdutoId, int? ProdutoVersao, DateTime FotografadoEm, IReadOnlyList<ParametroFotografado> Parametros)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static SnapshotRegras Criar(ProdutoSeguro? produto, IEnumerable<ParametroActuarial> usados, DateTime agoraUtc) =>
        new(produto?.Id, produto?.Versao, agoraUtc,
            usados.OrderBy(p => p.Codigo, StringComparer.Ordinal)
                .Select(p => new ParametroFotografado(p.Codigo, p.Versao, p.Estado, p.Valor, p.Unidade)).ToList());

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>Lê o JSON gravado; "{}" (apólices antigas) dá uma fotografia vazia.</summary>
    public static SnapshotRegras Ler(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Trim() == "{}") return new(null, null, default, []);
        return JsonSerializer.Deserialize<SnapshotRegras>(json, Json) ?? new(null, null, default, []);
    }

    /// <summary>Avisos PARAMETRO_ILUSTRATIVO dos parâmetros fotografados que não eram Oficial nem Calibrado.</summary>
    public IReadOnlyList<string> Avisos() => Parametros
        .Where(p => !RegrasParametro.Confirmado(p.Estado))
        .Select(p => $"{RegrasParametro.AvisoIlustrativo}: {p.Codigo} (v{p.Versao}) estava {p.Estado} na emissão, ainda não confirmado pela NOSSA.")
        .ToList();
}
