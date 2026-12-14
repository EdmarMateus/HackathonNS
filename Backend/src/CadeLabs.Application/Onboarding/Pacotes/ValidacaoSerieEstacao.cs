using System.Globalization;
using System.Text.Json.Serialization;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Onboarding.Pacotes;

public record EstacaoDoFicheiro(string Nome, string NomeNormalizado, double Latitude, double Longitude, double? Altitude);

public record CoberturaAno(int Ano, int DiasEsperados, int DiasComLinha, int DiasComValor, decimal CompletudePct);

public record SequenciaZeros(DateOnly De, DateOnly Ate, int Dias);

public record ZerosDiaSemana(DayOfWeek Dia, int DiasComValor, int Zeros, decimal PercentagemZeros);

public record ValorFrequente(decimal Milimetros, int Ocorrencias, decimal PercentagemDosPositivos);

/// <summary>Como os valores com chuva estão distribuídos. Só descreve: nenhum valor é alterado.</summary>
/// <param name="SobreRepresentados">Valores muito mais frequentes do que os vizinhos (candidatos a degrau ou a preenchimento).</param>
/// <param name="Degrau">Passo da maior progressão regular entre os sobre-representados (ex.: 5 em 5,1; 10,1; 15,1), se houver.</param>
/// <param name="PercentagemNoDegrau">Dias com chuva cujo valor está nessa progressão; o resto são valores intermédios.</param>
public record ResolucaoValores(int DiasComChuva, IReadOnlyDictionary<int, int> CasasDecimais, IReadOnlyList<ValorFrequente> MaisFrequentes,
    IReadOnlyList<decimal> SobreRepresentados, decimal? Degrau, IReadOnlyList<decimal> ValoresDoDegrau, decimal PercentagemNoDegrau, string Descricao);

/// <summary>Verificações específicas de um ficheiro de uma só estação (além das do onboarding).</summary>
public record RelatorioSerieEstacao(
    EstacaoDoFicheiro? Estacao,
    Provincia? ProvinciaDaPasta,
    double? DistanciaCapitalKm,
    DateOnly? Primeira,
    DateOnly? Ultima,
    int Linhas,
    int DiasNoPeriodo,
    int DiasComValor,
    int ValoresEmFalta,
    int DiasSemLinha,
    int DatasRepetidas,
    decimal CompletudePct,
    int AnoNormalInicio,
    int AnoNormalFim,
    decimal CompletudeNormalPct,
    int AnosCompletosNormal,
    IReadOnlyList<CoberturaAno> CoberturaPorAno,
    IReadOnlyList<SequenciaZeros> ZerosSuspeitos,
    int DiasZeroSuspeitos,
    IReadOnlyList<ZerosDiaSemana> ZerosPorDiaSemana,
    ResolucaoValores Resolucao,
    decimal? MaximoMm,
    DateOnly? DiaMaximo,
    IReadOnlyList<ItemRelatorio> Verificacoes,
    bool TemErros)
{
    /// <summary>Valor por dia tal como lido (nulo = em falta). Para comparar estações; não sai no JSON.</summary>
    [JsonIgnore] public IReadOnlyDictionary<DateOnly, decimal?> Serie { get; init; } = new Dictionary<DateOnly, decimal?>();
    /// <summary>Dias com zero dentro de uma sequência suspeita (ficam com qualidade Suspeito ao aceitar).</summary>
    [JsonIgnore] public IReadOnlyList<DateOnly> DiasSuspeitos { get; init; } = [];
}

/// <summary>
/// Verificações de uma série diária de uma estação (função pura): metadados constantes, coordenadas em Angola e perto da
/// província da pasta, calendário completo, zeros suspeitos, resolução dos valores e período face à normal.
/// Nunca altera nem completa valores: só descreve e sinaliza.
/// </summary>
public static class ValidacaoSerieEstacao
{
    public static RelatorioSerieEstacao Verificar(Tabela tabela, ConfigMapeamento c, Provincia? provinciaDaPasta, OpcoesPacotes o,
        OpcoesClimatologia normal, int maxExemplos)
    {
        var oc = new ColectorOcorrencias(maxExemplos);
        int Col(string? nome) => tabela.Coluna(nome);
        var (cEst, cLat, cLon, cAlt, cData, cVal) = (Col(c.Colunas.Estacao), Col(c.Colunas.Latitude), Col(c.Colunas.Longitude),
            Col(c.Colunas.Altitude), Col(c.Colunas.Data), Col(c.Colunas.Valor));
        foreach (var (campo, i) in new[] { ("estacao", cEst), ("latitude", cLat), ("longitude", cLon), ("data", cData), ("valor", cVal) })
            if (i < 0) oc.Erro("COLUNA_INEXISTENTE", "Coluna obrigatória em falta para as verificações da estação.", campo);

        if (provinciaDaPasta is null)
            oc.Erro("PROVINCIA_DA_PASTA_DESCONHECIDA", "A província vem do nome da pasta, que não corresponde a nenhuma província.", "sem pasta ou nome desconhecido");

        // 1) Metadados da estação: iguais em todas as linhas.
        var nomes = new Dictionary<string, int>(StringComparer.Ordinal);
        var coords = new Dictionary<(double, double, double?), int>();
        var serie = new Dictionary<DateOnly, decimal?>();
        var textos = new Dictionary<DateOnly, string>();
        var repetidas = 0;
        foreach (var l in tabela.Linhas)
        {
            if (oc.TemErros && cData < 0) break;
            var origem = $"linha {l.Numero}";
            var nome = Cel(l, cEst);
            nomes[nome] = nomes.GetValueOrDefault(nome) + 1;
            if (Num(Cel(l, cLat), out var la) && Num(Cel(l, cLon), out var lo))
            {
                double? al = cAlt >= 0 && Num(Cel(l, cAlt), out var a) ? a : null;
                coords[(la, lo, al)] = coords.GetValueOrDefault((la, lo, al)) + 1;
            }
            else oc.Erro("COORDENADAS_ILEGIVEIS", "Latitude ou longitude que não é número.", $"{origem}: \"{Cel(l, cLat)}\", \"{Cel(l, cLon)}\"");

            if (!DateOnly.TryParseExact(Cel(l, cData), c.FormatoData, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia))
                continue; // a data ilegível é erro do onboarding (DATA_ILEGIVEL)
            var texto = Cel(l, cVal);
            decimal? valor = EmFalta(texto, c) ? null : LeitorTabela.Numero(texto, c.Decimal, out var v) ? v : null;
            if (serie.ContainsKey(dia))
            {
                repetidas++;
                if (serie[dia] != valor)
                    oc.Erro("DATA_REPETIDA_DIFERENTE", "A mesma data aparece com valores diferentes.", $"{origem}: {dia:yyyy-MM-dd} = \"{texto}\" e \"{textos[dia]}\"");
                else oc.Aviso("DATA_REPETIDA", "A mesma data aparece mais de uma vez (com o mesmo valor).", $"{origem}: {dia:yyyy-MM-dd}");
                continue;
            }
            serie[dia] = valor;
            textos[dia] = texto;
        }
        if (nomes.Count > 1)
            oc.Erro("ESTACOES_MULTIPLAS", "O ficheiro deve ter uma só estação.", string.Join("; ", nomes.Select(n => $"\"{n.Key}\" ({n.Value} linhas)")));
        if (coords.Count > 1)
            oc.Erro("COORDENADAS_INCONSISTENTES", "Latitude, longitude e altitude têm de ser iguais em todas as linhas: ficheiro rejeitado.",
                string.Join("; ", coords.OrderByDescending(x => x.Value).Select(x => $"({x.Key.Item1}, {x.Key.Item2}, alt {x.Key.Item3?.ToString(CultureInfo.InvariantCulture) ?? "?"}) em {x.Value} linhas")));

        EstacaoDoFicheiro? estacao = null;
        double? distanciaCapital = null;
        if (nomes.Count >= 1 && coords.Count >= 1)
        {
            var nome = nomes.MaxBy(n => n.Value).Key;
            var (la, lo, al) = coords.MaxBy(x => x.Value).Key;
            estacao = new EstacaoDoFicheiro(nome, NomeEstacao.Normalizar(nome), la, lo, al);
            if (string.IsNullOrEmpty(estacao.NomeNormalizado))
                oc.Erro("ESTACAO_SEM_NOME", "A estação não tem nome utilizável.", $"\"{nome}\"");
            // 2) Coordenadas em Angola e perto da província da pasta.
            if (!CatalogoProvincias.DentroDeAngola(la, lo))
                oc.Erro("FORA_DE_ANGOLA", "As coordenadas da estação estão fora de Angola.", $"({la}, {lo})");
            else if (provinciaDaPasta is { } p)
            {
                // TODO(P1f): verificar contra o polígono da província (hoje só a distância à capital, sem limites administrativos).
                var cap = CatalogoProvincias.Obter(p);
                distanciaCapital = Math.Round(DistanciaCalculator.Km(la, lo, cap.Latitude, cap.Longitude), 1);
                if (distanciaCapital > o.DistanciaMaximaCapitalKm)
                {
                    var maisProxima = CatalogoProvincias.Todas.MinBy(x => DistanciaCalculator.Km(la, lo, x.Latitude, x.Longitude))!;
                    oc.Aviso("PROVINCIA_DUVIDOSA", $"A estação está a mais de {o.DistanciaMaximaCapitalKm} km da capital da província da pasta.",
                        $"{distanciaCapital} km de {cap.Capital} ({cap.Nome}); capital mais próxima: {maisProxima.Capital} ({maisProxima.Nome})");
                }
            }
        }

        // 3) Calendário: dias sem linha e datas repetidas.
        var vazio = serie.Count == 0;
        var primeira = vazio ? (DateOnly?)null : serie.Keys.Min();
        var ultima = vazio ? (DateOnly?)null : serie.Keys.Max();
        var diasPeriodo = vazio ? 0 : ultima!.Value.DayNumber - primeira!.Value.DayNumber + 1;
        var semLinha = diasPeriodo - serie.Count;
        if (!vazio && semLinha > 0)
        {
            foreach (var (de, ate) in Lacunas(primeira!.Value, ultima!.Value, serie).Take(maxExemplos))
                oc.Aviso("DIAS_SEM_LINHA", "Dias do calendário sem linha no ficheiro (ficam em falta, nunca zero).", $"{de:yyyy-MM-dd} a {ate:yyyy-MM-dd}");
        }
        var emFalta = serie.Values.Count(v => v is null);
        if (emFalta > 0)
            oc.Aviso("VALORES_EM_FALTA", "Dias com linha mas sem valor (ficam em falta, nunca zero).",
                $"{emFalta} dias, ex.: {string.Join(", ", serie.Where(x => x.Value is null).Select(x => x.Key).Order().Take(3).Select(d => d.ToString("yyyy-MM-dd")))}");

        // 4) Zeros suspeitos: sequências longas na época das chuvas e zeros por dia da semana.
        var meses = o.MesesChuvosos.ToHashSet();
        var sequencias = new List<SequenciaZeros>();
        if (!vazio)
        {
            DateOnly? inicio = null;
            for (var d = primeira!.Value; d <= ultima!.Value.AddDays(1); d = d.AddDays(1))
            {
                var zero = d <= ultima && meses.Contains(d.Month) && serie.TryGetValue(d, out var v) && v == 0m;
                if (zero) { inicio ??= d; continue; }
                if (inicio is { } i0)
                {
                    var n = d.DayNumber - i0.DayNumber;
                    if (n >= o.DiasZerosSeguidosSuspeitos) sequencias.Add(new SequenciaZeros(i0, d.AddDays(-1), n));
                    inicio = null;
                }
            }
        }
        foreach (var s in sequencias.Take(maxExemplos))
            oc.Aviso("ZEROS_SUSPEITOS", $"{o.DiasZerosSeguidosSuspeitos} ou mais dias seguidos com 0 na época das chuvas: possível falta registada como zero " +
                                        "(ficam com qualidade Suspeito, fora da normal e do backtest sem decisão registada).",
                $"{s.De:yyyy-MM-dd} a {s.Ate:yyyy-MM-dd} ({s.Dias} dias)");
        var diasSuspeitos = sequencias.SelectMany(s => Enumerable.Range(0, s.Dias).Select(k => s.De.AddDays(k))).ToList();

        var porDiaSemana = Enum.GetValues<DayOfWeek>().Select(dw =>
        {
            var comValor = serie.Where(x => x.Key.DayOfWeek == dw && x.Value is not null).Select(x => x.Value!.Value).ToList();
            var zeros = comValor.Count(v => v == 0m);
            return new ZerosDiaSemana(dw, comValor.Count, zeros, comValor.Count == 0 ? 0 : Math.Round(100m * zeros / comValor.Count, 1));
        }).ToList();
        if (porDiaSemana.All(x => x.DiasComValor >= o.MinimoDiasPorDiaSemana))
        {
            var max = porDiaSemana.MaxBy(x => x.PercentagemZeros)!;
            var min = porDiaSemana.MinBy(x => x.PercentagemZeros)!;
            if (max.PercentagemZeros - min.PercentagemZeros > o.DesvioZerosDiaSemanaPp)
                oc.Aviso("ZEROS_POR_DIA_DA_SEMANA", $"A frequência de zeros varia mais de {o.DesvioZerosDiaSemanaPp} pontos entre dias da semana: " +
                                                     "possíveis dias não observados registados como zero.",
                    $"{max.Dia}: {max.PercentagemZeros}% de zeros; {min.Dia}: {min.PercentagemZeros}%");
        }

        // 5) Resolução: degraus regulares e valores intermédios (só descritos).
        var resolucao = Resolucao(serie, textos, c.Decimal, o);
        if (resolucao.Degrau is not null)
            oc.Aviso("RESOLUCAO_EM_DEGRAUS", "Parte dos valores cai numa progressão regular (pode vir de conversão de unidade ou de preenchimento). " +
                                             "Descrito, não alterado.", resolucao.Descricao);

        // 6) Extremos: o teto físico e os saltos improváveis são verificados pelo onboarding (ACIMA_DO_TETO, SALTO_IMPROVAVEL).
        var comValor = serie.Where(x => x.Value is not null).ToList();
        var maximo = comValor.Count == 0 ? (KeyValuePair<DateOnly, decimal?>?)null : comValor.MaxBy(x => x.Value);

        // 8) Período: cobertura por ano e face à janela da normal.
        var cobertura = new List<CoberturaAno>();
        if (!vazio)
            for (var ano = primeira!.Value.Year; ano <= ultima!.Value.Year; ano++)
                cobertura.Add(Cobertura(ano, serie));
        var anosNormal = Enumerable.Range(normal.AnoInicio, Math.Max(0, normal.AnoFim - normal.AnoInicio + 1)).Select(a => Cobertura(a, serie)).ToList();
        var esperadosNormal = anosNormal.Sum(a => a.DiasEsperados);
        var completudeNormal = esperadosNormal == 0 ? 0 : Math.Round(100m * anosNormal.Sum(a => a.DiasComValor) / esperadosNormal, 1);
        var anosCompletos = anosNormal.Count(a => a.CompletudePct >= o.CompletudeMinimaAnoPct);
        if (!vazio && anosCompletos < normal.MinimoAnos)
            oc.Aviso("NORMAL_INSUFICIENTE", $"Menos de {normal.MinimoAnos} anos com pelo menos {o.CompletudeMinimaAnoPct}% dos dias na janela da normal " +
                                            $"{normal.AnoInicio}–{normal.AnoFim}.", $"{anosCompletos} anos completos; completude na janela {completudeNormal}%");

        var dias = serie.Count;
        return new RelatorioSerieEstacao(estacao, provinciaDaPasta, distanciaCapital, primeira, ultima, tabela.Linhas.Count, diasPeriodo,
            comValor.Count, emFalta, semLinha, repetidas, diasPeriodo == 0 ? 0 : Math.Round(100m * comValor.Count / diasPeriodo, 1),
            normal.AnoInicio, normal.AnoFim, completudeNormal, anosCompletos, cobertura, sequencias, diasSuspeitos.Count, porDiaSemana,
            resolucao, maximo?.Value, maximo?.Key, oc.Itens, oc.TemErros)
        {
            Serie = serie,
            DiasSuspeitos = diasSuspeitos
        };
    }

    private static CoberturaAno Cobertura(int ano, IReadOnlyDictionary<DateOnly, decimal?> serie)
    {
        var esperados = DateTime.IsLeapYear(ano) ? 366 : 365;
        var comLinha = 0;
        var comValor = 0;
        for (var d = new DateOnly(ano, 1, 1); d.Year == ano; d = d.AddDays(1))
        {
            if (!serie.TryGetValue(d, out var v)) continue;
            comLinha++;
            if (v is not null) comValor++;
        }
        return new CoberturaAno(ano, esperados, comLinha, comValor, Math.Round(100m * comValor / esperados, 1));
    }

    private static IEnumerable<(DateOnly De, DateOnly Ate)> Lacunas(DateOnly primeira, DateOnly ultima, IReadOnlyDictionary<DateOnly, decimal?> serie)
    {
        DateOnly? inicio = null;
        for (var d = primeira; d <= ultima; d = d.AddDays(1))
        {
            if (!serie.ContainsKey(d)) { inicio ??= d; continue; }
            if (inicio is { } i) { yield return (i, d.AddDays(-1)); inicio = null; }
        }
    }

    /// <summary>
    /// Descreve a resolução: casas decimais, valores mais frequentes, valores sobre-representados face aos vizinhos (±1 a ±3 passos
    /// da resolução do ficheiro) e a maior progressão regular entre esses (ex.: 5,1; 10,1; 15,1 → degrau de 5). Não altera nada.
    /// </summary>
    public static ResolucaoValores Resolucao(IReadOnlyDictionary<DateOnly, decimal?> serie, IReadOnlyDictionary<DateOnly, string> textos,
        string separadorDecimal, OpcoesPacotes o)
    {
        var positivos = serie.Where(x => x.Value > 0m).ToList();
        var casas = positivos.GroupBy(x => Casas(textos.GetValueOrDefault(x.Key, ""), separadorDecimal)).OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Count());
        var n = positivos.Count;
        if (n == 0) return new ResolucaoValores(0, casas, [], [], null, [], 0m, "Sem dias com chuva.");
        var frequencias = positivos.GroupBy(x => x.Value!.Value).ToDictionary(g => g.Key, g => g.Count());
        var top = frequencias.OrderByDescending(f => f.Value).ThenBy(f => f.Key).Take(10)
            .Select(f => new ValorFrequente(f.Key, f.Value, Math.Round(100m * f.Value / n, 1))).ToList();

        // Resolução do ficheiro: as casas decimais mais usadas (1 casa → passo 0,1).
        var passoBase = 1m;
        for (var k = 0; k < casas.MaxBy(c => c.Value).Key; k++) passoBase /= 10m;
        var sobre = frequencias.Where(f =>
        {
            if (f.Value < o.MinimoOcorrenciasSobreRepresentado) return false;
            var vizinhos = new[] { -3, -2, -1, 1, 2, 3 }.Select(k => frequencias.GetValueOrDefault(f.Key + k * passoBase)).Average();
            return f.Value >= o.FactorSobreRepresentacao * (decimal)Math.Max(vizinhos, 1);
        }).OrderBy(f => f.Key).ToList();

        // Maior progressão regular (≥ 3 termos) entre os sobre-representados, pelo total de dias que cobre.
        var conjunto = sobre.ToDictionary(f => f.Key, f => f.Value);
        (decimal Passo, List<decimal> Termos, int Dias)? melhor = null;
        for (var a = 0; a < sobre.Count; a++)
        for (var b = a + 1; b < sobre.Count; b++)
        {
            var passo = sobre[b].Key - sobre[a].Key;
            if (conjunto.ContainsKey(sobre[a].Key - passo)) continue; // não é o primeiro termo
            var termos = new List<decimal>();
            for (var t = sobre[a].Key; conjunto.ContainsKey(t); t += passo) termos.Add(t);
            if (termos.Count < 3) continue;
            var diasTermos = termos.Sum(t => conjunto[t]);
            if (melhor is null || diasTermos > melhor.Value.Dias) melhor = (passo, termos, diasTermos);
        }
        static string Txt(decimal d) => d.ToString(CultureInfo.InvariantCulture);
        var pct = melhor is { } m ? Math.Round(100m * m.Dias / n, 1) : 0m;
        var descricao = $"{n} dias com chuva, resolução {Txt(passoBase)} mm; casas decimais: {string.Join(", ", casas.Select(c => $"{c.Key} → {c.Value}"))}. " +
            (sobre.Count == 0 ? "Nenhum valor sobre-representado face aos vizinhos. "
                : $"Sobre-representados (≥ {o.FactorSobreRepresentacao}× os vizinhos): {string.Join("; ", sobre.Select(s => $"{Txt(s.Key)} ({s.Value}×)"))}. ") +
            (melhor is { } mm
                ? $"Progressão de passo {Txt(mm.Passo)} mm ({string.Join("; ", mm.Termos.Select(Txt))}) em {pct}% dos dias com chuva; os restantes {100m - pct}% são valores intermédios."
                : "Sem progressão regular (degraus).");
        return new ResolucaoValores(n, casas, top, sobre.Select(s => s.Key).ToList(), melhor?.Passo, melhor?.Termos ?? [], pct, descricao);
    }

    private static int Casas(string texto, string separadorDecimal)
    {
        var i = texto.IndexOf(separadorDecimal == "," ? ',' : '.');
        return i < 0 ? 0 : texto.Length - i - 1;
    }

    private static bool EmFalta(string texto, ConfigMapeamento c) =>
        texto.Length == 0 || c.CodigosEmFalta.Any(f => f.Trim().Equals(texto, StringComparison.OrdinalIgnoreCase));

    private static bool Num(string texto, out double v) =>
        double.TryParse(texto.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v);

    private static string Cel(LinhaTabela l, int i) => i >= 0 && i < l.Celulas.Count ? l.Celulas[i].Trim() : "";
}
