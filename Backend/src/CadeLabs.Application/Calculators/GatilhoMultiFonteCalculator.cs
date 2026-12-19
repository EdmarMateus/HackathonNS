using CadeLabs.Application.Extensions;

namespace CadeLabs.Application.Calculators;

public record LeituraFonteJanela(
    string FonteCodigo,
    string FonteNome,
    decimal ChuvaMm,
    int DiasComDados);

public record AvaliacaoFonteGatilho(
    string FonteCodigo,
    string FonteNome,
    decimal ChuvaMm,
    int DiasComDados,
    bool CoberturaSuficiente,
    bool DisparouSeca,
    bool DisparouExcesso,
    decimal SeveridadeSeca,
    decimal SeveridadeExcesso,
    string Detalhe);

public record ResultadoGatilhoMultiFonte(
    bool GatilhoDisparado,
    string TipoEvento,
    int MinimoFontesExigido,
    int FontesElegiveis,
    int FontesQueDispararam,
    decimal SeveridadeConsolidada,
    decimal ValorIndemnizacaoEstimado,
    IReadOnlyList<AvaliacaoFonteGatilho> Fontes,
    IReadOnlyList<string> Passos);

/// <summary>
/// Avalia se uma apólice/fase deve disparar com base em múltiplas fontes de dados (ex.: CHIRPS, COPERNICUS, ECMWF, ERA5, INAMET, GGPEN).
/// Regra: o gatilho só é activado quando pelo menos <see cref="MinimoFontesPadrao"/> (2) fontes disponíveis com cobertura suficiente
/// apontam para o mesmo evento (ausência de chuva/seca ou excesso de chuva).
/// </summary>
public static class GatilhoMultiFonteCalculator
{
    public const int MinimoFontesPadrao = 2;

    public static ResultadoGatilhoMultiFonte Avaliar(
        decimal capitalFase,
        decimal gatilhoSecaMm,
        decimal saidaSecaMm,
        decimal? gatilhoExcessoMm,
        decimal? saidaExcessoMm,
        int diasJanela,
        decimal coberturaMinima,
        IReadOnlyList<LeituraFonteJanela> leituras,
        int minimoFontes = MinimoFontesPadrao)
    {
        if (diasJanela <= 0)
            throw new ArgumentOutOfRangeException(nameof(diasJanela));
        if (minimoFontes < 1)
            throw new ArgumentOutOfRangeException(nameof(minimoFontes));

        var diasMinimos = (int)Math.Ceiling(diasJanela * coberturaMinima);
        var avaliacoes = new List<AvaliacaoFonteGatilho>(leituras.Count);

        foreach (var l in leituras)
        {
            var suficiente = l.DiasComDados >= diasMinimos;
            var sevSeca = suficiente && gatilhoSecaMm > saidaSecaMm
                ? IndemnizacaoCalculator.Severidade(l.ChuvaMm, gatilhoSecaMm, saidaSecaMm)
                : 0m;
            var disparouSeca = suficiente && l.ChuvaMm < gatilhoSecaMm;

            var sevExcesso = 0m;
            var disparouExcesso = false;
            if (suficiente && gatilhoExcessoMm is { } ge && saidaExcessoMm is { } se && se > ge && l.ChuvaMm > ge)
            {
                disparouExcesso = true;
                sevExcesso = Math.Clamp((l.ChuvaMm - ge) / (se - ge), 0m, 1m);
            }

            var detalhe = !suficiente
                ? $"{l.FonteCodigo}: cobertura insuficiente ({l.DiasComDados}/{diasJanela} dias; mínimo {diasMinimos})."
                : disparouSeca
                    ? $"{l.FonteCodigo}: {l.ChuvaMm.ToMm()} < gatilho de seca {gatilhoSecaMm.ToMm()} (severidade {sevSeca.ToPercentagem()})."
                    : disparouExcesso
                        ? $"{l.FonteCodigo}: {l.ChuvaMm.ToMm()} > gatilho de excesso {gatilhoExcessoMm!.Value.ToMm()} (severidade {sevExcesso.ToPercentagem()})."
                        : $"{l.FonteCodigo}: {l.ChuvaMm.ToMm()} dentro da faixa normal.";

            avaliacoes.Add(new AvaliacaoFonteGatilho(
                l.FonteCodigo,
                l.FonteNome,
                Arredondamento.Mm(l.ChuvaMm),
                l.DiasComDados,
                suficiente,
                disparouSeca,
                disparouExcesso,
                Math.Round(sevSeca, 4, MidpointRounding.AwayFromZero),
                Math.Round(sevExcesso, 4, MidpointRounding.AwayFromZero),
                detalhe));
        }

        var elegiveis = avaliacoes.Where(a => a.CoberturaSuficiente).ToList();
        var seca = elegiveis.Where(a => a.DisparouSeca).ToList();
        var excesso = elegiveis.Where(a => a.DisparouExcesso).ToList();

        string tipoEvento;
        bool disparado;
        decimal severidade;
        int fontesDispararam;

        if (elegiveis.Count < minimoFontes)
        {
            tipoEvento = "DadosInsuficientes";
            disparado = false;
            severidade = 0m;
            fontesDispararam = 0;
        }
        else if (seca.Count >= minimoFontes && seca.Count >= excesso.Count)
        {
            tipoEvento = "AusenciaChuva";
            disparado = true;
            severidade = Math.Round(seca.Average(x => x.SeveridadeSeca), 4, MidpointRounding.AwayFromZero);
            fontesDispararam = seca.Count;
        }
        else if (excesso.Count >= minimoFontes)
        {
            tipoEvento = "ExcessoChuva";
            disparado = true;
            severidade = Math.Round(excesso.Average(x => x.SeveridadeExcesso), 4, MidpointRounding.AwayFromZero);
            fontesDispararam = excesso.Count;
        }
        else
        {
            tipoEvento = "Normal";
            disparado = false;
            severidade = 0m;
            fontesDispararam = Math.Max(seca.Count, excesso.Count);
        }

        var valor = Arredondamento.Aoa(capitalFase * severidade);
        var passos = new List<string>
        {
            $"Fontes avaliadas: {avaliacoes.Count} ({elegiveis.Count} com cobertura ≥ {coberturaMinima.ToPercentagem()}). Mínimo para disparar: {minimoFontes} fontes."
        };
        passos.AddRange(avaliacoes.Select(a => a.Detalhe));
        passos.Add(tipoEvento switch
        {
            "DadosInsuficientes" => $"Apenas {elegiveis.Count} fonte(s) elegível(eis) (< {minimoFontes}): decisão suspensa por falta de confirmação independente.",
            "AusenciaChuva" => $"Gatilho ACTIVADO por ausência de chuva (seca): {seca.Count} fontes concordam ({string.Join(", ", seca.Select(s => s.FonteCodigo))}). Severidade média {severidade.ToPercentagem()} → {valor.ToValor()} AOA.",
            "ExcessoChuva" => $"Gatilho ACTIVADO por excesso de chuva: {excesso.Count} fontes concordam ({string.Join(", ", excesso.Select(s => s.FonteCodigo))}). Severidade média {severidade.ToPercentagem()} → {valor.ToValor()} AOA.",
            _ => $"Gatilho NÃO activado: apenas {fontesDispararam} fonte(s) apontou(aram) sinistro (exigidas ≥ {minimoFontes})."
        });

        return new ResultadoGatilhoMultiFonte(
            disparado,
            tipoEvento,
            minimoFontes,
            elegiveis.Count,
            fontesDispararam,
            severidade,
            valor,
            avaliacoes,
            passos);
    }
}
