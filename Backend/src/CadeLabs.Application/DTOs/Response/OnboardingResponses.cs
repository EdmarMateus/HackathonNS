using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Onboarding;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record LoteResponse(Guid Id, Guid FonteDadosId, string FonteCodigo, string NomeFicheiro, string HashSha256, long TamanhoBytes,
    DateTime RecebidoEm, string RecebidoPor, Guid? MapeamentoId, int? MapeamentoVersao, EstadoLote Estado, string ArmazenamentoRef,
    int ObservacoesGravadas, JsonElement? Relatorio, bool Novo);

public record MapeamentoResponse(Guid Id, Guid FonteDadosId, string FonteCodigo, int Versao, FormatoMapeamento Formato, EstadoMapeamento Estado,
    string CriadoPor, DateTime CriadoEm, JsonElement Config);

public record InspeccaoLoteResponse(LoteResponse Lote, RelatorioInspeccao Inspeccao, MapeamentoResponse? MapeamentoProposto);

/// <summary>Relatório de validação (em seco) ou de aceitação de um lote.</summary>
public record RelatorioValidacaoLote(
    Guid MapeamentoId, int MapeamentoVersao, FormatoMapeamento Formato, string VersaoConjunto,
    int Linhas, int Observacoes, int ComValor, int EmFalta, int Locais, DateOnly? De, DateOnly? Ate,
    IReadOnlyList<CompletudeLocal> Completude, IReadOnlyList<ItemRelatorio> Verificacoes,
    int Erros, int Avisos, bool PodeAceitar, int? AGravar, int? JaExistentes, int? LocaisNovos, string Resumo);

public record ValidacaoLoteResponse(LoteResponse Lote, RelatorioValidacaoLote Relatorio);

public record AceitacaoLoteResponse(LoteResponse Lote, RelatorioValidacaoLote Relatorio, IngestaoObservacoesResponse Ingestao,
    IReadOnlyList<string> AtribuicoesCriadas)
{
    /// <summary>Importação por ficheiro (F3): trabalho do pipeline (qualidade → pêntadas → climatologia) enfileirado ao aceitar.</summary>
    public Guid? TrabalhoId { get; init; }
    /// <summary>Importação por ficheiro (F3): cobertura da província antes e depois de aceitar.</summary>
    public CoberturaProvinciaResponse? CoberturaProvincia { get; init; }
    /// <summary>Importação por ficheiro (F2): o mesmo ficheiro já tinha sido aceite para este local; nada mudou.</summary>
    public bool JaImportado { get; init; }
}

public record LocalObservacaoResponse(Guid Id, string Codigo, TipoLocalObservacao Tipo, double Latitude, double Longitude, double? Altitude,
    RegiaoClimatica? Regiao, Provincia? Provincia, EstadoLocalObservacao Estado);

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
