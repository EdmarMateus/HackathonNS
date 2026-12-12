using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record DemoCarteiraResponse(int Apolices, string Mensagem, IReadOnlyList<DemoCarteiraItemResponse> Itens);

public record DemoCarteiraItemResponse(
    string Codigo,
    string Agricultor,
    string Provincia,
    Guid ApoliceId,
    string Numero,
    EstadoApolice Estado,
    decimal Capital,
    decimal? Indemnizacao,
    EstadoIndemnizacao? EstadoIndemnizacao,
    string Nota);
