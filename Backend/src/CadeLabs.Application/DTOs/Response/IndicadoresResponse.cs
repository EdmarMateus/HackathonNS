namespace CadeLabs.Application.DTOs.Response;

public record IndicadoresResponse(
    ReferenciaIndicadoresResponse Referencia,
    CarteiraIndicadoresResponse Carteira,
    SinistrosIndicadoresResponse Sinistros,
    ClimaIndicadoresResponse Clima,
    CasosIndicadoresResponse Casos,
    IReadOnlyList<ProvinciaIndicadoresResponse> PorProvincia,
    FormulasIndicadoresResponse Formulas);

public record ReferenciaIndicadoresResponse(DateOnly Data, string? Provincia, string? ProvinciaNome, DateOnly JanelaClimaDe, DateOnly JanelaClimaAte, string Nota);

/// <param name="AgricultoresUnicos">Pessoas distintas com apólice não recusada (não é a soma de fazendas).</param>
/// <param name="CapitalSegurado">Soma do capital das apólices Activas (exposição em vigor), AOA.</param>
/// <param name="PremiosEmitidos">Prémio total (com imposto) das apólices emitidas: a aguardar pagamento, activas e encerradas.</param>
/// <param name="PremiosRecebidosSimulados">Prémio das apólices cujo pagamento (simulado) foi feito.</param>
public record CarteiraIndicadoresResponse(
    int AgricultoresUnicos,
    int Fazendas,
    int Parcelas,
    IReadOnlyDictionary<string, int> ApolicesPorEstado,
    decimal CapitalSegurado,
    decimal PremiosEmitidos,
    decimal PremiosRecebidosSimulados);

/// <param name="IndemnizacoesCalculadas">Soma (AOA) de todas as indemnizações com valor &gt; 0, em qualquer estado.</param>
/// <param name="Autorizadas">Soma (AOA) das autorizadas e ainda não pagas.</param>
/// <param name="PagasSimuladas">Soma (AOA) das pagas (simulação).</param>
/// <param name="AguardaAutorizacao">Soma (AOA) das que aguardam autorização de um funcionário.</param>
/// <param name="Suspensas">Soma (AOA) das que têm o pagamento suspenso.</param>
/// <param name="TaxaIndemnizacao">Fracção 0–1; nula se ainda não há apólices avaliadas.</param>
/// <param name="Sinistralidade">Fracção (0,5 = 50%); nula se não há prémios emitidos.</param>
public record SinistrosIndicadoresResponse(
    int ApolicesAvaliadas,
    int ApolicesComIndemnizacao,
    decimal? TaxaIndemnizacao,
    decimal IndemnizacoesCalculadas,
    decimal Autorizadas,
    decimal PagasSimuladas,
    decimal AguardaAutorizacao,
    decimal Suspensas,
    decimal? Sinistralidade);

public record ClimaIndicadoresResponse(IReadOnlyList<EstacaoQualidadeResponse> Estacoes, int AlertasGgpenActivos);

/// <param name="Qualidade">Boa (≥ 80% dos dias), Fraca (≥ 50%), Insuficiente (&lt; 50%) ou SemDados.</param>
public record EstacaoQualidadeResponse(Guid Id, string Nome, string Provincia, DateOnly? UltimaLeitura, int DiasComDadosJanelaActual, int DiasJanela, string Qualidade);

public record CasosIndicadoresResponse(int Abertos, IReadOnlyDictionary<string, int> PorTipo);

public record ProvinciaIndicadoresResponse(string Provincia, string ProvinciaNome, int Agricultores, int Apolices, decimal Capital, decimal Indemnizacoes);

public record FormulasIndicadoresResponse(string Sinistralidade, string TaxaIndemnizacao, string CapitalSegurado, string QualidadeDados);
