namespace CadeLabs.Application.DTOs.Request;

/// <summary>
/// Nova versão do produto: o limite de autorização automática e o motivo (obrigatório). Período, custo, prémio e tabela de
/// indemnizações mudam-se nos parâmetros (PUT /parametros/{codigo}); esta versão fotografa os que estiverem em vigor.
/// </summary>
public record NovaVersaoProdutoRequest(decimal LimiteAutorizacaoAutomatica, string? Motivo, IReadOnlyDictionary<string, string>? MotivosParametros = null);
