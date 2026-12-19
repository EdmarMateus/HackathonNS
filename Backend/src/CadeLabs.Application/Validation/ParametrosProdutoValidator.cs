using CadeLabs.Application.Extensions;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Validation;

/// <summary>Regras dos parâmetros de um produto. Devolve todas as mensagens (português simples), vazia se estiver tudo certo.</summary>
public static class ParametrosProdutoValidator
{
    public const decimal ToleranciaPesos = 0.0001m;

    public static IReadOnlyList<string> Validar(ParametrosProduto p)
    {
        var erros = new List<string>();

        if (p.TaxaPremio is < 0 or > 0.5m)
            erros.Add("A taxa do prémio tem de estar entre 0 e 0,5 (0% a 50% do capital).");
        if (p.MargemPercentual is < 0 or > 1m)
            erros.Add("A margem tem de estar entre 0 e 1 (0% a 100% do prémio puro).");
        if (p.ImpostoPercentual is < 0 or > 0.5m)
            erros.Add("O imposto tem de estar entre 0 e 0,5 (0% a 50%).");
        if (p.CapitalPorHectare <= 0)
            erros.Add("O capital por hectare tem de ser maior que zero.");
        if (p.PrazoAdesaoDiasAposSementeira is < 0 or > 60)
            erros.Add("O prazo de adesão tem de estar entre 0 e 60 dias depois da sementeira.");
        if (p.MinimoCoberturaDadosPercentual is < 0.5m or > 1m)
            erros.Add("O mínimo de dias com dados tem de estar entre 0,5 e 1 (50% a 100%).");
        if (p.RaioMaximoEstacaoKm is < 1 or > 100)
            erros.Add("O raio máximo até à estação tem de estar entre 1 e 100 km.");
        if (p.LimiteAutorizacaoAutomatica < 0)
            erros.Add("O limite de autorização automática não pode ser negativo.");

        var fases = p.Fases;
        if (fases.Count == 0)
        {
            erros.Add("O produto precisa de pelo menos uma fase.");
            return erros;
        }

        var ordenadas = fases.OrderBy(f => f.DiaInicio).ToList();
        if (ordenadas[0].DiaInicio != 0)
            erros.Add("A primeira fase tem de começar no dia 0 (dia da sementeira).");

        for (var i = 0; i < ordenadas.Count; i++)
        {
            var f = ordenadas[i];
            var nome = string.IsNullOrWhiteSpace(f.Nome) ? $"Fase {i + 1}" : f.Nome;
            if (string.IsNullOrWhiteSpace(f.Nome))
                erros.Add($"A fase {i + 1} precisa de um nome.");
            else if (f.Nome.Length > 100)
                erros.Add($"{nome}: o nome tem no máximo 100 caracteres.");
            if (f.DiaFim < f.DiaInicio)
                erros.Add($"{nome}: o dia de fim ({f.DiaFim}) não pode ser antes do dia de início ({f.DiaInicio}).");
            if (i > 0)
            {
                var anterior = ordenadas[i - 1];
                if (f.DiaInicio <= anterior.DiaFim)
                    erros.Add($"{nome}: sobrepõe-se à fase anterior (começa no dia {f.DiaInicio}, a anterior acaba no dia {anterior.DiaFim}).");
                else if (f.DiaInicio != anterior.DiaFim + 1)
                    erros.Add($"{nome}: há um intervalo sem cobertura entre o dia {anterior.DiaFim} e o dia {f.DiaInicio}. As fases têm de ser seguidas.");
            }
            if (f.PesoCapital is <= 0 or > 1)
                erros.Add($"{nome}: o peso tem de estar entre 0 e 1.");
            if (f.SaidaMm < 0)
                erros.Add($"{nome}: a saída não pode ser negativa.");
            switch (f.Indice)
            {
                case TipoIndice.AcumuladaMm when f.GatilhoMm <= f.SaidaMm:
                    erros.Add($"{nome}: o gatilho ({f.GatilhoMm.ToMm()}) tem de ser maior que a saída ({f.SaidaMm.ToMm()}).");
                    break;
                case TipoIndice.Cdd:
                    // Dias secos seguidos: paga quando SOBE; a saída (máximo) tem de ser maior que o gatilho e caber na fase.
                    if (f.GatilhoMm < 1 || f.GatilhoMm != decimal.Truncate(f.GatilhoMm) || f.SaidaMm != decimal.Truncate(f.SaidaMm))
                        erros.Add($"{nome}: no índice CDD o gatilho e a saída são dias inteiros (gatilho ≥ 1).");
                    if (f.SaidaMm <= f.GatilhoMm)
                        erros.Add($"{nome}: no índice CDD a saída ({f.SaidaMm:0.##} dias) tem de ser maior que o gatilho ({f.GatilhoMm:0.##} dias).");
                    if (f.SaidaMm > f.DiaFim - f.DiaInicio + 1)
                        erros.Add($"{nome}: a saída ({f.SaidaMm:0.##} dias) não cabe na fase ({f.DiaFim - f.DiaInicio + 1} dias).");
                    break;
                case TipoIndice.Spi:
                    erros.Add($"{nome}: {Calculators.Indicadores.IndicadorSpi.MotivoIndisponivel}");
                    break;
                case TipoIndice.ExcessoMm when f.SaidaMm <= f.GatilhoMm || f.GatilhoMm < 0:
                    erros.Add($"{nome}: no índice de excesso de chuva a saída ({f.SaidaMm.ToMm()}) tem de ser maior que o gatilho ({f.GatilhoMm.ToMm()}).");
                    break;
                case TipoIndice.ExcessoMm:
                    break;
                case not (TipoIndice.AcumuladaMm or TipoIndice.Cdd or TipoIndice.Spi or TipoIndice.ExcessoMm):
                    erros.Add($"{nome}: índice desconhecido.");
                    break;
            }
        }

        if (fases.Select(f => f.Nome.Trim().ToLowerInvariant()).Distinct().Count() != fases.Count)
            erros.Add("Cada fase tem de ter um nome diferente.");

        var soma = fases.Sum(f => f.PesoCapital);
        if (Math.Abs(soma - 1m) > ToleranciaPesos)
            erros.Add($"A soma dos pesos das fases tem de ser 1 (100%). Agora é {soma:0.####}.");

        return erros;
    }
}
