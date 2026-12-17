using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record AvaliacaoQualidadeResponse(int Avaliadas, int Validas, int Suspeitas, int Rejeitadas, int Alteradas, IReadOnlyList<string> Alertas);

/// <param name="Estado">Saudavel, Degradada, Critica ou SemDados (completude e frescura nos últimos FRESCURA_JANELA_DIAS).</param>
public record SaudeFonteResponse(Guid FonteDadosId, string Codigo, string Nome, PapelFonte Papel, bool Activa, SaudeDados Estado, string EstadoNome,
    decimal CompletudePct, int? DiasSemDados, DateTime? UltimaIngestao, int Locais, IReadOnlyList<string> Motivos);

public record SaudeLocalResponse(Guid LocalObservacaoId, string Codigo, string FonteCodigo, bool Virtual, SaudeDados Estado, string EstadoNome,
    decimal CompletudePct, int? DiasSemDados, int Suspeitas, int Rejeitadas, IReadOnlyList<string> Motivos);

/// <summary>GET /qualidade/resumo: o estado dos dados para o painel da NOSSA.</summary>
public record QualidadeResumoResponse(
    IReadOnlyDictionary<string, int> ObservacoesPorEstado,
    int ConflitosPendentes,
    IReadOnlyList<SaudeFonteResponse> Fontes,
    int EstacoesCriticas,
    int EstacoesDegradadas,
    IReadOnlyList<SaudeLocalResponse> EstacoesComProblemas,
    IReadOnlyList<string> Alertas,
    int JanelaDias,
    DateTime CalculadoEm);

public record ConflitoObservacaoResponse(Guid Id, string FonteCodigo, string LocalCodigo, DateOnly Inicio, DateOnly Fim,
    decimal? MilimetrosGravado, decimal? MilimetrosNovo, string VersaoNova, string HashOrigemNovo, string? LinhaOrigemNovo,
    EstadoConflitoObservacao Estado, string EstadoNome, string? MotivoResolucao, string? ResolvidoPor, DateTime? ResolvidoEm, DateTime CriadoEm);

/// <param name="ChirpsMm">Chuva CHIRPS na mesma lacuna, na célula mais próxima: só informação, nunca entra nos cálculos.</param>
public record LacunaResponse(DateOnly Inicio, DateOnly Fim, int Dias, decimal? ChirpsMm, int ChirpsDiasComValor);

public record LacunasEstacaoResponse(Guid LocalObservacaoId, string Codigo, string? FonteCodigo, DateOnly Inicio, DateOnly Fim, int DiasSemDadosValidos,
    IReadOnlyList<LacunaResponse> Lacunas, string? CelulaChirps, string Aviso);
