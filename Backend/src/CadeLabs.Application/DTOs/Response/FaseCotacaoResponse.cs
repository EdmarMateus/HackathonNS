using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="GatilhoMm">Limiar na unidade do índice (<paramref name="UnidadeIndice"/>): mm para chuva acumulada, dias para CDD.</param>
public record FaseCotacaoResponse(
    string Nome,
    DateOnly DataInicio,
    DateOnly DataFim,
    decimal PesoCapital,
    decimal ValorMaximo,
    decimal GatilhoMm,
    decimal SaidaMm,
    string MensagemSimples,
    string EquivalenciaChuva,
    TipoIndice Indice = TipoIndice.AcumuladaMm,
    string IndiceNome = "chuva acumulada",
    string UnidadeIndice = "mm");
