using System.Text.Json;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record PassoAuditoriaResponse(DateTime Em, string Actor, string Perfil, string Accao, string Detalhe);

/// <summary>
/// Evidência de um evento de sinistro (fecho dos dados, D11 e): o que foi medido, a regra aplicada e cada passo, para reproduzir o
/// cálculo. Entradas é o JSON gravado no momento (chuva, normal, fontes, consenso, níveis, versões dos parâmetros).
/// </summary>
public record EvidenciaEventoResponse(Guid EventoId, Guid ApoliceId, string ApoliceNumero, DateOnly JanelaInicio, DateOnly JanelaFim, int VersaoRegra,
    string ChaveIdempotencia, EstadoEventoSinistro Estado, string Fonte, string? FonteVersao, DateOnly? MedidoEm, string OrigemDados,
    decimal ChuvaMm, decimal NormalMm, decimal? PctNormal, int? Nivel, decimal ValorCalculado, bool Limitrofe, JsonElement Entradas,
    IReadOnlyList<string> Passos, IReadOnlyList<string> Motivos, IReadOnlyList<DecisaoOperadorResponse> Decisoes,
    IReadOnlyList<PassoAuditoriaResponse> Auditoria, string Reproduzir)
{
    /// <summary>O conjunto de dados gravado: fonte, versão, data de extracção e cada dia da série.</summary>
    public JsonElement Dados { get; init; }
    public string? HashDados { get; init; }
}

/// <param name="Gerados">Eventos novos.</param>
/// <param name="SemDados">Janelas fechadas sem pêntadas completas: ficam para o próximo ciclo (falta não é zero).</param>
public record CicloGeracaoResponse(DateOnly Hoje, int JanelasFechadas, int Gerados, int JaExistiam, int SemDados, IReadOnlyList<string> Detalhes);
