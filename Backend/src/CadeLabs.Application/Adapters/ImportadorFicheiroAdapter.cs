using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Contratos;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;

namespace CadeLabs.Application.Adapters;

/// <summary>
/// Lê ficheiros que já vêm num contrato de observação:
/// <list type="bullet">
/// <item>JSON: { "contrato": "observacao_v1", "observacoes": [ ... ] }.</item>
/// <item>CSV observacao_v1: cabeçalho <see cref="ColunasCsv"/> (separador "," ou ";", ponto decimal, linhas "#" ignoradas).
/// Célula milimetros/altitude vazia ou com um código de <see cref="OpcoesObservacoes.CodigosEmFalta"/> = null.</item>
/// </list>
/// Só traduz o formato para documentos do contrato; o esquema e as regras validam-se no serviço de ingestão.
/// </summary>
public class ImportadorFicheiroAdapter(OpcoesObservacoes opcoes) : IFonteClimaticaAdapter
{
    public const string Chave = "ImportadorFicheiro";

    public static readonly string[] ColunasCsv =
        ["fonte", "versaoConjunto", "localTipo", "localCodigo", "latitude", "longitude", "altitude",
         "inicio", "fim", "granularidade", "milimetros", "qualidade", "hashBruto"];

    public string TipoAdapter => Chave;

    public Task<LeituraFonte> LerAsync(PedidoLeitura pedido, CancellationToken ct) =>
        Task.FromResult(Ler(pedido.Conteudo ?? string.Empty));

    public LeituraFonte Ler(string conteudo)
    {
        var texto = conteudo.TrimStart('﻿', ' ', '\t', '\r', '\n');
        return texto.StartsWith('{') ? LerJson(texto) : LerCsv(conteudo);
    }

    private static LeituraFonte LerJson(string texto)
    {
        var erros = new Dictionary<string, string[]>();
        JsonNode? raiz;
        try { raiz = JsonNode.Parse(texto); }
        catch (JsonException ex)
        {
            erros["ficheiro"] = [$"JSON_INVALIDO: {ex.Message}"];
            return new LeituraFonte(ContratoObservacaoV1.NomeContrato, [], erros);
        }
        var contrato = raiz?["contrato"] is JsonValue v && v.TryGetValue<string>(out var nome) ? nome : null;
        if (string.IsNullOrWhiteSpace(contrato))
            erros["contrato"] = ["CONTRATO_EM_FALTA: Indique \"contrato\" (ex.: \"observacao_v1\")."];
        if (raiz?["observacoes"] is not JsonArray lista)
        {
            erros["observacoes"] = ["OBSERVACOES_EM_FALTA: Indique a lista \"observacoes\"."];
            return new LeituraFonte(contrato ?? "", [], erros);
        }
        var documentos = new List<DocumentoObservacao>();
        for (var i = 0; i < lista.Count; i++)
        {
            if (lista[i] is JsonObject o) documentos.Add(new DocumentoObservacao((JsonObject)o.DeepClone(), $"observacoes[{i}]"));
            else erros[$"observacoes[{i}]"] = ["ESQUEMA_INVALIDO: cada observação é um objecto JSON."];
        }
        return new LeituraFonte(contrato ?? "", documentos, erros);
    }

    private LeituraFonte LerCsv(string conteudo)
    {
        var erros = new Dictionary<string, List<string>>();
        void Erro(string campo, string codigo, string mensagem)
        {
            if (!erros.TryGetValue(campo, out var l)) erros[campo] = l = [];
            l.Add($"{codigo}: {mensagem}");
        }
        LeituraFonte Fim(List<DocumentoObservacao> docs) =>
            new(ContratoObservacaoV1.NomeContrato, docs, erros.ToDictionary(e => e.Key, e => e.Value.ToArray()));

        var documentos = new List<DocumentoObservacao>();
        var linhas = conteudo.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        if (string.IsNullOrWhiteSpace(conteudo))
        {
            Erro("ficheiro", "FICHEIRO_VAZIO", "O ficheiro está vazio.");
            return Fim(documentos);
        }

        var sep = linhas[0].Contains(';') ? ';' : ',';
        var cabecalho = linhas[0].Trim().TrimStart('﻿').Split(sep).Select(c => c.Trim().Trim('"')).ToArray();
        int Col(string nome) => Array.FindIndex(cabecalho, c => c.Equals(nome, StringComparison.OrdinalIgnoreCase));
        var faltam = ColunasCsv.Where(c => Col(c) < 0).ToList();
        if (faltam.Count > 0)
        {
            Erro("cabecalho", "COLUNAS_EM_FALTA",
                $"Faltam colunas: {string.Join(", ", faltam)}. Cabeçalho observacao_v1: {string.Join(",", ColunasCsv)}.");
            return Fim(documentos);
        }
        if (linhas.Length - 1 > opcoes.MaxLinhasPorFicheiro)
        {
            Erro("ficheiro", "FICHEIRO_GRANDE_DEMAIS", $"No máximo {opcoes.MaxLinhasPorFicheiro} linhas por ficheiro.");
            return Fim(documentos);
        }

        for (var i = 1; i < linhas.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(linhas[i]) || linhas[i].TrimStart().StartsWith('#')) continue;
            var n = i + 1;
            var c = linhas[i].Split(sep).Select(x => x.Trim().Trim('"').Trim()).ToArray();
            if (c.Length < cabecalho.Length)
            {
                Erro($"linha {n}", "COLUNAS_EM_FALTA", $"Esperava {cabecalho.Length} colunas, tem {c.Length}.");
                continue;
            }
            string V(string coluna) => c[Col(coluna)];

            var doc = new JsonObject
            {
                ["fonte"] = V("fonte"),
                ["versaoConjunto"] = V("versaoConjunto"),
                ["local"] = new JsonObject
                {
                    ["tipo"] = V("localTipo"),
                    ["codigo"] = V("localCodigo"),
                    ["latitude"] = Numero(V("latitude"), nuloSeEmFalta: false),
                    ["longitude"] = Numero(V("longitude"), nuloSeEmFalta: false),
                    ["altitude"] = Numero(V("altitude"), nuloSeEmFalta: true)
                },
                ["inicio"] = V("inicio"),
                ["fim"] = V("fim"),
                ["granularidade"] = V("granularidade"),
                ["milimetros"] = Numero(V("milimetros"), nuloSeEmFalta: true),
                ["qualidade"] = V("qualidade"),
                ["hashBruto"] = V("hashBruto")
            };
            documentos.Add(new DocumentoObservacao(doc, $"linha {n}"));
        }

        if (documentos.Count == 0 && erros.Count == 0)
            Erro("ficheiro", "FICHEIRO_VAZIO", "O ficheiro não tem linhas de dados.");
        return Fim(documentos);
    }

    /// <summary>Número com ponto decimal; vazio ou código de falta → null (se permitido); texto inválido fica texto e o esquema recusa-o.</summary>
    private JsonNode? Numero(string texto, bool nuloSeEmFalta)
    {
        if (nuloSeEmFalta && (texto.Length == 0 || opcoes.CodigosEmFalta.Any(x => string.Equals(x.Trim(), texto, StringComparison.OrdinalIgnoreCase))))
            return null;
        return decimal.TryParse(texto, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var d)
            ? JsonValue.Create(d)
            : JsonValue.Create(texto);
    }
}
