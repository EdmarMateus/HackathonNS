using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Pedido de proposta: a simulação é refeita e fica fixada até expirar. Campos iguais aos da simulação.</summary>
public record CreatePropostaRequest(Guid ParcelaId, decimal? Capital = null, Guid? ParcelaCulturaId = null, Cultura? Cultura = null,
    Guid? ProdutoId = null, bool FonteAgua = false, AlternativaPremio Alternativa = AlternativaPremio.Nenhuma);

/// <summary>Aceitar as condições mostradas. Não confirma cobrança.</summary>
public record AceitarPropostaRequest(bool AceitoCondicoes);

/// <summary>O Gestor envia um Inspector à fazenda para validar a proposta aceite.</summary>
public record AtribuirVistoriaRequest(Guid InspectorId, DateOnly DataLimite, string? Instrucoes = null);

/// <summary>Recusar a proposta depois da aceitação (por exemplo, pelo que se viu na vistoria). O agricultor vê o motivo.</summary>
public record RecusarPropostaRequest(string? Motivo);

/// <summary>Uma alteração a uma apólice emitida: o campo e o valor novo (o antigo lê-se da apólice).</summary>
public record AlteracaoEndossoRequest(string Campo, string? Antes, string Depois);
public record CriarEndossoRequest(string Motivo, IReadOnlyList<AlteracaoEndossoRequest> Alteracoes);
