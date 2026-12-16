using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Domain.Regras;

/// <summary>Janela de observação de um produto: início relativo à sementeira e duração em dias, múltipla de 5 (pêntadas).</summary>
public record JanelaObservacao(int DiaInicio, int DuracaoDias)
{
    public const string Invalida = "JANELA_OBSERVACAO_INVALIDA";

    public int Pentadas => DuracaoDias / 5;
    public DateOnly Inicio(DateOnly sementeira) => sementeira.AddDays(DiaInicio);
    public DateOnly Fim(DateOnly sementeira) => sementeira.AddDays(DiaInicio + DuracaoDias - 1);

    /// <summary>Lança JANELA_OBSERVACAO_INVALIDA se a duração não for positiva e múltipla de 5 dias, ou o início for negativo.</summary>
    public static JanelaObservacao Criar(int diaInicio, int duracaoDias)
    {
        var erros = new Dictionary<string, string[]>();
        if (diaInicio < 0) erros["diaInicio"] = ["O início da janela não pode ser antes da sementeira."];
        if (duracaoDias <= 0 || duracaoDias % 5 != 0)
            erros["duracaoDias"] = [$"A duração da janela tem de ser múltipla de 5 dias (pêntadas); recebido {duracaoDias}."];
        if (erros.Count > 0) throw new ValidacaoException(Invalida, "Janela de observação inválida.", erros);
        return new JanelaObservacao(diaInicio, duracaoDias);
    }
}

/// <summary>
/// Nível de seca: paga CapitalPct do capital quando a chuva da janela fica em LimitePctNormal da normal ou menos.
/// ProbabilidadePct é a probabilidade anual de o nível ser o pior atingido (exclusiva entre níveis).
/// </summary>
public record NivelSeveridade(int Nivel, decimal LimitePctNormal, decimal CapitalPct, decimal ProbabilidadePct)
{
    public const string Invalidos = "NIVEIS_SEVERIDADE_INVALIDOS";

    /// <summary>
    /// Ordena por nível e valida: 1, 2, 3… sem saltos; limites a descer (sem sobreposição), capital a subir até 100 %,
    /// probabilidades entre 0 e 100 e soma até 100.
    /// </summary>
    public static IReadOnlyList<NivelSeveridade> Validar(IEnumerable<NivelSeveridade> niveis)
    {
        var l = niveis.OrderBy(n => n.Nivel).ToList();
        var erros = new Dictionary<string, string[]>();
        if (l.Count == 0) erros["niveis"] = ["Indique pelo menos um nível."];
        for (var i = 0; i < l.Count; i++)
        {
            var n = l[i];
            var e = new List<string>();
            if (n.Nivel != i + 1) e.Add($"Os níveis são 1, 2, 3… sem saltos (encontrado {n.Nivel} na posição {i + 1}).");
            if (n.LimitePctNormal is <= 0 or >= 100) e.Add("O limite tem de ficar entre 0 e 100 % da normal.");
            if (n.CapitalPct is <= 0 or > 100) e.Add("A percentagem do capital tem de ficar entre 0 e 100 %.");
            if (n.ProbabilidadePct is < 0 or > 100) e.Add("A probabilidade tem de ficar entre 0 e 100 %.");
            if (i > 0 && n.LimitePctNormal >= l[i - 1].LimitePctNormal)
                e.Add($"O limite do nível {n.Nivel} tem de ser menor do que o do nível {l[i - 1].Nivel} (sem sobreposição).");
            if (i > 0 && n.CapitalPct <= l[i - 1].CapitalPct)
                e.Add($"O nível {n.Nivel} tem de pagar mais do que o nível {l[i - 1].Nivel}.");
            if (e.Count > 0) erros[$"niveis[{i}]"] = [.. e];
        }
        if (l.Sum(n => n.ProbabilidadePct) > 100) erros["niveis"] = ["A soma das probabilidades não pode passar 100 %."];
        if (erros.Count > 0) throw new ValidacaoException(Invalidos, "Níveis de severidade inválidos.", erros);
        return l;
    }

    /// <summary>Pior nível atingido (o de maior número cujo limite a chuva não passou); nulo se nenhum. Função pura.</summary>
    public static NivelSeveridade? Atingido(IReadOnlyList<NivelSeveridade> ordenados, decimal chuvaMm, decimal normalMm)
    {
        if (normalMm <= 0) return null;
        var pct = chuvaMm / normalMm * 100m;
        return ordenados.Where(n => pct <= n.LimitePctNormal).OrderByDescending(n => n.Nivel).FirstOrDefault();
    }
}

/// <summary>Normal da chuva na janela de observação (mm), com a estatística e o período de onde vem.</summary>
public record ClimatologiaJanela(decimal NormalMm, int AnoInicio, int AnoFim, decimal Percentil, string Fonte, string Metodo)
{
    public const string Invalida = "CLIMATOLOGIA_INVALIDA";

    public static ClimatologiaJanela Criar(decimal normalMm, int anoInicio, int anoFim, decimal percentil, string fonte, string metodo)
    {
        var erros = new Dictionary<string, string[]>();
        if (normalMm <= 0) erros["normalMm"] = ["A normal tem de ser positiva."];
        if (anoFim < anoInicio) erros["anoFim"] = ["O fim do período é anterior ao início."];
        if (percentil is <= 0 or >= 100) erros["percentil"] = ["O percentil fica entre 0 e 100."];
        if (erros.Count > 0) throw new ValidacaoException(Invalida, "Climatologia da janela inválida.", erros);
        return new ClimatologiaJanela(normalMm, anoInicio, anoFim, percentil, fonte, metodo);
    }
}

/// <summary>Uma versão publicada do produto não muda: editar = nova versão. Só se pode desactivar e ligar à raiz.</summary>
public static class RegrasVersaoProduto
{
    public const string Imutavel = "VERSAO_PUBLICADA_IMUTAVEL";
    public static readonly IReadOnlySet<string> CamposMutaveis = new HashSet<string> { "Activo", "ProdutoRaizId", "UpdatedAt" };

    /// <summary>Propriedades alteradas que não podiam mudar numa versão publicada (vazio = permitido).</summary>
    public static IReadOnlyList<string> Proibidas(IEnumerable<string> alteradas) => alteradas.Where(c => !CamposMutaveis.Contains(c)).ToList();
}
