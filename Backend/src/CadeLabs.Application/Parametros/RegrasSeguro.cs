using System.Security.Cryptography;
using System.Text;
using CadeLabs.Application.Calculators;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Parametros;

/// <summary>
/// Os parâmetros do Anexo A em vigor, lidos de uma vez. Um que falte dá PARAMETRO_EM_FALTA (nunca um valor por omissão).
/// O período e o custo de produção são por cultura e região: sem eles, <see cref="Periodo"/> e <see cref="CustoPorHa"/> dão nulo e não se vende.
/// </summary>
public sealed class RegrasSeguro
{
    private readonly IReadOnlyDictionary<string, ParametroActuarial> _p;

    private RegrasSeguro(IReadOnlyDictionary<string, ParametroActuarial> p)
    {
        _p = p;
        Tabela = new TabelaIndice([.. CodigosParametros.Graus.SelectMany(g => new[]
        {
            new NivelIndice(TipoEventoIndice.Seca, g, V(CodigosParametros.SecaLimitePct(g)), V(CodigosParametros.SecaIndemnizacaoPct(g))),
            new NivelIndice(TipoEventoIndice.Excesso, g, V(CodigosParametros.ExcessoLimitePct(g)), V(CodigosParametros.ExcessoIndemnizacaoPct(g)))
        })]).Validar();
    }

    public static async Task<RegrasSeguro> LerAsync(IParametroActuarialRepository repo, DateOnly hoje, CancellationToken ct)
    {
        var vigor = (await repo.ListAsync(ct)).Where(p => p.ValidoDe <= hoje && (p.ValidoAte is null || p.ValidoAte >= hoje))
            .GroupBy(p => p.Codigo, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var faltam = CodigosParametros.Premio.Where(c => !vigor.ContainsKey(c)).ToList();
        if (faltam.Count > 0)
            throw new ValidacaoException(LeitorParametros.CodigoEmFalta, "Faltam parâmetros do seguro: o cálculo não continua sem eles.",
                faltam.ToDictionary(c => c, c => new[] { $"{LeitorParametros.CodigoEmFalta}: o parâmetro {c} não existe ou não está em vigor." }));
        return new RegrasSeguro(vigor);
    }

    public TabelaIndice Tabela { get; }

    public decimal V(string codigo) => _p[codigo].Valor;
    private int I(string codigo) => (int)V(codigo);

    /// <summary>Período de cobertura da região e cultura, com a nota do parâmetro; nulo se não houver.</summary>
    public (PeriodoCobertura Periodo, string Nota)? Periodo(Cultura cultura, Provincia provincia) =>
        _p.TryGetValue(CodigosParametros.PeriodoInicio(cultura, provincia), out var i) && _p.TryGetValue(CodigosParametros.PeriodoFim(cultura, provincia), out var f)
            ? (new PeriodoCobertura(DiaMes.DeMmdd(i.Valor), DiaMes.DeMmdd(f.Valor)), i.Justificacao)
            : null;

    public decimal? CustoPorHa(Cultura cultura) => _p.TryGetValue(CodigosParametros.CustoProducaoHa(cultura), out var c) ? c.Valor : null;

    /// <summary>Água de que a cultura precisa e as suas fases, com a origem dos números; nulo se faltar algum parâmetro (não se inventa).</summary>
    public (NecessidadeAgua Necessidade, string Origem)? Agua(Cultura c)
    {
        if (!_p.TryGetValue(CodigosParametros.NecessidadeAguaMin(c), out var min) || !_p.TryGetValue(CodigosParametros.NecessidadeAguaMax(c), out var max)
            || !_p.TryGetValue(CodigosParametros.NecessidadeAguaToleranciaPct, out var folga)) return null;
        var fases = new List<FaseAgua>();
        foreach (var f in CodigosParametros.Fases)
        {
            if (!_p.TryGetValue(CodigosParametros.FaseDias(c, f), out var dias) || !_p.TryGetValue(CodigosParametros.FaseKc(c, f), out var kc)) return null;
            fases.Add(new((int)dias.Valor, kc.Valor));
        }
        return (new(min.Valor, max.Valor, folga.Valor, fases), min.Origem);
    }

    /// <summary>Distância a partir da qual uma estação já não representa a lavra; nula sem o parâmetro.</summary>
    public decimal? RaioEstacaoKm => _p.TryGetValue(CodigosParametros.CoberturaRaioEstacaoKm, out var r) ? r.Valor : null;

    public decimal AptidaoParcelaMinPct => V(CodigosParametros.AptidaoParcelaMinPct);
    public decimal AptidaoProvinciaMinPct => V(CodigosParametros.AptidaoProvinciaMinPct);
    public decimal NdviMinimo => V(CodigosParametros.NdviTerrenoMinimo);

    /// <summary>λ 0,40 com menos de 30 anos ou com satélite; 0,30 nos outros casos (A.3).</summary>
    public (decimal Valor, string Motivo) Lambda(int anos, bool comSatelite) =>
        comSatelite ? (V(CodigosParametros.LambdaPrudente), "a série depende de satélite")
        : anos < I(CodigosParametros.LambdaAnosMin) ? (V(CodigosParametros.LambdaPrudente), $"a série tem menos de {I(CodigosParametros.LambdaAnosMin)} anos")
        : (V(CodigosParametros.LambdaPadrao), "série longa da estação");

    public RegrasPremio Premio(decimal lambda) => new(lambda, V(CodigosParametros.EncargoGestaoPct), V(CodigosParametros.EncargoDistribuicaoPct),
        V(CodigosParametros.EncargoMargemPct), V(CodigosParametros.ImpostosPct), V(CodigosParametros.TaxaComercialMaxPct), V(CodigosParametros.PremioMinimoAoa));

    public int SerieInicio => I(CodigosParametros.SerieAnoInicio);
    public int SerieFim => I(CodigosParametros.SerieAnoFim);
    public int NormalInicio => I(CodigosParametros.NormalAnoInicio);
    public int NormalFim => I(CodigosParametros.NormalAnoFim);
    public int AnosMin => I(CodigosParametros.RiscoAnosMin);
    public decimal FaltasMaxPct => V(CodigosParametros.RiscoFaltasMaxPct);
    public decimal DiferencaPeMaxPct => V(CodigosParametros.RiscoDiferencaPeMaxPct);
    public int FechoDias => I(CodigosParametros.VendaFechoDias);
    public bool Ligado(string codigo) => V(codigo) == 1m;

    /// <summary>Os parâmetros que entram numa apólice desta cultura e região, para a fotografia e as ligações.</summary>
    public IReadOnlyList<ParametroActuarial> Usados(Cultura cultura, Provincia provincia) =>
        CodigosParametros.Premio.Concat([CodigosParametros.PeriodoInicio(cultura, provincia), CodigosParametros.PeriodoFim(cultura, provincia),
            CodigosParametros.CustoProducaoHa(cultura)]).Where(_p.ContainsKey).Select(c => _p[c]).ToList();

    /// <summary>Impressão digital dos parâmetros usados: muda quando algum muda de versão ou de valor. Chave da cache do risco.</summary>
    public string Versao(Cultura cultura, Provincia provincia) => "p-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        string.Join(";", Usados(cultura, provincia).OrderBy(p => p.Codigo, StringComparer.Ordinal)
            .Select(p => FormattableString.Invariant($"{p.Codigo}={p.Versao}:{p.Valor:0.######}"))))))[..12].ToLowerInvariant();
}
