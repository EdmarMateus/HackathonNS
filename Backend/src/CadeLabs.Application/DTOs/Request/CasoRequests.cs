using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <param name="Rascunho">A9: true guarda em Rascunho (só o agricultor; invisível ao staff até POST /casos/{id}/submeter).</param>
/// <param name="AssuntoCodigo">A9: assunto do catálogo assuntoCaso; sem assunto escrito, o rótulo do catálogo serve de assunto.</param>
public record CreateCasoRequest(Guid AgricultorId, Guid? ApoliceId, string? Assunto, string? Descricao, bool? Rascunho = null,
    AssuntoCaso? AssuntoCodigo = null);

public record MensagemCasoRequest(string? Texto, bool VisivelAgricultor);

public record DecisaoCasoRequest(TipoDecisaoCaso Tipo, string? Motivo);
