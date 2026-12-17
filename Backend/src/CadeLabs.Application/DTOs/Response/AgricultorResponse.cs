namespace CadeLabs.Application.DTOs.Response;

/// <summary>Nif e Telefone vêm mascarados (últimos 3 caracteres) para quem não é o próprio Cliente nem o Operador.</summary>
public record AgricultorResponse(Guid Id, string Nome, string Email, string Nif, string? Telefone)
{
    // A4: ficha (só em GET /agricultores/{id}); nulos nas outras respostas.
    public IReadOnlyList<FazendaFichaResponse>? Fazendas { get; init; }
    public IReadOnlyList<ApoliceListaItemResponse>? Apolices { get; init; }
    public IReadOnlyList<EventoListaItemResponse>? Eventos { get; init; }
    public IReadOnlyList<CasoResumoResponse>? Casos { get; init; }
}