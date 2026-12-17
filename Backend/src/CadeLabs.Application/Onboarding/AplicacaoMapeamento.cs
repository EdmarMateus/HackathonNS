using System.Globalization;
using CadeLabs.Application.Calculators;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Onboarding;

/// <summary>Um valor por local e período, já em mm, pronto para o contrato observacao_v1.</summary>
/// <param name="EstacaoFonte">Código da estação tal como vem no ficheiro.</param>
/// <param name="Origem">Onde está no ficheiro (ex.: "linha 12", "linha 4, coluna D05", "linhas 30–54").</param>
public record ObservacaoMapeada(string EstacaoFonte, LocalMapeado Local, DateOnly Inicio, DateOnly Fim, Granularidade Granularidade,
    decimal? Milimetros, string Origem)
{
    /// <summary>Texto da célula antes de converter (fecho dos dados, D4). Nulo quando o valor resulta de várias leituras.</summary>
    public string? ValorBruto { get; init; }
    /// <summary>Código de falta encontrado (o texto da célula), quando o valor está em falta.</summary>
    public string? CodigoFalta { get; init; }
}

/// <summary>O local de observação a que uma estação da fonte corresponde.</summary>
public record LocalMapeado(string Codigo, TipoLocalObservacao Tipo, double Latitude, double Longitude, double? Altitude, Provincia? Provincia);

/// <summary>Valor tal como lido, antes da conversão (para a inspecção procurar unidade e códigos de falta).</summary>
public record ValorBruto(string EstacaoFonte, string Texto, decimal? Numero, bool CodigoFalta, string Origem);

public record ResultadoMapeamento(
    IReadOnlyList<ObservacaoMapeada> Observacoes,
    IReadOnlyList<ValorBruto> ValoresBrutos,
    int LinhasLidas,
    IReadOnlyDictionary<string, LocalMapeado> Locais,
    ColectorOcorrencias Ocorrencias);

/// <summary>
/// Aplica um mapeamento a um ficheiro bruto: lê, converte para mm, desacumula, junta por dia de observação e resolve as
/// estações. Função pura e determinista. Nunca corrige um valor em silêncio: o que não se consegue ler fica como erro,
/// o que falta fica em falta (null), e cada decisão aparece no relatório.
/// </summary>
public static class AplicacaoMapeamento
{
    public const decimal MmPorPolegada = 25.4m;

    private sealed record Leitura(string Estacao, DateOnly? Dia, DateTime? Instante, decimal? Valor, string Origem, string? Texto = null);

    /// <param name="locaisExistentes">Locais já registados, por código (dão coordenadas a estações sem coordenadas no mapeamento).</param>
    public static ResultadoMapeamento Aplicar(byte[] bruto, FormatoMapeamento formato, ConfigMapeamento c,
        IReadOnlyDictionary<string, LocalObservacao> locaisExistentes, int maxExemplos)
    {
        var oc = new ColectorOcorrencias(maxExemplos);
        var texto = LeitorTabela.Texto(bruto, c.Codificacao);
        var tabela = formato == FormatoMapeamento.Json ? LeitorTabela.Json(texto, c.CaminhoRegistos) : LeitorTabela.Csv(texto, c.Separador, c.LinhasSaltar);
        var brutos = new List<ValorBruto>();
        var vazio = new ResultadoMapeamento([], brutos, tabela.Linhas.Count, new Dictionary<string, LocalMapeado>(), oc);

        int Col(string campo, string? nome, bool obrigatoria)
        {
            if (string.IsNullOrWhiteSpace(nome)) return -1;
            var i = tabela.Coluna(nome);
            if (i < 0 && obrigatoria)
                oc.Erro("COLUNA_INEXISTENTE", "Uma coluna do mapeamento não existe no cabeçalho do ficheiro.",
                    $"{campo} = \"{nome}\"; cabeçalho: {string.Join(" | ", tabela.Cabecalho)}");
            return i;
        }

        var cEst = Col("colunas.estacao", c.Colunas.Estacao, true);
        var cLat = Col("colunas.latitude", c.Colunas.Latitude, true);
        var cLon = Col("colunas.longitude", c.Colunas.Longitude, true);
        var cAlt = Col("colunas.altitude", c.Colunas.Altitude, true);
        var unicaEstacao = c.Estacoes.Count == 1 ? c.Estacoes.Keys.First() : null;

        var leituras = new List<Leitura>();
        var coordsDoFicheiro = new Dictionary<string, (double Lat, double Lon, double? Alt)>(StringComparer.OrdinalIgnoreCase);

        string? Estacao(LinhaTabela l)
        {
            var e = cEst >= 0 ? Celula(l, cEst) : unicaEstacao;
            if (string.IsNullOrWhiteSpace(e))
            {
                oc.Erro("ESTACAO_EM_FALTA", "Linha sem código de estação.", $"linha {l.Numero}");
                return null;
            }
            if (cLat >= 0 && cLon >= 0 && !coordsDoFicheiro.ContainsKey(e)
                && double.TryParse(Celula(l, cLat).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var la)
                && double.TryParse(Celula(l, cLon).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var lo))
                coordsDoFicheiro[e] = (la, lo, cAlt >= 0 && double.TryParse(Celula(l, cAlt).Replace(',', '.'), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out var al) ? al : null);
            return e.Trim();
        }

        decimal? Valor(string estacao, string celula, string origem, out bool ok)
        {
            ok = true;
            var t = celula.Trim();
            var falta = c.CodigosEmFalta.Any(f => f.Trim().Equals(t, StringComparison.OrdinalIgnoreCase)
                                                  || (LeitorTabela.Numero(f, ".", out var nf) && LeitorTabela.Numero(t, c.Decimal, out var nt) && nf == nt))
                        || t.Length == 0;
            if (falta) { brutos.Add(new ValorBruto(estacao, t, null, true, origem)); return null; }
            if (!LeitorTabela.Numero(t, c.Decimal, out var v))
            {
                brutos.Add(new ValorBruto(estacao, t, null, false, origem));
                oc.Erro("VALOR_ILEGIVEL", "Valor que não é número nem código de falta do mapeamento (acrescente-o a codigosEmFalta se for um).",
                    $"{origem}: \"{t}\"");
                ok = false;
                return null;
            }
            brutos.Add(new ValorBruto(estacao, t, v, false, origem));
            return v;
        }

        if (c.Layout == LayoutTabela.Longo)
        {
            var cData = Col("colunas.data", c.Colunas.Data, true);
            var cHora = Col("colunas.hora", c.Colunas.Hora, true);
            var cVal = Col("colunas.valor", c.Colunas.Valor, true);
            if (oc.TemErros) return vazio;
            foreach (var l in tabela.Linhas)
            {
                var origem = $"linha {l.Numero}";
                var est = Estacao(l);
                if (est is null) continue;
                var textoValor = Celula(l, cVal).Trim();
                var v = Valor(est, textoValor, origem, out var ok);
                if (!ok) continue;
                var textoData = Celula(l, cData) + (cHora >= 0 ? " " + Celula(l, cHora) : "");
                var formatoData = c.FormatoData + (cHora >= 0 ? " " + (c.FormatoHora ?? "HH:mm") : "");
                if (c.TemHora)
                {
                    if (!Instante(textoData, formatoData, c.Fuso(), out var t))
                    { oc.Erro("DATA_ILEGIVEL", $"Data/hora que não segue o formato \"{formatoData}\".", $"{origem}: \"{textoData}\""); continue; }
                    leituras.Add(new Leitura(est, null, t, v, origem, textoValor));
                }
                else
                {
                    if (!DateOnly.TryParseExact(textoData.Trim(), c.FormatoData, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                    { oc.Erro("DATA_ILEGIVEL", $"Data que não segue o formato \"{c.FormatoData}\".", $"{origem}: \"{textoData}\""); continue; }
                    leituras.Add(new Leitura(est, c.DataDoValor == DataDoValor.FimDoDia ? d.AddDays(-1) : d, null, v, origem, textoValor));
                }
            }
        }
        else
        {
            var cAno = Col("colunas.ano", c.Colunas.Ano, true);
            var cMes = Col("colunas.mes", c.Colunas.Mes, true);
            var colDia = new int[32];
            for (var dia = 1; dia <= 31; dia++)
                colDia[dia] = Col($"colunasDias (dia {dia})", NomeColunaDia(c.ColunasDias!, dia), dia <= 28);
            if (oc.TemErros) return vazio;
            foreach (var l in tabela.Linhas)
            {
                var est = Estacao(l);
                if (est is null) continue;
                if (!int.TryParse(Celula(l, cAno), out var ano) || !int.TryParse(Celula(l, cMes), out var mes) || ano is < 1800 or > 2200 || mes is < 1 or > 12)
                { oc.Erro("DATA_ILEGIVEL", "Ano ou mês inválido.", $"linha {l.Numero}: ano \"{Celula(l, cAno)}\", mês \"{Celula(l, cMes)}\""); continue; }
                var diasMes = DateTime.DaysInMonth(ano, mes);
                for (var dia = 1; dia <= 31; dia++)
                {
                    if (colDia[dia] < 0) continue;
                    var origem = $"linha {l.Numero}, coluna {tabela.Cabecalho[colDia[dia]]}";
                    var textoValor = Celula(l, colDia[dia]).Trim();
                    var v = Valor(est, textoValor, origem, out var ok);
                    if (!ok) continue;
                    if (dia > diasMes)
                    {
                        if (v is not null)
                            oc.Erro("DIA_INEXISTENTE", "Valor num dia que não existe neste mês.", $"{origem}: {ano}-{mes:00}-{dia:00}");
                        brutos.RemoveAt(brutos.Count - 1);
                        continue;
                    }
                    leituras.Add(new Leitura(est, new DateOnly(ano, mes, dia), null, v, origem, textoValor));
                }
            }
        }

        var locais = ResolverLocais(leituras.Select(l => l.Estacao).Distinct(StringComparer.OrdinalIgnoreCase), c, coordsDoFicheiro, locaisExistentes, oc);
        var observacoes = new List<ObservacaoMapeada>();
        foreach (var porEstacao in leituras.GroupBy(l => l.Estacao, StringComparer.OrdinalIgnoreCase))
        {
            if (!locais.TryGetValue(porEstacao.Key, out var local)) continue;
            observacoes.AddRange(c.TemHora
                ? SubDiarias(porEstacao.Key, local, porEstacao.ToList(), c, oc)
                : Diarias(porEstacao.Key, local, porEstacao.ToList(), c, oc));
        }
        return new ResultadoMapeamento(observacoes.OrderBy(o => o.Local.Codigo).ThenBy(o => o.Inicio).ToList(), brutos, tabela.Linhas.Count, locais, oc);
    }

    public static string NomeColunaDia(string modelo, int dia) =>
        modelo.Replace("{dia:00}", dia.ToString("00")).Replace("{dia}", dia.ToString(CultureInfo.InvariantCulture));

    private static string Celula(LinhaTabela l, int i) => i >= 0 && i < l.Celulas.Count ? l.Celulas[i].Trim() : "";

    /// <summary>Hora local no fuso do mapeamento. Se o texto trouxer o desvio (K ou z no formato), converte-se para esse fuso.</summary>
    private static bool Instante(string texto, string formato, TimeZoneInfo fuso, out DateTime local)
    {
        local = default;
        if (formato.Contains('K') || formato.Contains('z'))
        {
            if (!DateTimeOffset.TryParseExact(texto.Trim(), formato, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto)) return false;
            local = TimeZoneInfo.ConvertTime(dto, fuso).DateTime;
            return true;
        }
        return DateTime.TryParseExact(texto.Trim(), formato, CultureInfo.InvariantCulture, DateTimeStyles.None, out local);
    }

    private static decimal Converter(decimal v, UnidadeValor u, int dias) => u switch
    {
        UnidadeValor.Polegadas => Arredondamento.MmGuardado(v * MmPorPolegada),
        UnidadeValor.MmDia => v * dias,
        _ => v
    };

    /// <summary>Valores com data e sem hora: um por dia (ou pêntada/década) e por estação. Repetidos nunca se somam.</summary>
    private static IEnumerable<ObservacaoMapeada> Diarias(string estacao, LocalMapeado local, List<Leitura> leituras, ConfigMapeamento c, ColectorOcorrencias oc)
    {
        foreach (var dia in leituras.GroupBy(l => l.Dia!.Value).OrderBy(g => g.Key))
        {
            var inicio = dia.Key;
            var fim = c.Granularidade switch
            {
                Granularidade.Pentada => PeriodoObservacao.Pentada(inicio).Fim,
                Granularidade.Decada => inicio.Day <= 20 ? inicio.AddDays(9) : new DateOnly(inicio.Year, inicio.Month, DateTime.DaysInMonth(inicio.Year, inicio.Month)),
                _ => inicio
            };
            if (PeriodoObservacao.Classificar(inicio, fim) != c.Granularidade)
            {
                oc.Erro("PERIODO_NAO_ALINHADO", $"A data não é o início de uma {c.Granularidade.ToString().ToLowerInvariant()}.", $"{dia.First().Origem}: {inicio:yyyy-MM-dd}");
                continue;
            }
            var valores = dia.Select(l => l.Valor).Distinct().ToList();
            if (dia.Count() > 1)
            {
                if (valores.Count > 1)
                {
                    oc.Erro("DIA_REPETIDO_COM_VALOR_DIFERENTE", "O mesmo dia e estação aparece mais de uma vez com valores diferentes.",
                        $"{estacao} {inicio:yyyy-MM-dd}: {string.Join(" / ", dia.Select(l => $"{l.Origem} = {Txt(l.Valor)}"))}");
                    continue;
                }
                oc.Aviso("DIA_REPETIDO", "O mesmo dia e estação aparece mais de uma vez com o mesmo valor: conta uma vez.",
                    $"{estacao} {inicio:yyyy-MM-dd}: {string.Join(", ", dia.Select(l => l.Origem))}");
            }
            var dias = PeriodoObservacao.Dias(inicio, fim);
            yield return new ObservacaoMapeada(estacao, local, inicio, fim, c.Granularidade,
                valores[0] is { } v ? Converter(v, c.Unidade, dias) : null, dia.First().Origem)
            {
                ValorBruto = dia.First().Texto,
                CodigoFalta = valores[0] is null ? dia.First().Texto ?? "" : null
            };
        }
    }

    private sealed record Intervalo(DateTime De, DateTime Ate, decimal? Mm, string Origem);

    /// <summary>
    /// Leituras com hora → incrementos em intervalos (de, até] → soma por dia de observação [D + HoraInicioDia, D+1 + HoraInicioDia).
    /// Um dia só tem valor se os intervalos o cobrem por inteiro e sem falhas; senão fica em falta (nunca uma soma parcial).
    /// Acumulado desde as 00h: o incremento é a diferença para a leitura anterior do mesmo dia (a primeira conta desde as 00h);
    /// uma leitura às 00:00 fecha o dia anterior se não for menor do que a última desse dia.
    /// </summary>
    private static IEnumerable<ObservacaoMapeada> SubDiarias(string estacao, LocalMapeado local, List<Leitura> leituras, ConfigMapeamento c, ColectorOcorrencias oc)
    {
        var ordenadas = leituras.OrderBy(l => l.Instante).ToList();
        foreach (var rep in ordenadas.GroupBy(l => l.Instante).Where(g => g.Count() > 1))
        {
            if (rep.Select(l => l.Valor).Distinct().Count() > 1)
                oc.Erro("DIA_REPETIDO_COM_VALOR_DIFERENTE", "A mesma estação e hora aparece mais de uma vez com valores diferentes.",
                    $"{estacao} {rep.Key:yyyy-MM-dd HH:mm}: {string.Join(" / ", rep.Select(l => $"{l.Origem} = {Txt(l.Valor)}"))}");
            else
                oc.Aviso("DIA_REPETIDO", "A mesma estação e hora aparece mais de uma vez com o mesmo valor: conta uma vez.",
                    $"{estacao} {rep.Key:yyyy-MM-dd HH:mm}: {string.Join(", ", rep.Select(l => l.Origem))}");
        }
        ordenadas = ordenadas.GroupBy(l => l.Instante).Where(g => g.Select(l => l.Valor).Distinct().Count() == 1).Select(g => g.First()).ToList();

        var intervalos = new List<Intervalo>();
        if (c.Unidade == UnidadeValor.AcumuladoDesde00h)
        {
            DateTime? diaAberto = null;
            DateTime anteriorT = default;
            decimal anteriorV = 0;
            foreach (var l in ordenadas)
            {
                var t = l.Instante!.Value;
                var fecho = t.TimeOfDay == TimeSpan.Zero && diaAberto == t.Date.AddDays(-1) && (l.Valor is null || l.Valor >= anteriorV);
                if (!fecho && diaAberto != t.Date)
                {
                    // Recomeço às 00h: o primeiro incremento do dia conta desde as 00:00.
                    diaAberto = t.Date;
                    anteriorT = t.Date;
                    anteriorV = 0;
                    if (t.TimeOfDay == TimeSpan.Zero)
                    {
                        // 00:00 sem o dia anterior aberto: um valor > 0 é o total desse dia (das 00h às 24h); 0 ou vazio só abre o dia.
                        if (l.Valor is > 0) intervalos.Add(new Intervalo(t.AddDays(-1), t, l.Valor, l.Origem));
                        continue;
                    }
                }
                if (l.Valor is null) continue; // acumulado: a leitura seguinte cobre o intervalo
                if (l.Valor < anteriorV)
                {
                    oc.Erro("ACUMULADO_DECRESCENTE", "Num acumulado desde as 00h, uma leitura é menor do que a anterior do mesmo dia (não se corrige).",
                        $"{estacao} {l.Origem}: {anteriorV.ToString(CultureInfo.InvariantCulture)} → {l.Valor.Value.ToString(CultureInfo.InvariantCulture)}");
                    intervalos.Add(new Intervalo(anteriorT, t, null, l.Origem));
                }
                else intervalos.Add(new Intervalo(anteriorT, t, l.Valor - anteriorV, l.Origem));
                anteriorT = t;
                anteriorV = l.Valor.Value;
                if (fecho) diaAberto = null;
            }
        }
        else
        {
            if (ordenadas.Count > 0)
                oc.Aviso("PRIMEIRA_LEITURA_SEM_INICIO", "A primeira leitura de cada estação não tem início conhecido e não entra nas somas.",
                    $"{estacao} {ordenadas[0].Origem}");
            for (var k = 1; k < ordenadas.Count; k++)
            {
                var l = ordenadas[k];
                var dias = (decimal)(l.Instante!.Value - ordenadas[k - 1].Instante!.Value).TotalDays;
                intervalos.Add(new Intervalo(ordenadas[k - 1].Instante!.Value, l.Instante!.Value,
                    l.Valor is { } v ? (c.Unidade == UnidadeValor.MmDia ? v * dias : Converter(v, c.Unidade, 1)) : null, l.Origem));
            }
        }
        if (intervalos.Count == 0) yield break;

        var inicioDia = TimeSpan.FromHours(c.HoraInicioDia);
        DateOnly DiaDe(DateTime t) => DateOnly.FromDateTime(t - inicioDia);
        var primeiro = DiaDe(intervalos.Min(i => i.De));
        var ultimo = DiaDe(intervalos.Max(i => i.Ate).AddTicks(-1));
        for (var d = primeiro; d <= ultimo; d = d.AddDays(1))
        {
            var w0 = d.ToDateTime(TimeOnly.MinValue) + inicioDia;
            var w1 = w0.AddDays(1);
            var dentro = intervalos.Where(i => i.De >= w0 && i.Ate <= w1).OrderBy(i => i.De).ToList();
            var atravessa = intervalos.FirstOrDefault(i => i.De < w0 && i.Ate > w0 || i.De < w1 && i.Ate > w1);
            if (atravessa is not null)
                oc.Aviso("INTERVALO_ATRAVESSA_DIA", "Um intervalo entre leituras atravessa o início do dia de observação: esse dia fica em falta.",
                    $"{estacao} {d:yyyy-MM-dd}: de {atravessa.De:yyyy-MM-dd HH:mm} a {atravessa.Ate:yyyy-MM-dd HH:mm} ({atravessa.Origem})");
            var cobre = atravessa is null && dentro.Count > 0 && dentro.All(i => i.Mm is not null) && Contiguo(dentro, w0, w1);
            if (!cobre && dentro.Count > 0 && atravessa is null)
                oc.Aviso("DIA_INCOMPLETO", "As leituras não cobrem o dia de observação inteiro (ou há uma leitura em falta): o dia fica em falta.",
                    $"{estacao} {d:yyyy-MM-dd} ({dentro.First().Origem} a {dentro.Last().Origem})");
            var origem = dentro.Count == 0 ? "sem leituras"
                : dentro.First().Origem == dentro.Last().Origem ? dentro.First().Origem
                : $"{dentro.First().Origem} a {dentro.Last().Origem}";
            yield return new ObservacaoMapeada(estacao, local, d, d, Granularidade.Diaria,
                cobre ? dentro.Sum(i => i.Mm!.Value) : null, origem);
        }
    }

    private static bool Contiguo(List<Intervalo> i, DateTime w0, DateTime w1)
    {
        if (i.Count == 0 || i[0].De != w0 || i[^1].Ate != w1) return false;
        for (var k = 1; k < i.Count; k++) if (i[k].De != i[k - 1].Ate) return false;
        return true;
    }

    private static Dictionary<string, LocalMapeado> ResolverLocais(IEnumerable<string> estacoes, ConfigMapeamento c,
        Dictionary<string, (double Lat, double Lon, double? Alt)> doFicheiro, IReadOnlyDictionary<string, LocalObservacao> existentes, ColectorOcorrencias oc)
    {
        var r = new Dictionary<string, LocalMapeado>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in estacoes)
        {
            var m = c.Estacoes.GetValueOrDefault(e);
            var codigo = string.IsNullOrWhiteSpace(m?.Codigo) ? e : m.Codigo!.Trim();
            var existente = existentes.GetValueOrDefault(codigo);
            double? lat = m?.Latitude ?? (doFicheiro.TryGetValue(e, out var f) ? f.Lat : existente?.Latitude);
            double? lon = m?.Longitude ?? (doFicheiro.TryGetValue(e, out var f2) ? f2.Lon : existente?.Longitude);
            double? alt = m?.Altitude ?? (doFicheiro.TryGetValue(e, out var f3) ? f3.Alt : existente?.Altitude);
            if (lat is null || lon is null)
            {
                oc.Erro("ESTACAO_SEM_COORDENADAS", "Estação sem coordenadas: indique-as na tabela de estações do mapeamento (ou mapeie-a para um local existente).",
                    $"\"{e}\"");
                continue;
            }
            r[e] = new LocalMapeado(codigo, m?.Tipo ?? existente?.Tipo ?? TipoLocalObservacao.Estacao, lat.Value, lon.Value, alt,
                m?.Provincia ?? existente?.Provincia);
        }
        return r;
    }

    private static string Txt(decimal? v) => v is { } x ? x.ToString(CultureInfo.InvariantCulture) : "em falta";
}
