using System.Globalization;
using System.Text;
using System.Text.Json;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Onboarding;

/// <summary>Uma linha de dados com o número da linha no ficheiro (1 = primeira linha).</summary>
public record LinhaTabela(int Numero, IReadOnlyList<string> Celulas);

public record Tabela(IReadOnlyList<string> Cabecalho, IReadOnlyList<LinhaTabela> Linhas)
{
    public int Coluna(string? nome) =>
        nome is null ? -1 : Cabecalho.ToList().FindIndex(c => c.Equals(nome.Trim(), StringComparison.OrdinalIgnoreCase));
}

/// <summary>Lê o ficheiro bruto como tabela (CSV ou JSON de registos), sem interpretar valores. Funções puras.</summary>
public static class LeitorTabela
{
    static LeitorTabela() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static Encoding Codificacao(string nome) => nome.ToLowerInvariant() switch
    {
        "latin1" or "iso-8859-1" => Encoding.Latin1,
        "windows-1252" => Encoding.GetEncoding(1252),
        _ => new UTF8Encoding(false, true)
    };

    /// <summary>Descodifica. Em UTF-8 estrito, bytes inválidos dão CODIFICACAO_INVALIDA (nunca se trocam em silêncio).</summary>
    public static string Texto(byte[] bruto, string codificacao)
    {
        try
        {
            var texto = Codificacao(codificacao).GetString(bruto);
            return texto.Length > 0 && texto[0] == '﻿' ? texto[1..] : texto;
        }
        catch (DecoderFallbackException)
        {
            throw new ValidacaoException("CODIFICACAO_INVALIDA", "codificacao",
                $"O ficheiro não está em {codificacao}. Experimente latin1 ou windows-1252 no mapeamento.");
        }
    }

    public static IReadOnlyList<string> Linhas(string texto) => texto.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

    /// <summary>CSV com aspas ("a;b" é uma célula; "" dentro de aspas é uma aspa).</summary>
    public static Tabela Csv(string texto, string separador, int linhasSaltar)
    {
        var linhas = Linhas(texto);
        var sep = separador == "\\t" ? '\t' : separador[0];
        var i = linhasSaltar;
        while (i < linhas.Count && string.IsNullOrWhiteSpace(linhas[i])) i++;
        if (i >= linhas.Count)
            throw new ValidacaoException("FICHEIRO_VAZIO", "ficheiro", "Não há cabeçalho depois das linhas a saltar.");
        var cabecalho = Partir(linhas[i], sep).Select(c => c.Trim()).ToList();
        var dados = new List<LinhaTabela>();
        for (var n = i + 1; n < linhas.Count; n++)
        {
            if (string.IsNullOrWhiteSpace(linhas[n]) || linhas[n].TrimStart().StartsWith('#')) continue;
            dados.Add(new LinhaTabela(n + 1, Partir(linhas[n], sep)));
        }
        return new Tabela(cabecalho, dados);
    }

    public static List<string> Partir(string linha, char sep)
    {
        var celulas = new List<string>();
        var atual = new StringBuilder();
        var aspas = false;
        for (var k = 0; k < linha.Length; k++)
        {
            var c = linha[k];
            if (aspas)
            {
                if (c == '"' && k + 1 < linha.Length && linha[k + 1] == '"') { atual.Append('"'); k++; }
                else if (c == '"') aspas = false;
                else atual.Append(c);
            }
            else if (c == '"') aspas = true;
            else if (c == sep) { celulas.Add(atual.ToString().Trim()); atual.Clear(); }
            else atual.Append(c);
        }
        celulas.Add(atual.ToString().Trim());
        return celulas;
    }

    /// <summary>JSON: lista de objectos planos (na raiz ou na propriedade indicada). Cada objecto é uma linha; o cabeçalho é a união das chaves.</summary>
    public static Tabela Json(string texto, string? caminho)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(texto); }
        catch (JsonException e) { throw new ValidacaoException("JSON_INVALIDO", "ficheiro", $"O JSON não é válido: {e.Message}"); }
        using (doc)
        {
            var lista = doc.RootElement;
            if (!string.IsNullOrWhiteSpace(caminho))
                foreach (var parte in caminho.Split('.'))
                    lista = lista.ValueKind == JsonValueKind.Object && lista.TryGetProperty(parte, out var x)
                        ? x : throw new ValidacaoException("JSON_INVALIDO", "caminhoRegistos", $"Não há \"{caminho}\" no JSON.");
            if (lista.ValueKind != JsonValueKind.Array)
                throw new ValidacaoException("JSON_INVALIDO", "caminhoRegistos", "Esperava uma lista de registos (indique caminhoRegistos se estiver dentro de um objecto).");

            var cabecalho = new List<string>();
            var registos = new List<Dictionary<string, string>>();
            foreach (var r in lista.EnumerateArray())
            {
                var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (r.ValueKind == JsonValueKind.Object)
                    foreach (var p in r.EnumerateObject())
                    {
                        if (!cabecalho.Contains(p.Name, StringComparer.OrdinalIgnoreCase)) cabecalho.Add(p.Name);
                        d[p.Name] = p.Value.ValueKind switch
                        {
                            JsonValueKind.String => p.Value.GetString() ?? "",
                            JsonValueKind.Null => "",
                            JsonValueKind.Number => p.Value.GetRawText(),
                            _ => p.Value.GetRawText()
                        };
                    }
                registos.Add(d);
            }
            var linhas = registos.Select((d, i) => new LinhaTabela(i + 1, cabecalho.Select(c => d.GetValueOrDefault(c, "")).ToList())).ToList();
            return new Tabela(cabecalho, linhas);
        }
    }

    /// <summary>Número com o separador decimal do mapeamento (nunca com separador de milhares).</summary>
    public static bool Numero(string texto, string separadorDecimal, out decimal valor)
    {
        var t = texto.Trim();
        if (separadorDecimal == ",") t = t.Replace(',', '.');
        return decimal.TryParse(t, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
            CultureInfo.InvariantCulture, out valor);
    }
}
