using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <summary>B1: passo da missão no ecrã do Inspector (PorIniciar, EmCurso, Concluido).</summary>
public record PassoMissaoResponse(PassoMissao Passo, string Nome, EstadoPasso Estado, string EstadoNome);

/// <summary>B2: resultado do check-in. Fora do raio é um aviso, não um bloqueio.</summary>
public record CheckInResponse(DateTime Em, double Latitude, double Longitude, double? PrecisaoM, double? DistanciaM, int RaioM,
    bool ForaDoRaio, string? Aviso);

/// <summary>B2: a última preparação guardada, para o ecrã a voltar a mostrar.</summary>
public record PreparacaoVisitaResponse(IReadOnlyList<string> Checklist, string? Notas);

/// <summary>Impedimento por resolver: a visita tem de ser marcada de novo.</summary>
public record ImpedimentoVisitaResponse(TipoImpedimento Tipo, string TipoNome, string Descricao, DateTime Em);

/// <summary>B3: metadados de um anexo (os bytes descarregam-se em Url).</summary>
public record AnexoResponse(Guid Id, DonoAnexo Dono, Guid DonoId, string NomeFicheiro, string TipoConteudo, long Tamanho, string Sha256,
    string? Legenda, DateTime? CapturadoEm, double? Latitude, double? Longitude, string CarregadoPor, DateTime CriadoEm, string Url,
    bool Duplicado = false);

public record RelatorioVersaoResponse(Guid Id, int Versao, string? FaseCultura, decimal? ExtensaoDanosPct, string? CausaProvavel,
    string? Observacoes, string? Recomendacao, DateTime? EnviadoEm, string? EnviadoPor, Guid? ComplementoId, DateTime AlteradoEm,
    bool? DadosConfirmados = null);

public record ComplementoMissaoResponse(Guid Id, int VersaoRevista, bool Aprovado, string Texto, string RevistoPor, DateTime RevistoEm,
    DateTime? RespondidoEm, int? VersaoResposta);

/// <summary>B4: relatório da missão com o rascunho (só para o Inspector), as versões enviadas e as revisões.</summary>
public record RelatorioMissaoV2Response(Guid MissaoId, string? MissaoReferencia, EstadoRelatorioMissao? Estado, string? EstadoNome,
    RelatorioVersaoResponse? Rascunho, IReadOnlyList<RelatorioVersaoResponse> Versoes, IReadOnlyList<ComplementoMissaoResponse> Complementos,
    DateTime? AprovadoEm, string? AprovadoPor);

/// <summary>B6: contacto do agricultor, só para o Inspector da missão enquanto Atribuida ou EmCurso. O NIF nunca sai.</summary>
public record ContactoMissaoResponse(Guid MissaoId, string AgricultorNome, string? Telefone, string Aviso);

/// <summary>B5: estado da sincronização do Inspector (para o modo sem rede).</summary>
public record SincronizacaoEstadoResponse(DateTime AgoraServidor, int MissoesActivas, int RascunhosPorEnviar, int OperacoesRegistadas,
    int OperacoesConcluidas, DateTime? UltimaOperacao, int IdempotenciaDias, long AnexoMaxBytes, int AnexosMaxPorRecurso,
    IReadOnlyList<string> TiposAnexoAceites)
{
    /// <summary>Os últimos relatórios que o servidor recebeu deste Inspector.</summary>
    public IReadOnlyList<RelatorioRecebidoResponse> Recentes { get; init; } = [];
}

public record RelatorioRecebidoResponse(Guid MissaoId, string? Referencia, int Versao, DateTime? EnviadoEm);
