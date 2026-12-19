namespace CadeLabs.Application.DTOs.Response;

/// <summary>Tudo o que explica uma apólice: prémio, chuva do período, decisão, fontes e linha do tempo.</summary>
public record ExplicacaoResponse(
    ApoliceResponse Apolice,
    ProdutoResumoResponse? Produto,
    EstacaoResponse? Estacao,
    PremioResponse? Premio,
    AcompanhamentoResponse? Acompanhamento,
    DecisaoResponse Decisao,
    IReadOnlyList<FonteDadosResponse> Fontes,
    IReadOnlyList<LinhaTempoResponse> LinhaTempo,
    IndemnizacaoResponse? Indemnizacao);

/// <param name="Estado">PorActivar, Recusada, EmCurso, Suspensa, ComIndemnizacao, SemIndemnizacao.</param>
public record DecisaoResponse(
    string Estado,
    string Titulo,
    decimal? Valor,
    string Mensagem,
    IReadOnlyList<string> Passos,
    IndemnizacaoResponse? Indemnizacao);

/// <param name="Papel">"Decide o pagamento" ou "Só aviso".</param>
public record FonteDadosResponse(string Fonte, string Papel, int Quantidade, string Descricao);

public record LinhaTempoResponse(DateTime Quando, string Tipo, string Fonte, string Descricao);
