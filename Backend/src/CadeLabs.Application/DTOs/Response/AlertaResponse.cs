using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record AlertaResponse(
    Guid EventoId,
    bool EventoNovo,
    Provincia Provincia,
    string ProvinciaNome,
    DateOnly Data,
    string Descricao,
    int ApolicesNotificadas,
    string Nota);
