using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <summary>Novo papel de uma fonte numa província. O motivo é obrigatório e fica na auditoria.</summary>
public record AlterarPapelAtribuicaoRequest(PapelFonte? Papel, string? Motivo, Guid? MargemErroFonteId = null);
