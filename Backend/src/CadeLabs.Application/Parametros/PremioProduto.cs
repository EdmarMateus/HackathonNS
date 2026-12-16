using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Parametros;

/// <summary>
/// Prémio de um produto na cotação e na proposta. Se a versão publicada do produto tiver os parâmetros NIVEL_n_* e
/// CARREGAMENTO_TOTAL_PCT ligados (LigacaoParametro, gravada ao publicar), usa o <see cref="PremioNiveisCalculator"/> com os
/// valores dessas versões (o mesmo produto dá sempre o mesmo prémio). Senão, o cálculo de sempre (<see cref="PremioCalculator"/>, taxa do produto).
/// A forma da resposta não muda: Puro = perda esperada; Margem = carregamento; Imposto = 0 (ver TODO(P3) em docs/PENDENCIAS.md).
/// </summary>
public static class PremioProduto
{
    /// <summary>Aviso das cotações por níveis: o imposto fica a 0 até a NOSSA o definir (fecho T5).</summary>
    public const string AvisoImposto = "IMPOSTO_POR_DEFINIR";

    public static async Task<PremioResponse> CalcularAsync(decimal capital, ProdutoSeguro produto, IParametroActuarialRepository? repo, CancellationToken ct) =>
        (await CalcularComOrigemAsync(capital, produto, repo, ct)).Premio;

    /// <summary>Como <see cref="CalcularAsync"/>, e diz se o prémio saiu dos níveis (true) ou da taxa do produto (false).</summary>
    public static async Task<(PremioResponse Premio, bool PorNiveis)> CalcularComOrigemAsync(decimal capital, ProdutoSeguro produto,
        IParametroActuarialRepository? repo, CancellationToken ct)
    {
        if (repo is not null && await NiveisLigadosAsync(produto, repo, ct) is { } ligados)
        {
            var r = PremioNiveisCalculator.Calcular(capital, ligados.Niveis, ligados.CarregamentoPct);
            var carregamento = r.Premio - r.PerdaEsperada;
            var passos = r.Passos.Prepend($"Prémio por níveis da versão {produto.Versao} do produto (parâmetros: {ligados.Versoes}).")
                .Append("Imposto: não acrescentado ao prémio por níveis (a confirmar com a NOSSA).").ToList();
            return (new PremioResponse(r.PerdaEsperada, carregamento, 0m, r.Premio, passos), true);
        }
        var c = PremioCalculator.Calcular(capital, produto);
        return (new PremioResponse(c.Puro, c.Margem, c.Imposto, c.Total, c.Passos), false);
    }

    private static async Task<(IReadOnlyList<NivelSeveridade> Niveis, decimal CarregamentoPct, string Versoes)?> NiveisLigadosAsync(
        ProdutoSeguro produto, IParametroActuarialRepository repo, CancellationToken ct)
    {
        var ligacoes = (await repo.ListLigacoesAsync(TipoEntidadeParametro.Produto, produto.Id, ct))
            .ToDictionary(l => l.ParametroCodigo, l => l.VersaoParametro, StringComparer.OrdinalIgnoreCase);
        var necessarios = PremioNiveisCalculator.CodigosNecessarios;
        if (!necessarios.All(ligacoes.ContainsKey)) return null;

        var valores = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        foreach (var codigo in necessarios)
        {
            var v = await repo.GetVersaoAsync(codigo, ligacoes[codigo], ct);
            if (v is null) return null; // versão ligada apagada: não inventa, volta ao cálculo da taxa
            valores[codigo] = v.Valor;
        }
        var niveis = CodigosParametros.Niveis.Select(n => new NivelSeveridade(n, valores[CodigosParametros.NivelLimitePctNormal(n)],
            valores[CodigosParametros.NivelCapitalPct(n)], valores[CodigosParametros.NivelProbabilidadePct(n)])).ToList();
        return (niveis, valores[CodigosParametros.CarregamentoTotalPct],
            string.Join(", ", necessarios.Select(c => $"{c} v{ligacoes[c]}")));
    }
}
