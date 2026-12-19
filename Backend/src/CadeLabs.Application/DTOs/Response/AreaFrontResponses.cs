using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

// ---------- A03: zona da parcela (Cliente: só a sua) ----------

/// <param name="PodeContratar">A zona cumpre a cobertura mínima para emitir seguro.</param>
/// <param name="Codigo">ZONA_SEM_COBERTURA, ZONA_SO_GRELHA ou ESTACAO_FORA_DO_RAIO quando não cumpre.</param>
/// <param name="FontePrincipal">Fonte que decide na zona: estação terrestre; nunca grelha nem CHIRPS. Null = sem fonte principal.</param>
public record ZonaParcelaResponse(
    Guid ParcelaId,
    string ParcelaNome,
    Guid FazendaId,
    string FazendaNome,
    string ProvinciaCodigo,
    string ProvinciaNome,
    string Municipio,
    bool TemCoordenadas,
    EstadoCobertura EstadoCobertura,
    string EstadoCoberturaNome,
    bool PodeContratar,
    string? Codigo,
    string Mensagem,
    IReadOnlyList<string> OQueFalta,
    double? DistanciaEstacaoKm,
    FonteClimaResponse? FontePrincipal,
    IReadOnlyList<string> Avisos)
{
    /// <summary>Onde se mediria a chuva desta parcela (A.1), como no simulador. Nula sem coordenadas ou fora do piloto.</summary>
    public ReferenciaZonaResponse? Referencia { get; init; }
}

/// <param name="Virtual">Estação virtual: série estimada, não medida.</param>
public record ReferenciaZonaResponse(string Codigo, string Nome, TipoFonteChuva Tipo, bool Virtual, double DistanciaKm, string Motivo);

// ---------- A09: eventos e pagamentos da apólice do próprio agricultor (sem campos internos) ----------

public record PagamentoAgricultorResponse(
    Guid Id,
    string? Referencia,
    Guid EventoId,
    string? EventoReferencia,
    decimal Valor,
    string Moeda,
    EstadoPagamentoIndemnizacao Estado,
    string EstadoNome,
    decimal ValorObservado,
    decimal Limite,
    string RegraAplicada,
    DateTime CriadoEm,
    DateTime? EnviadoEm,
    DateTime? RecebidoEm);

/// <param name="Fonte">Código da fonte que mediu o valor do evento.</param>
public record EventoAgricultorResponse(
    Guid Id,
    string? Referencia,
    DateOnly JanelaInicio,
    DateOnly JanelaFim,
    EstadoEventoSinistro Estado,
    string EstadoNome,
    decimal ChuvaMm,
    decimal? LimiteMm,
    string? Direccao,
    int? Nivel,
    decimal ValorCalculado,
    string Moeda,
    string Fonte,
    DateOnly? MedidoEm,
    PagamentoAgricultorResponse? Pagamento)
{
    public string? Campanha { get; init; }
    public decimal? IndicePct { get; init; }
    public string? NivelNome { get; init; }
    /// <summary>O que já tinha sido pago nesta campanha pelo mesmo tipo de evento, já descontado no valor.</summary>
    public decimal JaPago { get; init; }
}

// ---------- A11: visitas nas parcelas do agricultor ----------

/// <param name="PodeResponder">A visita está proposta e a missão activa: o agricultor pode aceitar, reagendar ou recusar.</param>
public record VisitaAgricultorResponse(
    Guid MissaoId,
    string? Referencia,
    TipoMissao Tipo,
    string TipoNome,
    EstadoMissao Estado,
    string EstadoNome,
    string FazendaNome,
    string ParcelaNome,
    DateTime? DataProposta,
    EstadoVisita? EstadoVisita,
    string? EstadoVisitaNome,
    string? MotivoVisita,
    DateOnly DataLimite,
    bool PodeResponder,
    string? ResponderHref);

// ---------- N08: ficheiros enviados ----------

public record FicheiroDadosResumoResponse(
    string Hash,
    string Nome,
    string Contrato,
    DateTime RecebidoEm,
    string RecebidoPor,
    long TamanhoBytes,
    UsoPermitido UsoPermitido,
    string UsoPermitidoNome);
