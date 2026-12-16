using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record IngestaoResponse(
    Guid EventoId,
    bool EventoNovo,
    Guid EstacaoId,
    string EstacaoNome,
    DateOnly Data,
    decimal Milimetros,
    OrigemDados Fonte,
    bool AcumuladoMudou,
    string ExplicacaoSimples,
    IReadOnlyList<ApoliceAvaliadaResponse> ApolicesAvaliadas,
    int NotificacoesChuvaCriadas)
{
    /// <summary>Avisos PARAMETRO_ILUSTRATIVO dos parâmetros que decidem o evento.</summary>
    public IReadOnlyList<string> Avisos { get; init; } = [];
}

public record ApoliceAvaliadaResponse(
    Guid ApoliceId,
    string Numero,
    EstadoApolice Estado,
    IReadOnlyList<AvaliacaoFaseResponse> Fases);
