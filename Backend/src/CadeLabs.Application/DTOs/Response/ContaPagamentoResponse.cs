using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record ContaPagamentoResponse(TipoContaPagamento? Tipo, string? TipoNome, string? Numero, bool Validada, DateTime? ValidadaEm, string Nota);
