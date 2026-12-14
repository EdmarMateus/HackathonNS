using System.Globalization;
using System.Text.Json;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Calculators;

/// <param name="Milimetros">Valor calibrado (nulo se o original estava em falta: continua em falta, nunca zero).</param>
/// <param name="Explicacao">Regra aplicada, em texto simples.</param>
public record ResultadoCalibracao(decimal? Milimetros, string Explicacao);

/// <summary>
/// Calibração de uma fonte. Funções puras: o mesmo método, parâmetros e valor dão sempre o mesmo resultado.
/// Só FactorMultiplicativo está implementado; MapeamentoPorQuantis existe no enum mas recusa-se (METODO_NAO_IMPLEMENTADO).
/// </summary>
public static class CalibracaoCalculator
{
    public static ResultadoCalibracao Calcular(MetodoCalibracao metodo, string parametrosJson, decimal? milimetros)
    {
        switch (metodo)
        {
            case MetodoCalibracao.Nenhuma:
                return new ResultadoCalibracao(milimetros, "Sem calibração: o valor calibrado é igual ao original.");
            case MetodoCalibracao.FactorMultiplicativo:
                var factor = Factor(parametrosJson);
                return milimetros is { } mm
                    ? new ResultadoCalibracao(Arredondamento.MmGuardado(mm * factor),
                        $"Valor calibrado = original × {factor.ToString(CultureInfo.InvariantCulture)} (factor multiplicativo).")
                    : new ResultadoCalibracao(null, "Original em falta: o calibrado também fica em falta.");
            case MetodoCalibracao.MapeamentoPorQuantis:
                throw new ValidacaoException("METODO_NAO_IMPLEMENTADO", "metodo", "O mapeamento por quantis ainda não está implementado.");
            default:
                throw new ValidacaoException("METODO_INVALIDO", "metodo", "Método de calibração desconhecido.");
        }
    }

    /// <summary>
    /// Guarda o valor calibrado ao lado do original. Exige calibração Homologada e da mesma fonte.
    /// Nunca altera <see cref="ObservacaoPrecipitacao.Milimetros"/>.
    /// </summary>
    public static ResultadoCalibracao AplicarA(ObservacaoPrecipitacao observacao, CalibracaoFonte calibracao)
    {
        if (calibracao.Estado != EstadoCalibracao.Homologada)
            throw new ValidacaoException("CALIBRACAO_NAO_HOMOLOGADA", "calibracao", "Só uma calibração homologada se aplica às observações.");
        if (calibracao.FonteDadosId != observacao.FonteDadosId)
            throw new ValidacaoException("CALIBRACAO_DE_OUTRA_FONTE", "calibracao", "A calibração é de outra fonte.");
        var r = Calcular(calibracao.Metodo, calibracao.ParametrosJson, observacao.Milimetros);
        observacao.MilimetrosCalibrados = r.Milimetros;
        observacao.CalibracaoId = calibracao.Id;
        return r;
    }

    private static decimal Factor(string parametrosJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(parametrosJson) ? "{}" : parametrosJson);
            if (doc.RootElement.TryGetProperty("factor", out var f) && f.ValueKind == JsonValueKind.Number && f.TryGetDecimal(out var factor) && factor > 0)
                return factor;
        }
        catch (JsonException) { }
        throw new ValidacaoException("CALIBRACAO_PARAMETROS_INVALIDOS", "parametrosJson", "FactorMultiplicativo precisa de { \"factor\": número > 0 }.");
    }
}
