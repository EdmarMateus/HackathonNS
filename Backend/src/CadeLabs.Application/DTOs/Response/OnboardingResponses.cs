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
    IReadOnlyList<string> AtribuicoesCriadas);

public record LocalObservacaoResponse(Guid Id, string Codigo, TipoLocalObservacao Tipo, double Latitude, double Longitude, double? Altitude,
    RegiaoClimatica? Regiao, Provincia? Provincia, EstadoLocalObservacao Estado);

public record MargemErroFonteResponse(Guid Id, Guid FonteDadosId, string FonteCodigo, Guid? ReferenciaFonteDadosId, string? ReferenciaCodigo,
    RegiaoClimatica Regiao, Granularidade Granularidade, decimal? ViesMedioMm, decimal? EamMm, decimal? RmseMm, decimal? Correlacao, int N,
    ReferenciaMargem Referencia, DateOnly PeriodoReferenciaInicio, DateOnly PeriodoReferenciaFim, EstadoMargem Estado, decimal CompletudePct,
    int NumeroPentadas, string Metodo, string CalculadoPor, DateTime CalculadaEm, string Natureza);

public record ParametroActuarialResponse(Guid Id, string Codigo, string Descricao, decimal Valor, string Unidade, EscopoParametro Escopo,
    string? EscopoId, EstadoParametro Estado, string Origem, string Justificacao, int Versao, DateOnly ValidoDe, DateOnly? ValidoAte,
    string? AprovadoPor, string? ReferenciaDocumento, decimal? Incerteza, string? Metodo, DateOnly? PeriodoInicio, DateOnly? PeriodoFim);

public record CamadaGeograficaResponse(Guid Id, string Nome, string Origem, string HashSha256, int NumeroPoligonos, DateTime RecebidoEm,
    string RecebidoPor, IReadOnlyList<string> Avisos, bool Nova);

/// <param name="Metodo">Como se decidiu (geometria plana WGS84; fronteira conta como dentro).</param>
public record PontoNaCamadaResponse(Guid CamadaId, double Latitude, double Longitude, bool Dentro, int? FeatureIndice,
    IReadOnlyDictionary<string, string?>? Propriedades, string Metodo, string Explicacao);

public record ResultadoGateResponse(bool Aprovado, Guid MargemErroFonteId, IReadOnlyList<CriterioGate> Criterios, string Texto);
