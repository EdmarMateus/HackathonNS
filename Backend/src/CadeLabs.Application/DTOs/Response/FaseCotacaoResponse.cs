namespace CadeLabs.Application.DTOs.Response;

public record FaseCotacaoResponse(
    string Nome,
    DateOnly DataInicio,
    DateOnly DataFim,
    decimal PesoCapital,
    decimal ValorMaximo,
    decimal GatilhoMm,
    decimal SaidaMm,
    string MensagemSimples,
    string EquivalenciaChuva);
