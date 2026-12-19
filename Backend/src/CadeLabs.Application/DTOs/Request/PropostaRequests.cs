using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Pedido de proposta: a cotação é refeita e fica fixada até expirar.</summary>
/// <param name="ProdutoId">Opcional: um produto activo concreto (ex.: excesso de chuva). Por omissão: o de seca da cultura e região.</param>
public record CreatePropostaRequest(Guid ParcelaId, DateOnly DataSementeira, decimal? Capital, Guid? ParcelaCulturaId = null, Cultura? Cultura = null,
    Guid? ProdutoId = null);

/// <summary>Aceitar as condições mostradas. Não confirma cobrança.</summary>
public record AceitarPropostaRequest(bool AceitoCondicoes);

/// <summary>O Gestor envia um Inspector à fazenda para validar a proposta aceite.</summary>
public record AtribuirVistoriaRequest(Guid InspectorId, DateOnly DataLimite, string? Instrucoes = null);

/// <summary>Recusar a proposta depois da aceitação (por exemplo, pelo que se viu na vistoria). O agricultor vê o motivo.</summary>
public record RecusarPropostaRequest(string? Motivo);
