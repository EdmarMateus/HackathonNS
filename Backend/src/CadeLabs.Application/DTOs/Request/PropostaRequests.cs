using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Pedido de proposta: a simulação é refeita e fica fixada até expirar. Campos iguais aos da simulação.</summary>
public record CreatePropostaRequest(Guid ParcelaId, decimal? Capital = null, Guid? ParcelaCulturaId = null, Cultura? Cultura = null,
    Guid? ProdutoId = null, bool FonteAgua = false, AlternativaPremio Alternativa = AlternativaPremio.Nenhuma);

/// <summary>Aceitar as condições mostradas. Não confirma cobrança.</summary>
public record AceitarPropostaRequest(bool AceitoCondicoes);

/// <summary>Uma alteração a uma apólice emitida: o campo e o valor novo (o antigo lê-se da apólice).</summary>
public record AlteracaoEndossoRequest(string Campo, string? Antes, string Depois);
public record CriarEndossoRequest(string Motivo, IReadOnlyList<AlteracaoEndossoRequest> Alteracoes);
