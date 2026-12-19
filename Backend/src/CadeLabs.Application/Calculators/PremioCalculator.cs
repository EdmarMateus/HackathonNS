using CadeLabs.Application.Extensions;

namespace CadeLabs.Application.Calculators;

/// <summary>Parâmetros do prémio (A.3), lidos da tabela versionada. Percentagens em %, λ em fracção.</summary>
public record RegrasPremio(decimal Lambda, decimal GestaoPct, decimal DistribuicaoPct, decimal MargemPct, decimal ImpostosPct,
    decimal TaxaMaximaPct, decimal PremioMinimo)
{
    public decimal EncargosPct => GestaoPct + DistribuicaoPct + MargemPct;
}

/// <summary>Ajuste de subscrição ligado pelo Gestor (fonte de água, aptidão, NDVI). Nunca altera a indemnização.</summary>
public record AjustePremio(string Codigo, string Descricao, decimal Factor);

/// <summary>As quatro camadas do prémio, sempre visíveis e gravadas na apólice (A.3), mais os ajustes e o prémio mínimo.</summary>
public record DecomposicaoPremio(decimal Capital, decimal PerdaEsperada, decimal DesvioPadrao, decimal Lambda,
    decimal PremioPuro, decimal PremioRisco, decimal EncargosPct, decimal PremioComercial,
    IReadOnlyList<AjustePremio> Ajustes, decimal ValorAjustes, decimal ImpostosPct, decimal Impostos, decimal PremioTotal,
    decimal PremioMinimo, bool MinimoAplicado, decimal APagar, decimal TaxaComercialPct, decimal TaxaMaximaPct, IReadOnlyList<string> Passos)
{
    public bool AcimaDaTaxaMaxima => TaxaComercialPct > TaxaMaximaPct;
}

/// <summary>Prémio do Anexo A.3. Função pura; arredonda cada camada só no fim (Kz, 2 casas).</summary>
public static class PremioCalculator
{
    public static DecomposicaoPremio Calcular(decimal capital, decimal perdaEsperada, decimal desvioPadrao, RegrasPremio r,
        IReadOnlyList<AjustePremio>? ajustes = null)
    {
        ajustes ??= [];
        var puro = capital * perdaEsperada;
        var risco = capital * (perdaEsperada + r.Lambda * desvioPadrao);
        var comercial = risco / (1m - r.EncargosPct / 100m);
        var ajustado = ajustes.Aggregate(comercial, (v, a) => v * a.Factor);
        decimal pc = Arredondamento.Aoa(comercial), valorAjustes = Arredondamento.Aoa(ajustado) - pc;
        var impostos = Arredondamento.Aoa((pc + valorAjustes) * r.ImpostosPct / 100m);
        var total = pc + valorAjustes + impostos;
        var aPagar = Math.Max(total, r.PremioMinimo);
        var taxa = capital > 0 ? ajustado / capital * 100m : 0m;

        var passos = new List<string>
        {
            $"Prémio puro = {capital.ToValor()} × {perdaEsperada.ToPercentagem()} (perda esperada) = {Arredondamento.Aoa(puro).ToValor()} Kz",
            $"Prémio de risco = {capital.ToValor()} × ({perdaEsperada.ToPercentagem()} + {r.Lambda:0.00} × {desvioPadrao.ToPercentagem()}) = {Arredondamento.Aoa(risco).ToValor()} Kz",
            $"Prémio comercial = {Arredondamento.Aoa(risco).ToValor()} ÷ (1 − {r.EncargosPct:0.##} %) = {pc.ToValor()} Kz ({taxa:0.0} % do capital)"
        };
        passos.AddRange(ajustes.Select(a => $"Ajuste de subscrição — {a.Descricao}: × {a.Factor:0.00}"));
        passos.Add(r.ImpostosPct == 0m ? "Impostos e taxas: 0 Kz (conforme legislação, por definir)" : $"Impostos e taxas ({r.ImpostosPct:0.##} %) = {impostos.ToValor()} Kz");
        passos.Add($"Prémio total = {total.ToValor()} Kz");
        if (aPagar > total) passos.Add($"Aplica-se o prémio mínimo por apólice: {aPagar.ToValor()} Kz");
        return new DecomposicaoPremio(capital, perdaEsperada, desvioPadrao, r.Lambda, Arredondamento.Aoa(puro), Arredondamento.Aoa(risco),
            r.EncargosPct, pc, ajustes, valorAjustes, r.ImpostosPct, impostos, total, r.PremioMinimo, aPagar > total, aPagar,
            Math.Round(taxa, 4, MidpointRounding.AwayFromZero), r.TaxaMaximaPct, passos);
    }
}
