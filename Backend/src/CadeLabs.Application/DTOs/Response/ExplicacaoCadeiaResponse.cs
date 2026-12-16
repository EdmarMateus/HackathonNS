namespace CadeLabs.Application.DTOs.Response;

public record MedidoResponse(string Fonte, string? Versao, DateOnly? Data, decimal? ChuvaMm, decimal? NormalMm);
public record ParametroUsadoResponse(string Codigo, int Versao, string Estado, decimal Valor, string Unidade);
public record ResultadoCadeiaResponse(decimal Valor, string Unidade, string Descricao);
public record SensibilidadeResponse(string Cenario, decimal ChuvaMm, int? Nivel, decimal Valor, string Estado);
public record MargemErroResponse(decimal? MargemMm, bool Limitrofe, decimal? DistanciaAoLimiteMm, string Explicacao);

/// <summary>
/// Explicação de um número, sempre por esta ordem: medido (fonte, versão, data) → regra → parâmetros usados → resultado (decimal)
/// → o que mudaria com ±10 mm → margem de erro e Limítrofe → aviso de risco de base. Texto tem o mesmo conteúdo em português simples.
/// </summary>
public record ExplicacaoCadeiaResponse(
    string Tipo,
    Guid Id,
    MedidoResponse? Medido,
    string Regra,
    IReadOnlyList<ParametroUsadoResponse> Parametros,
    ResultadoCadeiaResponse Resultado,
    IReadOnlyList<SensibilidadeResponse> Sensibilidade,
    MargemErroResponse MargemErro,
    string AvisoRiscoBase,
    string Texto);
