using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Severidade">Nula se a fase estiver suspensa por falta de dados.</param>
/// <param name="ValorCalculado">Nulo enquanto a fase não estiver Fechada.</param>
/// <param name="Indice">Índice da fase (P5). Em CDD, GatilhoMm/SaidaMm são dias e ValorIndice é a maior sequência seca.</param>
public record AvaliacaoFaseResponse(
    Guid FaseId,
    string Nome,
    DateOnly DataInicio,
    DateOnly DataFim,
    decimal PesoCapital,
    decimal ValorMaximo,
    decimal GatilhoMm,
    decimal SaidaMm,
    decimal AcumuladoMm,
    int DiasComDados,
    int DiasJanela,
    EstadoAvaliacaoFase Estado,
    string EstadoNome,
    decimal? Severidade,
    decimal? ValorCalculado,
    string Explicacao,
    string MensagemSimples,
    string PassoResumo,
    IReadOnlyList<string> Passos,
    IReadOnlyList<LeituraResponse> Leituras,
    IReadOnlyList<PontoSerieResponse> SerieDiaria,
    TipoIndice Indice = TipoIndice.AcumuladaMm,
    string IndiceNome = "chuva acumulada",
    decimal? ValorIndice = null,
    string UnidadeIndice = "mm");

/// <summary>Um dia da janela: mm do dia (nulo = sem leitura) e acumulado até esse dia.</summary>
public record PontoSerieResponse(DateOnly Data, decimal? Mm, decimal AcumuladoMm);
