using CadeLabs.Application.Calculators;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record MargemErroFonteResponse(Guid Id, Guid FonteDadosId, string FonteCodigo, Guid? ReferenciaFonteDadosId, string? ReferenciaCodigo,
    RegiaoClimatica Regiao, Granularidade Granularidade, decimal? ViesMedioMm, decimal? EamMm, decimal? RmseMm, decimal? Correlacao, int N,
    ReferenciaMargem Referencia, DateOnly PeriodoReferenciaInicio, DateOnly PeriodoReferenciaFim, EstadoMargem Estado, decimal CompletudePct,
    int NumeroPentadas, string Metodo, string CalculadoPor, DateTime CalculadaEm, string Natureza);

public record ParametroActuarialResponse(Guid Id, string Codigo, string Descricao, decimal Valor, string Unidade, EscopoParametro Escopo,
    string? EscopoId, EstadoParametro Estado, string Origem, string Justificacao, int Versao, DateOnly ValidoDe, DateOnly? ValidoAte,
    string? AprovadoPor, string? ReferenciaDocumento, decimal? Incerteza, string? Metodo, DateOnly? PeriodoInicio, DateOnly? PeriodoFim,
    OrigemParametro? OrigemTipo = null, decimal? IncertezaMin = null, decimal? IncertezaMax = null, decimal? ValorMin = null, decimal? ValorMax = null);

/// <summary>Uma versão de um parâmetro, tal como ficou gravada.</summary>
public record ParametroVersaoResponse(string Codigo, int Versao, decimal Valor, string Unidade, EstadoParametro Estado, OrigemParametro? OrigemTipo,
    string Origem, string Justificacao, string? Metodo, DateOnly? PeriodoInicio, DateOnly? PeriodoFim, decimal? IncertezaMin, decimal? IncertezaMax,
    DateOnly ValidoDe, DateOnly? ValidoAte, string? AprovadoPor, string? ReferenciaDocumento, string Motivo, string CriadaPor, DateTime CriadaEm);

/// <summary>Parâmetro ainda Ilustrativo ou Provisório, com a pergunta a fazer à NOSSA.</summary>
public record ParametroPendenteResponse(string Codigo, string Descricao, decimal Valor, string Unidade, EstadoParametro Estado, string Pergunta);

/// <summary>Uma regra comercial do ecrã "Preço e cobertura": o valor em vigor, o inicial (para repor) e os limites aceites.</summary>
/// <param name="AlteradaEm">Última alteração; nulo se ainda é o valor inicial.</param>
public record RegraSeguroResponse(string Codigo, string Descricao, decimal Valor, decimal ValorInicial, string Unidade, decimal? ValorMin, decimal? ValorMax,
    int Versao, EstadoParametro Estado, DateTime? AlteradaEm, string? AlteradaPor);

/// <param name="Antes">Resumo antes; nulo se o código não existe.</param>
/// <param name="Depois">Resumo depois; nulo se a linha tem erros.</param>
/// <param name="Ok">Sem erros (no modo aplicar, só grava se todas as linhas estiverem ok).</param>
/// <param name="Avisos">Ex.: PARAMETRO_ILUSTRATIVO, FORMULA_NEUTRALIZADA, SEM_ALTERACAO.</param>
public record LinhaImportacaoParametroResponse(int Linha, string Codigo, string? Antes, string? Depois, bool Alterada, IReadOnlyList<string> Erros,
    bool Ok = false, decimal? ValorActual = null, decimal? ValorNovo = null, IReadOnlyList<string>? Avisos = null);

/// <summary>Contagem do que falta confirmar com a NOSSA (painel do Gestor).</summary>
public record ParametrosPendentesResumoResponse(int Total, IReadOnlyDictionary<string, int> PorEstado, int SemJustificacao, int SemFonte);

/// <param name="Gravado">false no modo simulado (gravar=false) ou se alguma linha tem erros.</param>
/// <param name="Modo">"previa" ou "aplicar".</param>
public record ImportacaoParametrosResponse(bool Gravado, bool Valida, int Linhas, int Alteradas, IReadOnlyList<LinhaImportacaoParametroResponse> Resultado,
    string Modo = "previa");

public record CamadaGeograficaResponse(Guid Id, string Nome, string Origem, string HashSha256, int NumeroPoligonos, DateTime RecebidoEm,
    string RecebidoPor, IReadOnlyList<string> Avisos, bool Nova);

/// <param name="Metodo">Como se decidiu (geometria plana WGS84; fronteira conta como dentro).</param>
public record PontoNaCamadaResponse(Guid CamadaId, double Latitude, double Longitude, bool Dentro, int? FeatureIndice,
    IReadOnlyDictionary<string, string?>? Propriedades, string Metodo, string Explicacao);

public record ResultadoGateResponse(bool Aprovado, Guid MargemErroFonteId, IReadOnlyList<CriterioGate> Criterios, string Texto);
