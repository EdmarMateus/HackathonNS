using System.Text.Json.Serialization;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CadeLabs.Application.Configuracao;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Onboarding;

public record CodigoFaltaSuspeito(string Codigo, int Ocorrencias);
public record LacunaDatas(string Local, DateOnly De, DateOnly Ate, int Dias);

/// <summary>O que a inspecção encontrou num ficheiro desconhecido, e o mapeamento que propõe (a confirmar por uma pessoa).</summary>
public record RelatorioInspeccao(
    FormatoMapeamento Formato,
    string Codificacao,
    string? Separador,
    int LinhasSaltar,
    IReadOnlyList<string> Cabecalho,
    LayoutTabela Layout,
    ColunasMapeamento ColunasProvaveis,
    string FormatoData,
    bool DataAmbigua,
    DateOnly? PrimeiraData,
    DateOnly? UltimaData,
    int Linhas,
    int NumeroLocais,
    IReadOnlyList<string> Locais,
    IReadOnlyList<string> LocaisDesconhecidos,
    [property: JsonConverter(typeof(UnidadeValorJsonConverter))] UnidadeValor UnidadeProvavel,
    string RazaoUnidade,
    IReadOnlyList<CodigoFaltaSuspeito> CodigosFaltaSuspeitos,
    int Duplicados,
    int DiasEmLacuna,
    IReadOnlyList<LacunaDatas> Saltos,
    int ValoresNegativos,
    int ValoresAcimaDoTeto,
    IReadOnlyList<ItemRelatorio> Ocorrencias,
    IReadOnlyList<string> PorConfirmar,
    ConfigMapeamento MapeamentoProposto);

/// <summary>
/// Inspecção de um ficheiro de formato desconhecido (função pura): codificação, separador, cabeçalho, colunas prováveis,
/// formato de data, códigos de falta suspeitos e unidade provável. Propõe um mapeamento e aplica-o em seco para contar
/// datas, locais, duplicados, saltos e valores impossíveis. Não decide nada: tudo o que propõe é para confirmar.
/// </summary>
public static class InspeccaoFicheiro
{
    private static readonly string[] FormatosData =
    [
        "yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy", "dd-MM-yyyy", "yyyy/MM/dd", "yyyyMMdd", "dd.MM.yyyy", "d/M/yyyy",
        "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd'T'HH:mm:ssK",
        "dd/MM/yyyy HH:mm", "dd/MM/yyyy HH:mm:ss", "MM/dd/yyyy HH:mm", "dd-MM-yyyy HH:mm"
    ];

    private static readonly Regex DiaColuna = new(@"^(?<p>[A-Za-z_]*?)(?<n>0?[1-9]|[12][0-9]|3[01])$", RegexOptions.Compiled);

    public static RelatorioInspeccao Inspeccionar(byte[] bruto, IReadOnlyDictionary<string, LocalObservacao> existentes,
        OpcoesOnboarding o, OpcoesObservacoes obs)
    {
        var porConfirmar = new List<string>
        {
            "Fuso horário das horas do ficheiro (proposto: Africa/Luanda).",
            "Hora de início do dia de observação (proposto: 00h; muitas estações lêem às 06h ou 09h).",
            "Se a data de um valor diário é o dia da chuva ou o dia da leitura (proposto: dia da chuva).",
            "Unidade e códigos de valor em falta.",
            "Coordenadas e província de cada estação nova."
        };
        var codificacao = "utf-8";
        string texto;
        try { texto = LeitorTabela.Texto(bruto, codificacao); }
        catch (ValidacaoException)
        {
            codificacao = "windows-1252";
            texto = LeitorTabela.Texto(bruto, codificacao);
            porConfirmar.Add("Codificação: o ficheiro não é UTF-8; proposto windows-1252 (confirmar acentos nos nomes).");
        }
        var inicio = texto.TrimStart();

        // Canónico ou JSON
        if (inicio.StartsWith('{') || inicio.StartsWith('['))
        {
            if (inicio.StartsWith('{') && Regex.IsMatch(inicio, "\"contrato\"\\s*:\\s*\"observacao_v"))
                return Canonico(codificacao, porConfirmar);
            return Json(bruto, texto, codificacao, existentes, o, obs, porConfirmar);
        }

        var linhas = LeitorTabela.Linhas(texto);
        var (sep, saltar) = Separador(linhas);
        var cab = LeitorTabela.Partir(linhas[saltar], sep).Select(c => c.Trim()).ToList();
        if (cab.Contains("hashBruto", StringComparer.OrdinalIgnoreCase) && cab.Contains("versaoConjunto", StringComparer.OrdinalIgnoreCase))
            return Canonico(codificacao, porConfirmar);
        var tabela = LeitorTabela.Csv(texto, sep.ToString(), saltar);
        var separadorDecimal = sep == ';' && tabela.Linhas.Take(200).SelectMany(l => l.Celulas).Any(c => Regex.IsMatch(c, @"^-?\d+,\d+$")) ? "," : ".";
        return Tabular(bruto, FormatoMapeamento.Csv, tabela, codificacao, sep == '\t' ? "\\t" : sep.ToString(), separadorDecimal, saltar, null,
            existentes, o, obs, porConfirmar);
    }

    private static RelatorioInspeccao Canonico(string codificacao, List<string> porConfirmar) =>
        new(FormatoMapeamento.Canonico, codificacao, null, 0, [], LayoutTabela.Longo, new ColunasMapeamento(), "", false, null, null, 0, 0, [], [],
            UnidadeValor.Mm, "Ficheiro já no contrato observacao_v1 (mm).", [], 0, 0, [], 0, 0, [],
            ["Ficheiro já no contrato observacao_v1: só falta validar e aceitar."], new ConfigMapeamento());

    private static RelatorioInspeccao Json(byte[] bruto, string texto, string codificacao, IReadOnlyDictionary<string, LocalObservacao> existentes,
        OpcoesOnboarding o, OpcoesObservacoes obs, List<string> porConfirmar)
    {
        string? caminho = null;
        using (var doc = JsonDocument.Parse(texto))
        {
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
                caminho = doc.RootElement.EnumerateObject().FirstOrDefault(p => p.Value.ValueKind == JsonValueKind.Array).Name;
        }
        var tabela = LeitorTabela.Json(texto, caminho);
        return Tabular(bruto, FormatoMapeamento.Json, tabela, codificacao, ",", ".", 0, caminho, existentes, o, obs, porConfirmar);
    }

    /// <summary>Separador: o que aparece o mesmo número de vezes (≥ 1) nas linhas de dados; o cabeçalho é a primeira linha com esse número.</summary>
    private static (char Sep, int Saltar) Separador(IReadOnlyList<string> linhas)
    {
        var amostra = linhas.Where(l => !string.IsNullOrWhiteSpace(l)).Take(60).ToList();
        var dados = amostra.Skip(Math.Max(0, amostra.Count - 30)).ToList();
        var melhor = (Sep: ',', Colunas: 0, Consistencia: -1.0);
        foreach (var s in new[] { ';', ',', '\t', '|' })
        {
            var contagens = dados.Select(l => LeitorTabela.Partir(l, s).Count - 1).Where(n => n > 0).ToList();
            if (contagens.Count == 0) continue;
            var moda = contagens.GroupBy(n => n).OrderByDescending(g => g.Count()).First();
            var consistencia = (double)moda.Count() / dados.Count;
            if (consistencia > melhor.Consistencia + 0.05 || (Math.Abs(consistencia - melhor.Consistencia) <= 0.05 && moda.Key > melhor.Colunas))
                melhor = (s, moda.Key, consistencia);
        }
        for (var i = 0; i < linhas.Count; i++)
            if (!string.IsNullOrWhiteSpace(linhas[i]) && LeitorTabela.Partir(linhas[i], melhor.Sep).Count - 1 == melhor.Colunas)
                return (melhor.Sep, i);
        return (melhor.Sep, 0);
    }

    private static string Normal(string s)
    {
        var d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in d)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(ch))
                sb.Append(char.ToLowerInvariant(ch));
        return sb.ToString();
    }

    private static string? Procurar(IReadOnlyList<string> cab, IEnumerable<string> usados, params string[] chaves)
    {
        var livres = cab.Where(c => !usados.Contains(c)).ToList();
        foreach (var k in chaves)
        {
            var exacto = livres.FirstOrDefault(c => Normal(c) == k);
            if (exacto is not null) return exacto;
        }
        foreach (var k in chaves.Where(k => k.Length >= 3))
        {
            var parcial = livres.FirstOrDefault(c => Normal(c).StartsWith(k) || Normal(c).Contains(k));
            if (parcial is not null) return parcial;
        }
        return null;
    }

    private static RelatorioInspeccao Tabular(byte[] bruto, FormatoMapeamento formato, Tabela tabela, string codificacao, string separador,
        string separadorDecimal, int saltar, string? caminho, IReadOnlyDictionary<string, LocalObservacao> existentes,
        OpcoesOnboarding o, OpcoesObservacoes obs, List<string> porConfirmar)
    {
        var cab = tabela.Cabecalho;
        var usados = new List<string>();
        string? Usar(string? c) { if (c is not null) usados.Add(c); return c; }

        // Largo: colunas com os números dos dias (1..31, D01..D31, dia_1...).
        var dias = cab.Select(c => (Coluna: c, M: DiaColuna.Match(c.Trim()))).Where(x => x.M.Success).ToList();
        var largo = dias.Select(x => int.Parse(x.M.Groups["n"].Value)).Distinct().Count() >= 28;
        string? modeloDias = null;
        if (largo)
        {
            var d1 = dias.First(x => int.Parse(x.M.Groups["n"].Value) == 1);
            modeloDias = d1.M.Groups["p"].Value + (d1.M.Groups["n"].Value.StartsWith('0') ? "{dia:00}" : "{dia}");
            usados.AddRange(dias.Select(x => x.Coluna));
        }

        var colunas = new ColunasMapeamento
        {
            Estacao = Usar(Procurar(cab, usados, "estacao", "station", "codigoestacao", "codestacao", "codigo", "posto", "stationid", "site", "id")),
            Latitude = Usar(Procurar(cab, usados, "latitude", "lat")),
            Longitude = Usar(Procurar(cab, usados, "longitude", "lon", "long", "lng")),
            Altitude = Usar(Procurar(cab, usados, "altitude", "alt", "elevacao", "elevation"))
        };
        if (largo)
            colunas = colunas with { Ano = Usar(Procurar(cab, usados, "ano", "year")), Mes = Usar(Procurar(cab, usados, "mes", "month")) };
        else
        {
            var data = Usar(Procurar(cab, usados, "datahora", "timestamp", "data", "date", "fecha", "dia", "datetime", "time"));
            var hora = Usar(Procurar(cab, usados, "hora", "hour"));
            var valor = Usar(Procurar(cab, usados, "precipitacao", "precip", "chuva", "rain", "prcp", "rr", "mm", "valor", "value", "acumulado", "acum", "total", "pr"));
            // Sem nome reconhecido: se sobra uma única coluna quase sempre numérica, é provavelmente o valor (a confirmar).
            if (valor is null)
            {
                var numericas = cab.Where(c => !usados.Contains(c)).Where(c =>
                {
                    var i = tabela.Coluna(c);
                    var cel = tabela.Linhas.Take(200).Select(l => i < l.Celulas.Count ? l.Celulas[i].Trim() : "").Where(x => x.Length > 0).ToList();
                    return cel.Count > 0 && cel.Count(x => LeitorTabela.Numero(x, separadorDecimal, out _)) >= 0.8 * cel.Count;
                }).ToList();
                if (numericas.Count == 1)
                {
                    valor = Usar(numericas[0]);
                    porConfirmar.Add($"A coluna de valor \"{valor}\" foi escolhida por ser a única numérica que sobra: confirme.");
                }
            }
            colunas = colunas with { Data = data, Hora = hora, Valor = valor };
        }

        // Formato de data.
        var formatoData = "yyyy-MM-dd";
        var ambigua = false;
        if (!largo && colunas.Data is not null)
        {
            var iData = tabela.Coluna(colunas.Data);
            var amostra = tabela.Linhas.Take(500).Select(l => iData < l.Celulas.Count ? l.Celulas[iData].Trim() : "").Where(s => s.Length > 0).ToList();
            var validos = FormatosData.Where(f => amostra.Count > 0 && amostra.All(s =>
                DateTime.TryParseExact(s, f, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
                || ((f.Contains('K')) && DateTimeOffset.TryParseExact(s, f, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)))).ToList();
            if (validos.Count == 0)
                porConfirmar.Add($"Formato de data não reconhecido (ex.: \"{amostra.FirstOrDefault()}\"): indique-o em formatoData.");
            else
            {
                formatoData = validos[0];
                ambigua = validos.Contains("dd/MM/yyyy") && validos.Contains("MM/dd/yyyy");
                if (ambigua)
                {
                    formatoData = "dd/MM/yyyy";
                    porConfirmar.Add("Data ambígua (nenhum dia acima de 12 na amostra): proposto dd/MM/yyyy, confirmar se não é MM/dd/yyyy.");
                }
            }
        }

        // Códigos de falta suspeitos na(s) coluna(s) de valor.
        var colunasValor = largo ? dias.Select(d => tabela.Coluna(d.Coluna)).ToList() : [tabela.Coluna(colunas.Valor)];
        var tokens = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var numeros = new List<decimal>();
        foreach (var l in tabela.Linhas)
        foreach (var i in colunasValor.Where(i => i >= 0 && i < l.Celulas.Count))
        {
            var t = l.Celulas[i].Trim();
            if (LeitorTabela.Numero(t, separadorDecimal, out var v))
            {
                if (v <= -90) tokens[t] = tokens.GetValueOrDefault(t) + 1;
                else numeros.Add(v);
            }
            else tokens[t] = tokens.GetValueOrDefault(t) + 1;
        }
        var suspeitos = tokens.OrderByDescending(t => t.Value).Select(t => new CodigoFaltaSuspeito(t.Key, t.Value)).ToList();
        var codigosFalta = new[] { "" }.Concat(suspeitos.Select(s => s.Codigo)
            .Where(c => c.Length > 0 && (o.CodigosFaltaConhecidos.Contains(c, StringComparer.OrdinalIgnoreCase) || (LeitorTabela.Numero(c, ".", out var n) && n <= -90))))
            .Distinct().ToArray();
        var naoReconhecidos = suspeitos.Where(s => s.Codigo.Length > 0 && !codigosFalta.Contains(s.Codigo)).ToList();
        if (naoReconhecidos.Count > 0)
            porConfirmar.Add($"Textos na coluna de valor que não são números nem códigos de falta conhecidos: {string.Join(", ", naoReconhecidos.Take(5).Select(s => $"\"{s.Codigo}\" ({s.Ocorrencias}×)"))}.");

        // Unidade provável.
        var temHora = colunas.Hora is not null || formatoData.Contains('H');
        var unidade = UnidadeValor.Mm;
        var razao = "Valores compatíveis com milímetros.";
        var iEst = tabela.Coluna(colunas.Estacao);
        if (temHora && !largo && colunas.Data is not null && colunas.Valor is not null)
        {
            var iData = tabela.Coluna(colunas.Data);
            var iVal = tabela.Coluna(colunas.Valor);
            // A leitura das 00:00 fecha o dia anterior (é o total desse dia): não conta como a primeira do dia seguinte.
            var dias2 = tabela.Linhas
                .Select(l => (Est: iEst >= 0 ? Cel(l, iEst) : "", Partes: Cel(l, iData).Split(' ', 'T'), Ok: LeitorTabela.Numero(Cel(l, iVal), separadorDecimal, out var v), V: v))
                .Where(x => x.Ok && x.V > -90 && !(x.Partes.Length > 1 && x.Partes[1].TrimEnd('Z').Replace(":", "").Trim('0').Length == 0))
                .Select(x => (x.Est, Dia: x.Partes[0], x.Ok, x.V)).GroupBy(x => (x.Est, x.Dia)).Where(g => g.Count() >= 3).ToList();
            var monotonos = dias2.Count(g => g.Zip(g.Skip(1)).All(p => p.Second.V >= p.First.V));
            if (dias2.Count > 0 && monotonos >= 0.9 * dias2.Count && dias2.Any(g => g.Last().V > g.First().V))
            {
                unidade = UnidadeValor.AcumuladoDesde00h;
                razao = $"Em {monotonos} de {dias2.Count} dias as leituras só sobem dentro do dia e recomeçam no dia seguinte: acumulado desde as 00h (a desacumular).";
            }
        }
        else if (numeros.Count > 0)
        {
            var maxDiario = numeros.Max();
            if (maxDiario < o.MaximoDiarioSuspeitoPolegadas && numeros.Count(n => n > 0) >= 10)
            {
                unidade = UnidadeValor.Polegadas;
                razao = $"O maior valor diário é {maxDiario.ToString(CultureInfo.InvariantCulture)}: em mm seria pouco provável numa estação chuvosa; provável polegadas.";
            }
        }
        if (unidade != UnidadeValor.Mm) porConfirmar.Add($"Unidade proposta {UnidadeValorJsonConverter.Nomes[unidade]}: {razao}");

        // Tabela de estações proposta.
        var codigos = iEst >= 0
            ? tabela.Linhas.Select(l => Cel(l, iEst)).Where(s => s.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s => s).ToList()
            : [];
        var estacoes = new Dictionary<string, EstacaoMapeada>(StringComparer.OrdinalIgnoreCase);
        var temCoords = colunas.Latitude is not null && colunas.Longitude is not null;
        foreach (var c in codigos)
            estacoes[c] = existentes.ContainsKey(c) || temCoords
                ? new EstacaoMapeada { Codigo = c }
                : new EstacaoMapeada { Codigo = c, Latitude = null, Longitude = null, Provincia = null };
        var desconhecidos = codigos.Where(c => !existentes.ContainsKey(c)).ToList();

        var proposto = new ConfigMapeamento
        {
            Codificacao = codificacao,
            Separador = separador,
            Decimal = separadorDecimal,
            LinhasSaltar = saltar,
            Layout = largo ? LayoutTabela.Largo : LayoutTabela.Longo,
            Colunas = colunas,
            ColunasDias = modeloDias,
            CaminhoRegistos = caminho,
            FormatoData = formatoData,
            FormatoHora = colunas.Hora is not null ? "HH:mm" : null,
            Unidade = unidade,
            CodigosEmFalta = codigosFalta,
            Estacoes = estacoes
        };

        // Aplicar a proposta em seco para contar.
        ResultadoMapeamento? r = null;
        var ocorrencias = new List<ItemRelatorio>();
        if (proposto.Validar(formato) is { Count: 0 })
        {
            try
            {
                r = AplicacaoMapeamento.Aplicar(bruto, formato, proposto, existentes, o.MaxExemplos);
                ocorrencias.AddRange(r.Ocorrencias.Itens);
            }
            catch (ValidacaoException e) { porConfirmar.Add($"A proposta não se aplica: {e.Message}"); }
        }
        else porConfirmar.Add("A proposta está incompleta (ver colunas): corrija o mapeamento antes de validar.");

        var observacoes = r?.Observacoes ?? [];
        var lacunas = new List<LacunaDatas>();
        foreach (var porLocal in observacoes.GroupBy(x => x.Local.Codigo))
        {
            var ordenadas = porLocal.OrderBy(x => x.Inicio).ToList();
            for (var k = 1; k < ordenadas.Count; k++)
                if (ordenadas[k].Inicio > ordenadas[k - 1].Fim.AddDays(1))
                    lacunas.Add(new LacunaDatas(porLocal.Key, ordenadas[k - 1].Fim.AddDays(1), ordenadas[k].Inicio.AddDays(-1),
                        ordenadas[k].Inicio.DayNumber - ordenadas[k - 1].Fim.DayNumber - 1));
        }

        return new RelatorioInspeccao(formato, codificacao, formato == FormatoMapeamento.Csv ? separador : null, saltar, cab,
            proposto.Layout, colunas, formatoData, ambigua,
            observacoes.Count > 0 ? observacoes.Min(x => x.Inicio) : null, observacoes.Count > 0 ? observacoes.Max(x => x.Fim) : null,
            tabela.Linhas.Count, codigos.Count, codigos.Take(50).ToList(), desconhecidos.Take(50).ToList(),
            unidade, razao, suspeitos.Take(10).ToList(),
            ocorrencias.Where(i => i.Codigo.StartsWith("DIA_REPETIDO")).Sum(i => i.Contagem),
            lacunas.Sum(l => l.Dias), lacunas.Take(o.MaxExemplos).ToList(),
            observacoes.Count(x => x.Milimetros < 0),
            observacoes.Count(x => x.Milimetros > obs.LimiteMmPorDia * (x.Fim.DayNumber - x.Inicio.DayNumber + 1)),
            ocorrencias, porConfirmar, proposto);
    }

    private static string Cel(LinhaTabela l, int i) => i >= 0 && i < l.Celulas.Count ? l.Celulas[i].Trim() : "";
}
