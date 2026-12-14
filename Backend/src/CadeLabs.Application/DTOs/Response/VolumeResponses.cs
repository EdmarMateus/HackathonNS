using System.Text.Json;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Mensagens">Do mais recente para o mais antigo: o que está a fazer, e erros se houver.</param>
/// <param name="RetryAfterSegundos">Quando voltar a perguntar (Pendente/EmCurso); nulo se terminou.</param>
public record TrabalhoResponse(Guid Id, TipoTrabalho Tipo, EstadoTrabalho Estado, int Progresso, IReadOnlyList<string> Mensagens,
    string CriadoPor, DateTime CriadoEm, DateTime? IniciadoEm, DateTime? TerminadoEm, int Tentativas, DateTime? ProximaTentativa,
    JsonElement? Resultado, int? RetryAfterSegundos, string? ChaveIdempotencia);

/// <param name="Cursor">Para a página seguinte (nulo se não houver).</param>
public record PaginaResponse<T>(IReadOnlyList<T> Itens, string? Cursor);

public record ImportacaoRecebidaResponse(string Hash, string Nome, long TamanhoBytes, string Tipo, UsoPermitido UsoPermitido, bool FicheiroNovo,
    TrabalhoResponse Trabalho);

/// <param name="Milimetros">Soma dos dias com valor (nulo se nenhum). Completo só se todos os dias da janela tiverem valor.</param>
public record AcumuladoJanelaResponse(Guid LocalId, string FonteCodigo, DateOnly Inicio, DateOnly Fim, decimal? Milimetros, int DiasComDado,
    int DiasEsperados, decimal CompletudePct, bool Completo, string Metodo);

public record PontoMapaResponse(Guid LocalId, string Codigo, TipoLocalObservacao Tipo, double Latitude, double Longitude, Provincia? Provincia,
    EstadoLocalObservacao Estado, decimal? Milimetros, int DiasComDado, int DiasEsperados, decimal CompletudePct);

public record MapaResponse(string FonteCodigo, DateOnly Inicio, DateOnly Fim, IReadOnlyList<PontoMapaResponse> Pontos, string Metodo);

public record ClimatologiaResponse(Guid LocalId, string FonteCodigo, int PentadaDoAno, int AnoInicio, int AnoFim, int AnosComDado,
    decimal? MediaMm, IReadOnlyDictionary<string, decimal> Percentis, string Metodo, DateTime CalculadaEm);
