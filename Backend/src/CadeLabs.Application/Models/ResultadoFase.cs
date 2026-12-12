using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Models;

public record ResultadoFase(
    DateOnly DataInicio,
    DateOnly DataFim,
    EstadoAvaliacaoFase Estado,
    decimal AcumuladoMm,
    int DiasComDados,
    int DiasJanela,
    decimal Severidade,
    decimal ValorMaximo,
    decimal ValorCalculado,
    string Explicacao,
    IReadOnlyList<string> Passos);
