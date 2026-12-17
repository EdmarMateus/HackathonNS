using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record PessoaRefResponse(Guid Id, string Nome);

public record ApoliceRefResponse(Guid Id, string Numero);

public record CasoResumoResponse(
    Guid Id,
    string Numero,
    TipoCaso Tipo,
    string TipoNome,
    EstadoCaso Estado,
    string EstadoNome,
    PrioridadeCaso Prioridade,
    OrigemCaso Origem,
    string Assunto,
    PessoaRefResponse Agricultor,
    Guid? ApoliceId,
    string? ApoliceNumero,
    DateTime CriadoEm,
    string? MotivoPrioridade = null)
{
    /// <summary>Referência legível (A1): PROP-AAAA-NNNN, AGP-AAAA-NNNNN, EVT-NNN, PR-NNNN, PAY-NNN, MS-NNN.</summary>
    public string? Referencia { get; init; }
}

public record CasoDetalheResponse(
    Guid Id,
    string Numero,
    TipoCaso Tipo,
    string TipoNome,
    EstadoCaso Estado,
    string EstadoNome,
    PrioridadeCaso Prioridade,
    OrigemCaso Origem,
    string Assunto,
    string Descricao,
    PessoaRefResponse Agricultor,
    Guid? ApoliceId,
    string? ApoliceNumero,
    DateTime CriadoEm,
    ContextoCasoResponse Contexto,
    IReadOnlyList<CasoEventoResponse> LinhaDoTempo,
    IReadOnlyList<DecisaoPossivelResponse> DecisoesPossiveis,
    string? MotivoPrioridade = null,
    IReadOnlyList<EventoResponse>? EvidenciasGgpen = null,
    string NotaGgpen = "Os alertas do GGPEN são evidência para a análise e podem subir a prioridade; nunca entram no cálculo do pagamento.")
{
    /// <summary>Referência legível (A1): PROP-AAAA-NNNN, AGP-AAAA-NNNNN, EVT-NNN, PR-NNNN, PAY-NNN, MS-NNN.</summary>
    public string? Referencia { get; init; }
    /// <summary>Fecho T7: o que o utilizador actual pode fazer agora (por estado, perfil e propriedade).</summary>
    public IReadOnlyList<AccaoDisponivelResponse> ProximasAccoes { get; init; } = [];
    // A9
    public DateTime? PrazoResposta { get; init; }
    public string? AssuntoCodigo { get; init; }
    public string? Classificacao { get; init; }
    public DateTime? TriadoEm { get; init; }
    public Guid? MissaoId { get; init; }
    /// <summary>Pedido recebido, Triagem concluída, Missão de campo, Relatório e decisão (texto para o Cliente e para o staff).</summary>
    public IReadOnlyList<EtapaResponse> Etapas { get; init; } = [];
}

public record ContextoCasoResponse(
    ApoliceResponse? Apolice,
    IReadOnlyList<AvaliacaoFaseResponse> Avaliacoes,
    IndemnizacaoResponse? Indemnizacao,
    IReadOnlyList<EventoResponse> EventosRelacionados);

public record CasoEventoResponse(Guid Id, string Autor, PerfilActor Perfil, string Texto, bool VisivelAgricultor, TipoEventoCaso Tipo, DateTime Em);

public record DecisaoPossivelResponse(TipoDecisaoCaso Tipo, string Rotulo, bool ExigeMotivo);

public record IndemnizacaoListaResponse(
    Guid Id,
    ApoliceRefResponse Apolice,
    PessoaRefResponse Agricultor,
    decimal ValorCalculado,
    EstadoIndemnizacao Estado,
    string EstadoNome,
    string? AutorizadoPor,
    DateTime? AutorizadoEm,
    DateTime? PagoEm,
    string Explicacao,
    DateTime CalculadaEm);
