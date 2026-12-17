namespace CadeLabs.Application.DTOs.Request;

/// <param name="Escolha">"gravado" (fica o valor já gravado), "novo" (fica o valor que chegou depois) ou "rejeitar" (nenhum conta).</param>
/// <param name="Motivo">Obrigatório (3–500 caracteres): fica na auditoria.</param>
public record ResolverConflitoRequest(string Escolha, string Motivo);

/// <summary>Pede a avaliação de qualidade de uma fonte e/ou local (sem nenhum: tudo).</summary>
public record AvaliarQualidadeRequest(Guid? FonteDadosId, Guid? LocalObservacaoId);
