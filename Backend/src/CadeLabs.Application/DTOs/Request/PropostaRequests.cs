using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Pedido de proposta: a cotação é refeita e fica fixada até expirar.</summary>
public record CreatePropostaRequest(Guid ParcelaId, DateOnly DataSementeira, decimal? Capital, Guid? ParcelaCulturaId = null, Cultura? Cultura = null);

/// <summary>Aceitar as condições mostradas. Não confirma cobrança.</summary>
public record AceitarPropostaRequest(bool AceitoCondicoes);
