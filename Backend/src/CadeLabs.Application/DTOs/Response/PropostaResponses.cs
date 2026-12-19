using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record PagamentoPremioResponse(Guid Id, Guid PropostaId, decimal Valor, EstadoPagamentoPremio Estado, string EstadoNome,
    string Referencia, bool Simulado, DateTime PedidoEm, DateTime? ConfirmadoEm);

public record PropostaResponse(
    Guid Id,
    EstadoProposta Estado,
    string EstadoNome,
    Guid ParcelaId,
    Cultura Cultura,
    string Campanha,
    Guid ProdutoId,
    int ProdutoVersao,
    DateOnly DataSementeira,
    decimal Capital,
    decimal PremioPuro,
    decimal Margem,
    decimal Imposto,
    decimal PremioTotal,
    IReadOnlyList<string> PremioPassos,
    DateOnly CotadaEm,
    DateOnly ExpiraEm,
    DateTime? CondicoesAceitesEm,
    PagamentoPremioResponse? Pagamento,
    Guid? ApoliceId,
    string? MotivoRecusa,
    string Condicoes)
{
    /// <summary>Referência legível (A1): PROP-AAAA-NNNN, AGP-AAAA-NNNNN, EVT-NNN, PR-NNNN, PAY-NNN, MS-NNN.</summary>
    public string? Referencia { get; init; }
    /// <summary>Vistoria presencial; null enquanto a proposta não foi aceite.</summary>
    public VistoriaPropostaResponse? Vistoria { get; init; }
    /// <summary>Condições completas (A.4) fixadas na proposta; nulas nas propostas anteriores ao Anexo A.</summary>
    public Subscricao.CondicoesApolice? CondicoesApolice { get; init; }
    /// <summary>Avisos PARAMETRO_ILUSTRATIVO dos parâmetros fotografados na cotação.</summary>
    public IReadOnlyList<string> Avisos { get; init; } = [];
    /// <summary>Fecho T7: o que o utilizador actual pode fazer agora (por estado, perfil e propriedade).</summary>
    public IReadOnlyList<AccaoDisponivelResponse> ProximasAccoes { get; init; } = [];
}
