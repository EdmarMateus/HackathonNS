using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Leitura diária de chuva enviada por uma fonte (INAMET, GGPEN ou simulação).</summary>
public record ChuvaRecebidaRequest(Guid EstacaoId, DateOnly Data, decimal Milimetros, FonteDados Fonte);
