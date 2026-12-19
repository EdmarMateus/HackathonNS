using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record ApoliceResponse(
    Guid Id,
    string Numero,
    Guid ParcelaId,
    Guid? ProdutoId,
    Guid? EstacaoId,
    decimal Capital,
    DateOnly DataSementeira,
    EstadoApolice Estado,
    string EstadoNome,
    string? MotivoRecusa,
    decimal PremioPuro,
    decimal Margem,
    decimal Imposto,
    decimal PremioTotal,
    DateOnly DataAdesao,
    DateOnly? DataActivacao,
    Guid? ParcelaCulturaId = null,
    Cultura? Cultura = null,
    string? CulturaNome = null,
    string? FonteTipo = null,
    double? DistanciaFonteKm = null,
    bool LocalizacaoAproximada = false,
    string? RegiaoCodigo = null)
{
    /// <summary>Referência legível (A1): PROP-AAAA-NNNN, AGP-AAAA-NNNNN, EVT-NNN, PR-NNNN, PAY-NNN, MS-NNN.</summary>
    public string? Referencia { get; init; }
    /// <summary>A apólice digital (A.4); nula nas apólices anteriores ao Anexo A.</summary>
    public Subscricao.CondicoesApolice? Condicoes { get; init; }
    /// <summary>Avisos PARAMETRO_ILUSTRATIVO: parâmetros usados que ainda não são Oficial nem Calibrado.</summary>
    public IReadOnlyList<string> Avisos { get; init; } = [];
    /// <summary>Fecho T7: o que o utilizador actual pode fazer agora (por estado, perfil e propriedade).</summary>
    public IReadOnlyList<AccaoDisponivelResponse> ProximasAccoes { get; init; } = [];
}

public record AlteracaoEndossoResponse(string Campo, string? Antes, string Depois);
/// <summary>Alteração registada a uma apólice emitida. A apólice original não muda.</summary>
public record EndossoResponse(Guid Id, Guid ApoliceId, int Numero, string Motivo, IReadOnlyList<AlteracaoEndossoResponse> Alteracoes, string RegistadoPor, DateTime RegistadoEm);
