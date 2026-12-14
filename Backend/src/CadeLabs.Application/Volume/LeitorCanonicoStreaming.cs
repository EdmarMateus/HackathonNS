using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using CadeLabs.Application.Adapters;
using CadeLabs.Application.Contratos;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Volume;

/// <summary>Uma linha do CSV canónico: a observação, ou os erros (campo → mensagens com código).</summary>
public record LinhaCanonica(int Numero, ObservacaoContrato? Observacao, IReadOnlyList<(string Campo, string Mensagem)> Erros);

/// <summary>
/// Lê o CSV canónico observacao_v1 linha a linha (nunca o ficheiro inteiro em memória) e aplica as mesmas restrições do
/// esquema JSON (tipos, intervalos, enums, padrão das datas e do hash, EmFalta se e só se milimetros é nulo), sem
/// construir um documento JSON por linha: é o caminho da importação em massa.
/// </summary>
public static partial class LeitorCanonicoStreaming
{
    [GeneratedRegex("^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}Z$")]
    private static partial Regex DataRegex();
    [GeneratedRegex("^[0-9a-f]{64}$")]
    private static partial Regex HashRegex();

    public static async IAsyncEnumerable<LinhaCanonica> LerAsync(TextReader leitor, IReadOnlyCollection<string> codigosEmFalta,
        [EnumeratorCancellation] CancellationToken ct)
    {
        string? linha;
        var numero = 0;
        int[]? col = null;
        char sep = ',';
        while ((linha = await leitor.ReadLineAsync(ct)) is not null)
        {
            numero++;
            if (col is null)
            {
                var cab = linha.TrimStart('﻿').Trim();
                if (cab.Length == 0 || cab.StartsWith('#')) continue;
                sep = cab.Contains(';') && !cab.Contains(',') ? ';' : ',';
                var nomes = Partir(cab, sep).Select(c => c.Trim()).ToList();
                col = ImportadorFicheiroAdapter.ColunasCsv.Select(c => nomes.FindIndex(n => n.Equals(c, StringComparison.OrdinalIgnoreCase))).ToArray();
                var faltam = ImportadorFicheiroAdapter.ColunasCsv.Where((_, i) => col[i] < 0).ToList();
                if (faltam.Count > 0)
                {
                    yield return new LinhaCanonica(numero, null, [("cabecalho",
                        $"COLUNAS_EM_FALTA: Faltam colunas: {string.Join(", ", faltam)}. Cabeçalho observacao_v1: {string.Join(",", ImportadorFicheiroAdapter.ColunasCsv)}.")]);
                    yield break;
                }
                continue;
            }
            if (string.IsNullOrWhiteSpace(linha) || linha.TrimStart().StartsWith('#')) continue;
            yield return Converter(numero, Partir(linha, sep), col, codigosEmFalta);
        }
        if (col is null)
            yield return new LinhaCanonica(numero, null, [("ficheiro", "FICHEIRO_VAZIO: O ficheiro não tem cabeçalho.")]);
    }

    public static LinhaCanonica Converter(int numero, IReadOnlyList<string> c, int[] col, IReadOnlyCollection<string> codigosEmFalta)
    {
        var erros = new List<(string, string)>();
        string V(int i) => col[i] < c.Count ? c[col[i]].Trim() : "";
        void E(string campo, string msg) => erros.Add((campo, msg));
        if (c.Count < col.Max() + 1) E("linha", $"COLUNAS_EM_FALTA: Esperava pelo menos {col.Max() + 1} colunas, tem {c.Count}.");

        var fonte = V(0); var versao = V(1); var tipoTxt = V(2); var codigo = V(3);
        if (fonte.Length is 0 or > 40) E("fonte", "ESQUEMA_INVALIDO: fonte com 1 a 40 caracteres.");
        if (versao.Length is 0 or > 40) E("versaoConjunto", "ESQUEMA_INVALIDO: versaoConjunto com 1 a 40 caracteres.");
        if (codigo.Length is 0 or > 80) E("local.codigo", "ESQUEMA_INVALIDO: código do local com 1 a 80 caracteres.");
        if (!Enum.TryParse<TipoLocalObservacao>(tipoTxt, false, out var tipo) || !Enum.IsDefined(tipo) || int.TryParse(tipoTxt, out _))
            E("local.tipo", "ESQUEMA_INVALIDO: tipo do local Estacao ou Celula.");
        var lat = Dbl(V(4), "local.latitude", -90, 90, false, E);
        var lon = Dbl(V(5), "local.longitude", -180, 180, false, E);
        var alt = Dbl(V(6), "local.altitude", double.MinValue, double.MaxValue, true, E);
        var inicio = Data(V(7), "inicio", E);
        var fim = Data(V(8), "fim", E);
        if (!Enum.TryParse<Granularidade>(V(9), false, out var gran) || !Enum.IsDefined(gran) || int.TryParse(V(9), out _))
            E("granularidade", "ESQUEMA_INVALIDO: granularidade Diaria, Pentada ou Decada.");
        decimal? mm = null;
        var mmTxt = V(10);
        if (mmTxt.Length > 0 && !codigosEmFalta.Any(x => x.Trim().Equals(mmTxt, StringComparison.OrdinalIgnoreCase)))
        {
            if (!decimal.TryParse(mmTxt, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v))
                E("milimetros", $"ESQUEMA_INVALIDO: \"{mmTxt}\" não é um número.");
            else if (v < 0) E("milimetros", "ESQUEMA_INVALIDO: milimetros tem de ser ≥ 0 (falta é vazio, nunca negativo).");
            else mm = v;
        }
        var qualidadeTxt = V(11);
        if (!Enum.TryParse<QualidadeObservacao>(qualidadeTxt, false, out var qualidade) || int.TryParse(qualidadeTxt, out _)
            || qualidade is not (QualidadeObservacao.Actualizado or QualidadeObservacao.Preliminar or QualidadeObservacao.Atrasado or QualidadeObservacao.EmFalta))
            E("qualidade", "ESQUEMA_INVALIDO: qualidade Actualizado, Preliminar, Atrasado ou EmFalta.");
        else if ((mm is null) != (qualidade == QualidadeObservacao.EmFalta) && erros.All(x => x.Item1 != "milimetros"))
            E("qualidade", "ESQUEMA_INVALIDO: qualidade é EmFalta se e só se milimetros está vazio.");
        var hash = V(12);
        if (!HashRegex().IsMatch(hash)) E("hashBruto", "ESQUEMA_INVALIDO: hashBruto é o SHA-256 em hex minúsculo (64 caracteres).");

        if (erros.Count > 0) return new LinhaCanonica(numero, null, erros);
        return new LinhaCanonica(numero, new ObservacaoContrato(ContratoObservacaoV1.NomeContrato, fonte, versao,
            new LocalContrato(tipo, codigo, lat!.Value, lon!.Value, alt), inicio!.Value, fim!.Value, gran, mm, qualidade, hash, $"linha {numero}"), []);
    }

    private static double? Dbl(string t, string campo, double min, double max, bool nulo, Action<string, string> e)
    {
        if (t.Length == 0)
        {
            if (!nulo) e(campo, $"ESQUEMA_INVALIDO: {campo} obrigatório.");
            return null;
        }
        if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) || double.IsNaN(v) || v < min || v > max)
        {
            e(campo, $"ESQUEMA_INVALIDO: {campo} \"{t}\" fora do intervalo ou não numérico.");
            return null;
        }
        return v;
    }

    private static DateTime? Data(string t, string campo, Action<string, string> e)
    {
        if (!DataRegex().IsMatch(t) || !DateTime.TryParseExact(t, "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d))
        {
            e(campo, $"DATA_INVALIDA: {campo} \"{t}\" não é AAAA-MM-DDTHH:MM:SSZ.");
            return null;
        }
        return DateTime.SpecifyKind(d, DateTimeKind.Utc);
    }

    /// <summary>Separa uma linha CSV, com aspas ("a,b" e "" como aspa).</summary>
    public static List<string> Partir(string linha, char sep)
    {
        var r = new List<string>();
        if (linha.IndexOf('"') < 0) { r.AddRange(linha.Split(sep)); return r; }
        var atual = new System.Text.StringBuilder();
        var aspas = false;
        for (var i = 0; i < linha.Length; i++)
        {
            var ch = linha[i];
            if (aspas)
            {
                if (ch == '"' && i + 1 < linha.Length && linha[i + 1] == '"') { atual.Append('"'); i++; }
                else if (ch == '"') aspas = false;
                else atual.Append(ch);
            }
            else if (ch == '"') aspas = true;
            else if (ch == sep) { r.Add(atual.ToString()); atual.Clear(); }
            else atual.Append(ch);
        }
        r.Add(atual.ToString());
        return r;
    }
}
