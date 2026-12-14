using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="GatilhoMm">Na unidade do índice (<paramref name="UnidadeIndice"/>).</param>
public record FaseCoberturaResponse(
    Guid Id,
    string Nome,
    int DiaInicio,
    int DiaFim,
    decimal PesoCapital,
    decimal GatilhoMm,
    decimal SaidaMm,
    TipoIndice Indice = TipoIndice.AcumuladaMm,
    string IndiceNome = "chuva acumulada",
    string UnidadeIndice = "mm");
