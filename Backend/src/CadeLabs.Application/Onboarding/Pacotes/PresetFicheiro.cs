using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Onboarding.Pacotes;

/// <param name="Config">Mapeamento a usar neste ficheiro (o preset, com as adaptações registadas); nulo se não confirmado.</param>
public record ConfirmacaoPreset(bool Confirmado, ConfigMapeamento? Config, IReadOnlyList<ItemRelatorio> Verificacoes);

/// <summary>
/// Confirma um mapeamento predefinido contra a inspecção de um ficheiro (função pura). O preset só se aplica se a inspecção
/// o confirmar. Diferenças sem ambiguidade (formato de data detectado sem dúvida, codificação, maiúsculas e pontuação do
/// cabeçalho) adoptam o que o ficheiro tem e ficam no relatório como aviso; as outras impedem o preset (erro).
/// </summary>
public static class PresetFicheiro
{
    public static ConfirmacaoPreset Confirmar(ConfigMapeamento preset, RelatorioInspeccao i, int maxExemplos)
    {
        var oc = new ColectorOcorrencias(maxExemplos);
        const string naoConfirmado = "PRESET_NAO_CONFIRMADO";
        if (i.Formato != FormatoMapeamento.Csv)
            oc.Erro(naoConfirmado, "A inspecção não confirma o preset.", $"formato {i.Formato} (o preset lê CSV)");
        if (i.Layout != preset.Layout)
            oc.Erro(naoConfirmado, "A inspecção não confirma o preset.", $"layout {i.Layout} (o preset lê {preset.Layout})");
        if (i.Separador is { } s && s != preset.Separador)
            oc.Erro(naoConfirmado, "A inspecção não confirma o preset.", $"separador \"{s}\" (o preset usa \"{preset.Separador}\")");
        if (i.LinhasSaltar != preset.LinhasSaltar)
            oc.Erro(naoConfirmado, "A inspecção não confirma o preset.", $"{i.LinhasSaltar} linhas antes do cabeçalho (o preset espera {preset.LinhasSaltar})");
        if (i.MapeamentoProposto.Decimal != preset.Decimal)
            oc.Erro(naoConfirmado, "A inspecção não confirma o preset.", $"separador decimal \"{i.MapeamentoProposto.Decimal}\" (o preset usa \"{preset.Decimal}\")");

        string? Coluna(string campo, string? nome)
        {
            if (string.IsNullOrWhiteSpace(nome)) return nome;
            var exacta = i.Cabecalho.FirstOrDefault(c => c.Equals(nome, StringComparison.OrdinalIgnoreCase));
            if (exacta is not null) return exacta;
            var parecida = i.Cabecalho.FirstOrDefault(c => c.Length > 0 && Chave(c) == Chave(nome));
            if (parecida is not null)
            {
                oc.Aviso("PRESET_CABECALHO_NORMALIZADO", "Coluna com outra pontuação ou maiúsculas: usada a do ficheiro.", $"{campo}: \"{nome}\" → \"{parecida}\"");
                return parecida;
            }
            oc.Erro(naoConfirmado, "A inspecção não confirma o preset.", $"{campo} = \"{nome}\" não está no cabeçalho ({string.Join(" | ", i.Cabecalho)})");
            return nome;
        }
        var c = preset.Colunas;
        var colunas = c with
        {
            Estacao = Coluna("colunas.estacao", c.Estacao), Data = Coluna("colunas.data", c.Data), Hora = Coluna("colunas.hora", c.Hora),
            Valor = Coluna("colunas.valor", c.Valor), Ano = Coluna("colunas.ano", c.Ano), Mes = Coluna("colunas.mes", c.Mes),
            Latitude = Coluna("colunas.latitude", c.Latitude), Longitude = Coluna("colunas.longitude", c.Longitude),
            Altitude = Coluna("colunas.altitude", c.Altitude)
        };
        var vazias = i.Cabecalho.Count(h => h.Length == 0);
        if (vazias > 0)
            oc.Aviso("COLUNAS_VAZIAS_IGNORADAS", "Colunas sem nome no cabeçalho (ex.: vírgula no fim da linha): ignoradas.", $"{vazias} coluna(s)");

        var formatoData = preset.FormatoData;
        if (!string.Equals(i.FormatoData, preset.FormatoData, StringComparison.Ordinal))
        {
            if (!i.DataAmbigua && !string.IsNullOrWhiteSpace(i.FormatoData))
            {
                formatoData = i.FormatoData;
                oc.Aviso("PRESET_FORMATO_DATA_ADAPTADO", "O ficheiro usa outro formato de data, detectado sem ambiguidade: usado o do ficheiro.",
                    $"\"{preset.FormatoData}\" → \"{i.FormatoData}\"");
            }
            else oc.Erro(naoConfirmado, "A inspecção não confirma o preset.", $"formato de data \"{i.FormatoData}\" ambíguo ou desconhecido (o preset usa \"{preset.FormatoData}\")");
        }
        var codificacao = preset.Codificacao;
        if (!string.Equals(i.Codificacao, preset.Codificacao, StringComparison.OrdinalIgnoreCase))
        {
            codificacao = i.Codificacao;
            oc.Aviso("PRESET_CODIFICACAO_ADAPTADA", "O ficheiro não está na codificação do preset: usada a detectada.", $"{preset.Codificacao} → {i.Codificacao}");
        }

        if (oc.TemErros) return new ConfirmacaoPreset(false, null, oc.Itens);
        return new ConfirmacaoPreset(true, preset with { Colunas = colunas, FormatoData = formatoData, Codificacao = codificacao }, oc.Itens);
    }

    /// <summary>Nome de coluna sem pontuação nem espaços, em minúsculas ("Lat." = "lat").</summary>
    public static string Chave(string nome) => new string(nome.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
}
