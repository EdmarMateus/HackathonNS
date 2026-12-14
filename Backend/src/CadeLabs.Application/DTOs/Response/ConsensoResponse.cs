using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record ValorFonteConsensoResponse(string FonteCodigo, PapelFonte Papel, decimal? Milimetros, bool Calibrado, decimal? Diferenca);

/// <param name="Milimetros">Chuva acumulada usada nas decisões. Nulo = em falta (nunca zero).</param>
/// <param name="Outras">Confirmação e sombra: só para comparar, não entram na decisão.</param>
public record PentadaConsensoResponse(DateOnly Inicio, DateOnly Fim, decimal? Milimetros, ValorFonteConsensoResponse? Decisora,
    IReadOnlyList<ValorFonteConsensoResponse> Outras, string Explicacao);

public record ConsensoResponse(Provincia Provincia, string LocalCodigo, DateOnly Inicio, DateOnly Fim, IReadOnlyList<PentadaConsensoResponse> Pentadas);
