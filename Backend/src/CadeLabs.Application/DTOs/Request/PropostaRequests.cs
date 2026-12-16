using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Pedido de proposta: a cotação é refeita e fica fixada até expirar.</summary>
/// <param name="ProdutoId">Opcional: um produto activo concreto (ex.: excesso de chuva). Por omissão: o de seca da cultura e região.</param>
public record CreatePropostaRequest(Guid ParcelaId, DateOnly DataSementeira, decimal? Capital, Guid? ParcelaCulturaId = null, Cultura? Cultura = null,
    Guid? ProdutoId = null);

/// <summary>Aceitar as condições mostradas. Não confirma cobrança.</summary>
public record AceitarPropostaRequest(bool AceitoCondicoes);
