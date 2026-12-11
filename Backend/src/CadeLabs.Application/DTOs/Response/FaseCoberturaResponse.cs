namespace CadeLabs.Application.DTOs.Response;

public record FaseCoberturaResponse(
    Guid Id,
    string Nome,
    int DiaInicio,
    int DiaFim,
    decimal PesoCapital,
    decimal GatilhoMm,
    decimal SaidaMm);
