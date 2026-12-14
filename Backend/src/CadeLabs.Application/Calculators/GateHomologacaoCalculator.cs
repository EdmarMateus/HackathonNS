using System.Globalization;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <summary>Um critério do gate: o parâmetro usado, o valor medido e se passa.</summary>
public record CriterioGate(string Codigo, string Descricao, decimal Limite, EstadoParametro EstadoParametro, int VersaoParametro,
    decimal? Medido, bool Cumpre, string Texto);

/// <param name="Aprovado">Todos os critérios cumpridos.</param>
/// <param name="Texto">Resumo para a auditoria e para a resposta (inclui se mede erro ou só discordância).</param>
public record ResultadoGate(bool Aprovado, Guid MargemErroFonteId, IReadOnlyList<CriterioGate> Criterios, string Texto);

/// <summary>
/// Gate de homologação (função pura): uma fonte só sai de sombra para decidir numa região se a margem gravada cumprir
/// os critérios guardados como ParametroActuarial. Sem um valor (estatística nula) o critério não passa: nunca se
/// presume cumprido.
/// </summary>
public static class GateHomologacaoCalculator
{
    public static ResultadoGate Avaliar(MargemErroFonte m, IReadOnlyDictionary<string, ParametroActuarial> p)
    {
        CriterioGate C(string codigo, decimal? medido, Func<decimal, decimal, bool> cumpre, string como)
        {
            var par = p[codigo];
            var ok = medido is { } v && cumpre(v, par.Valor);
            var texto = $"{como} {Num(medido)} (limite {Num(par.Valor)} {par.Unidade}, {par.Estado.GetDescription().ToLowerInvariant()}, v{par.Versao}): {(ok ? "cumpre" : "não cumpre")}";
            return new CriterioGate(codigo, par.Descricao, par.Valor, par.Estado, par.Versao, medido, ok, texto);
        }

        var criterios = new List<CriterioGate>
        {
            C(CodigosParametros.GateViesMaxMm, m.ViesMedioMm is { } vies ? Math.Abs(vies) : null, (v, l) => v <= l, "|viés médio|"),
            C(CodigosParametros.GateEamMaxMm, m.EamMm, (v, l) => v <= l, "EAM"),
            C(CodigosParametros.GateCorrelacaoMin, m.Correlacao, (v, l) => v >= l, "correlação"),
            C(CodigosParametros.GateCompletudeMinPct, m.CompletudePct, (v, l) => v >= l, "completude %"),
            C(CodigosParametros.GatePentadasMin, m.N, (v, l) => v >= l, "N (pares)")
        };
        var aprovado = criterios.All(c => c.Cumpre);
        var natureza = m.Referencia == ReferenciaMargem.EntreFontes
            ? "Referência entre fontes: mede discordância com outra fonte estimada, não erro face ao solo."
            : "Referência: estações INAMET (erro face ao solo).";
        var provisorios = criterios.Where(c => c.EstadoParametro is EstadoParametro.Ilustrativo or EstadoParametro.Provisorio).ToList();
        var texto = $"Gate {(aprovado ? "cumprido" : "não cumprido")} com a margem {m.Id} ({m.Regiao.GetDescription()}, " +
                    $"{m.PeriodoReferenciaInicio.ToData()} a {m.PeriodoReferenciaFim.ToData()}, estado {m.Estado.GetDescription().ToLowerInvariant()}). " +
                    $"{natureza} {string.Join("; ", criterios.Select(c => c.Texto))}." +
                    (provisorios.Count > 0 ? $" {provisorios.Count} critério(s) ainda provisório(s), a confirmar pela NOSSA." : "");
        return new ResultadoGate(aprovado, m.Id, criterios, texto);
    }

    private static string Num(decimal? v) => v is { } x ? x.ToString("0.####", CultureInfo.InvariantCulture) : "sem valor";
}
