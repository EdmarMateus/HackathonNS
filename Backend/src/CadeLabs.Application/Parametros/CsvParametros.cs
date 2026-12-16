using System.Globalization;
using System.Text;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Parametros;

/// <summary>Uma linha da tabela de parâmetros da NOSSA. Valores nulos: a coluna não se lê (erro na linha).</summary>
/// <param name="Fonte">Coluna opcional "fonte": texto livre da fonte (ex.: "Tabela NOSSA 2027"); vazio = a descrição da origem.</param>
/// <param name="Vigencia">Coluna opcional "vigencia" (AAAA-MM-DD): início da validade; vazio = mantém.</param>
/// <param name="Avisos">Ex.: FORMULA_NEUTRALIZADA quando um texto começava por =, +, -, @.</param>
public record LinhaCsvParametro(int Linha, string Codigo, decimal? Valor, string Unidade, EstadoParametro? Estado,
    OrigemParametro? Origem, string Justificacao, string? Referencia, IReadOnlyList<string> Erros,
    string? Fonte = null, DateOnly? Vigencia = null, IReadOnlyList<string>? Avisos = null);

/// <summary>
/// Lê o CSV de parâmetros (codigo, valor, unidade, estado, origem, justificacao, referencia). Separador "," ou ";"
/// (detectado no cabeçalho); campos entre aspas podem ter o separador e aspas duplicadas. Com ";", o valor aceita vírgula decimal.
/// </summary>
public static class CsvParametros
{
    public static readonly string[] Colunas = ["codigo", "valor", "unidade", "estado", "origem", "justificacao", "referencia"];
    /// <summary>Colunas opcionais (T4 do fecho).</summary>
    public static readonly string[] ColunasOpcionais = ["fonte", "vigencia"];
    public const string CabecalhoInvalido = "CSV_CABECALHO_INVALIDO";
    public const string LinhasDemais = "CSV_LINHAS_DEMAIS";
    public const string FormulaNeutralizada = "FORMULA_NEUTRALIZADA";
    /// <summary>Limite técnico de linhas de dados por ficheiro (o registo tem dezenas de parâmetros, não milhares).</summary>
    public const int MaxLinhas = 2000;
    private static readonly char[] InicioFormula = ['=', '+', '-', '@', '\t'];

    public static IReadOnlyList<LinhaCsvParametro> Ler(string texto)
    {
        var linhas = texto.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var primeira = Array.FindIndex(linhas, l => !string.IsNullOrWhiteSpace(l));
        if (primeira < 0) throw new Domain.Exceptions.ValidacaoException(CabecalhoInvalido, "csv", "O CSV está vazio.");
        var sep = linhas[primeira].Count(c => c == ';') > linhas[primeira].Count(c => c == ',') ? ';' : ',';
        var cab = Campos(linhas[primeira], sep).Select(c => c.Trim().TrimStart('﻿').ToLowerInvariant()).ToArray();
        var em = Colunas.Where(c => !cab.Contains(c)).ToList();
        if (em.Count > 0)
            throw new Domain.Exceptions.ValidacaoException(CabecalhoInvalido, "csv",
                $"Faltam colunas no cabeçalho: {string.Join(", ", em)}. Esperado: {string.Join(sep, Colunas)}.");
        int Col(string n) => Array.IndexOf(cab, n);
        if (linhas.Skip(primeira + 1).Count(l => !string.IsNullOrWhiteSpace(l)) > MaxLinhas)
            throw new Domain.Exceptions.ValidacaoException(LinhasDemais, "csv", $"No máximo {MaxLinhas} linhas de dados por ficheiro.");

        var r = new List<LinhaCsvParametro>();
        for (var i = primeira + 1; i < linhas.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(linhas[i])) continue;
            var c = Campos(linhas[i], sep);
            string V(string n) => Col(n) >= 0 && Col(n) < c.Count ? c[Col(n)].Trim() : "";
            var avisos = new List<string>();
            // Texto que o Excel leria como fórmula: guarda-se com apóstrofo à frente (fica texto) e avisa-se.
            string T(string n)
            {
                var v = V(n);
                if (v.Length == 0 || !InicioFormula.Contains(v[0])) return v;
                avisos.Add($"{FormulaNeutralizada}: a coluna {n} começava por \"{v[0]}\" e foi guardada como texto.");
                return "'" + v;
            }
            var erros = new List<string>();
            var codigo = V("codigo").ToUpperInvariant();
            if (codigo.Length == 0) erros.Add("codigo vazio.");

            decimal? valor = null;
            var tv = sep == ';' ? V("valor").Replace(',', '.') : V("valor");
            if (decimal.TryParse(tv, NumberStyles.Number, CultureInfo.InvariantCulture, out var d)) valor = d;
            else erros.Add($"valor \"{V("valor")}\" não é um número.");

            EstadoParametro? estado = Enum.TryParse<EstadoParametro>(SemAcentos(V("estado")), true, out var e) && Enum.IsDefined(e) && !int.TryParse(V("estado"), out _) ? e : null;
            if (estado is null) erros.Add($"estado \"{V("estado")}\" desconhecido (Ilustrativo, Provisorio, Calibrado, Oficial).");
            OrigemParametro? origem = Enum.TryParse<OrigemParametro>(V("origem").Replace(" ", ""), true, out var o) && Enum.IsDefined(o) && !int.TryParse(V("origem"), out _) ? o : null;
            if (origem is null) erros.Add($"origem \"{V("origem")}\" desconhecida (NOSSA, INAMET, Backtest, Literatura, EquipaCadeLabs).");

            DateOnly? vigencia = null;
            if (V("vigencia") is { Length: > 0 } tvig)
            {
                if (DateOnly.TryParseExact(tvig, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dv)) vigencia = dv;
                else erros.Add($"vigencia \"{tvig}\" não é uma data AAAA-MM-DD.");
            }
            var referencia = T("referencia");
            var fonte = T("fonte");
            r.Add(new LinhaCsvParametro(i + 1, codigo, valor, V("unidade"), estado, origem, T("justificacao"),
                referencia.Length == 0 ? null : referencia, erros, fonte.Length == 0 ? null : fonte, vigencia, avisos));
        }
        return r;
    }

    /// <summary>Divide uma linha em campos, respeitando aspas.</summary>
    public static List<string> Campos(string linha, char sep)
    {
        var campos = new List<string>();
        var sb = new StringBuilder();
        var aspas = false;
        for (var i = 0; i < linha.Length; i++)
        {
            var ch = linha[i];
            if (aspas)
            {
                if (ch == '"' && i + 1 < linha.Length && linha[i + 1] == '"') { sb.Append('"'); i++; }
                else if (ch == '"') aspas = false;
                else sb.Append(ch);
            }
            else if (ch == '"') aspas = true;
            else if (ch == sep) { campos.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(ch);
        }
        campos.Add(sb.ToString());
        return campos;
    }

    private static string SemAcentos(string s) => s.Replace("ó", "o").Replace("Ó", "O");
}
