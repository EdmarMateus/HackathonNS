using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Models;

/// <param name="Severidade">Nula quando a fase está suspensa por falta de dados.</param>
/// <param name="ValorCalculado">Só tem valor quando a fase está Fechada (nunca zero "por falta de dados").</param>
public record ResultadoFase(
    DateOnly DataInicio,
    DateOnly DataFim,
    EstadoAvaliacaoFase Estado,
    decimal AcumuladoMm,
    int DiasComDados,
    int DiasJanela,
    decimal? Severidade,
    decimal ValorMaximo,
    decimal? ValorCalculado,
    string Explicacao,
    string MensagemSimples,
    string PassoResumo,
    IReadOnlyList<string> Passos,
    TipoIndice Indice = TipoIndice.AcumuladaMm,
    decimal? ValorIndice = null,
    string UnidadeIndice = "mm");
