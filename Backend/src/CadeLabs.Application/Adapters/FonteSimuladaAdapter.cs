using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Contratos;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Adapters;

/// <summary>
/// Fonte simulada: devolve os cenários de chuva diária configurados (dados de demonstração, nunca reais).
/// Cenários: FonteDados.ConfigJson (mesmo formato de <see cref="OpcoesFonteSimulada"/>) ou, se vazio, a secção "FonteSimulada".
/// O hashBruto é o SHA-256 da configuração usada, para a cadeia de origem ficar reproduzível.
/// </summary>
public class FonteSimuladaAdapter(OpcoesFonteSimulada opcoesPorOmissao) : IFonteClimaticaAdapter
{
    public const string Chave = "FonteSimulada";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string TipoAdapter => Chave;

    public Task<LeituraFonte> LerAsync(PedidoLeitura pedido, CancellationToken ct)
    {
        if (pedido.Local is null || pedido.Inicio is null || pedido.Fim is null)
            throw new ValidacaoException("PEDIDO_INCOMPLETO", "localId", "A fonte simulada precisa do local, do início e do fim.");

        var (opcoes, texto) = Configuracao(pedido.Fonte?.ConfigJson);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto))).ToLowerInvariant();
        var codigoFonte = pedido.Fonte?.Codigo ?? opcoes.Fonte;
        var local = pedido.Local;

        var documentos = opcoes.Cenarios
            .Where(c => string.Equals(c.Local, local.Codigo, StringComparison.OrdinalIgnoreCase))
            .SelectMany(c => c.Milimetros.Select((mm, i) => (Dia: c.Inicio.AddDays(i), Mm: mm)))
            .Where(x => x.Dia >= pedido.Inicio && x.Dia <= pedido.Fim)
            .Select(x =>
            {
                var inicio = x.Dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                return new DocumentoObservacao(new JsonObject
                {
                    ["fonte"] = codigoFonte,
                    ["versaoConjunto"] = opcoes.Versao,
                    ["local"] = new JsonObject
                    {
                        ["tipo"] = local.Tipo.ToString(),
                        ["codigo"] = local.Codigo,
                        ["latitude"] = local.Latitude,
                        ["longitude"] = local.Longitude,
                        ["altitude"] = local.Altitude
                    },
                    ["inicio"] = ContratoObservacaoV1.Formatar(inicio),
                    ["fim"] = ContratoObservacaoV1.Formatar(inicio.AddDays(1)),
                    ["granularidade"] = "Diaria",
                    ["milimetros"] = x.Mm is { } mm ? JsonValue.Create(mm) : null,
                    ["qualidade"] = x.Mm is null ? "EmFalta" : "Preliminar",
                    ["hashBruto"] = hash
                }, $"{local.Codigo} {x.Dia:yyyy-MM-dd}");
            })
            .ToList();
        return Task.FromResult(new LeituraFonte(ContratoObservacaoV1.NomeContrato, documentos, new Dictionary<string, string[]>()));
    }

    private (OpcoesFonteSimulada Opcoes, string Texto) Configuracao(string? configJson)
    {
        if (string.IsNullOrWhiteSpace(configJson))
            return (opcoesPorOmissao, JsonSerializer.Serialize(opcoesPorOmissao, Json));
        try
        {
            var opcoes = JsonSerializer.Deserialize<OpcoesFonteSimulada>(configJson, Json)
                ?? throw new ValidacaoException("CONFIG_ADAPTADOR_INVALIDA", "configJson", "ConfigJson vazio.");
            return (opcoes, configJson);
        }
        catch (JsonException ex)
        {
            throw new ValidacaoException("CONFIG_ADAPTADOR_INVALIDA", "configJson", $"ConfigJson da fonte simulada inválido: {ex.Message}");
        }
    }
}
