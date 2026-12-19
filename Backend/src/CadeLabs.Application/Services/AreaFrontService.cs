using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Subscricao;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>
/// Leituras da área do agricultor que faltavam ao front (A03, A09, A11). O Cliente só chega ao que é seu (outro → 404, pelo
/// AcessoDadosService); nenhuma resposta leva telefone, NIF, notas internas, nomes de quem decidiu nem dados do motor.
/// </summary>
public interface IAreaAgricultorService
{
    Task<ZonaParcelaResponse> ZonaParcelaAsync(Guid parcelaId, CancellationToken ct);
    Task<PaginaNumeradaResponse<EventoAgricultorResponse>> EventosApoliceAsync(Guid apoliceId, int? pagina, int? tamanho, CancellationToken ct);
    Task<PaginaNumeradaResponse<PagamentoAgricultorResponse>> PagamentosApoliceAsync(Guid apoliceId, int? pagina, int? tamanho, CancellationToken ct);
    Task<PaginaNumeradaResponse<VisitaAgricultorResponse>> VisitasAsync(Guid? agricultorId, int? pagina, int? tamanho, CancellationToken ct);
}

public class AreaAgricultorService(
    IAcessoDadosService acesso,
    IActorContext actor,
    IParcelaRepository parcelas,
    IFazendaRepository fazendas,
    ICoberturaService cobertura,
    IClimaApoliceService clima,
    IConsultasAreaFront consultas,
    IConsultasPaineis paineis,
    IReferenciaService referencias,
    IParametroActuarialRepository parametros,
    IClock clock,
    OpcoesPaineis? opcoes = null) : IAreaAgricultorService
{
    private const string Moeda = "AOA";
    /// <summary>Teto de missões lidas por agricultor antes de paginar (as parcelas de um agricultor têm poucas).</summary>
    private const int LimiteMissoes = 500;
    private int Maximo => opcoes?.TamanhoMaximoPagina ?? 100;

    public async Task<ZonaParcelaResponse> ZonaParcelaAsync(Guid parcelaId, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Parcela, parcelaId, ct);
        var parcela = await parcelas.GetByIdAsync(parcelaId, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        var fazenda = await fazendas.GetByIdAsync(parcela.FazendaId, ct) ?? throw new NotFoundException("Fazenda não encontrada.");
        var loc = fazenda.Localizacao;
        var v = await cobertura.VerificarAsync(loc, ct);
        var fonte = await clima.FontePrincipalDaProvinciaAsync(loc.Provincia, ct);
        return new ZonaParcelaResponse(parcela.Id, parcela.Nome, fazenda.Id, fazenda.Nome, loc.Provincia.ToString(),
            CatalogoProvincias.Obter(loc.Provincia).Nome, loc.Municipio, loc.Latitude is not null && loc.Longitude is not null,
            v.Estado, v.Estado.GetDescription(), v.Cumpre, v.Codigo, v.Mensagem, v.OQueFalta, v.DistanciaKm, fonte, v.Avisos)
            { Referencia = await ReferenciaAsync(parcela, fazenda, ct) };
    }

    /// <summary>A mesma escolha do simulador (A.1): estação INAMET a menos de 20 km e na mesma zona, senão a célula CHIRPS.</summary>
    private async Task<ReferenciaZonaResponse?> ReferenciaAsync(Domain.Entities.Parcela parcela, Domain.Entities.Fazenda fazenda, CancellationToken ct)
    {
        if (CotacaoService.Geometria(parcela, fazenda) is not { } geo || !CatalogoProvincias.Suportada(fazenda.Localizacao.Provincia)) return null;
        var r = await referencias.EscolherAsync(geo.Latitude, geo.Longitude, fazenda.Localizacao.Provincia, await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct), ct);
        return new(r.Codigo, r.Nome, r.Tipo, r.Virtual, r.DistanciaKm, r.Motivo);
    }

    public async Task<PaginaNumeradaResponse<EventoAgricultorResponse>> EventosApoliceAsync(Guid apoliceId, int? pagina, int? tamanho,
        CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Apolice, apoliceId, ct);
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, Maximo);
        var (eventos, total) = await consultas.EventosDaApoliceAsync(apoliceId, pg, tm, ct);
        var pagamentos = await consultas.PagamentosPorEventoAsync(eventos.Select(e => e.Id).ToList(), ct);
        var itens = eventos.Select(e =>
        {
            LimiteEvento.Resultado? l = null;
            try { l = LimiteEvento.Calcular(e); } catch (Exception ex) when (ex is ValidacaoException or InvalidOperationException) { }
            var p = pagamentos.GetValueOrDefault(e.Id);
            var res = LimiteEvento.Entradas(e) is { Verificacoes: not null } x ? SinistroCalculator.Avaliar(x) : null;
            return new EventoAgricultorResponse(e.Id, e.Referencia, e.JanelaInicio, e.JanelaFim, e.Estado, e.Estado.GetDescription(),
                e.ChuvaMm, l?.LimiteMm, l?.Direccao, e.Nivel, e.ValorCalculado, Moeda, e.Fonte, e.MedidoEm,
                p is null ? null : Pagamento(p, e.Referencia))
                { Campanha = e.Campanha, IndicePct = e.IndicePct, NivelNome = res?.NivelNome, JaPago = res?.JaPago ?? 0m };
        }).ToList();
        return new PaginaNumeradaResponse<EventoAgricultorResponse>(itens, pg, tm, total);
    }

    public async Task<PaginaNumeradaResponse<PagamentoAgricultorResponse>> PagamentosApoliceAsync(Guid apoliceId, int? pagina, int? tamanho,
        CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Apolice, apoliceId, ct);
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, Maximo);
        var (linhas, total) = await consultas.PagamentosDaApoliceAsync(apoliceId, pg, tm, ct);
        return new PaginaNumeradaResponse<PagamentoAgricultorResponse>(linhas.Select(l => Pagamento(l.Pagamento, l.EventoReferencia)).ToList(),
            pg, tm, total);
    }

    public async Task<PaginaNumeradaResponse<VisitaAgricultorResponse>> VisitasAsync(Guid? agricultorId, int? pagina, int? tamanho,
        CancellationToken ct)
    {
        var id = actor.Perfil == PerfilActor.Agricultor ? actor.AgricultorId
            : agricultorId ?? throw new ValidacaoException("AGRICULTOR_OBRIGATORIO", "agricultorId", "Indique o agricultor.");
        if (id is not { } aid) throw new NotFoundException("Agricultor não encontrado.");
        await acesso.ExigirAsync(RecursoProtegido.Agricultor, aid, ct);
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, Maximo);
        var todas = (await paineis.MissoesAsync(null, aid, LimiteMissoes, ct))
            .OrderByDescending(l => l.Missao.DataProposta ?? DateTime.MinValue).ThenByDescending(l => l.Missao.CreatedAt).ToList();
        var itens = todas.Skip((pg - 1) * tm).Take(tm).Select(l =>
        {
            var m = l.Missao;
            var pode = m.Estado is EstadoMissao.Atribuida or EstadoMissao.EmCurso && m.EstadoVisita == EstadoVisita.Proposta;
            return new VisitaAgricultorResponse(m.Id, m.Referencia, m.Tipo, m.Tipo.GetDescription(), m.Estado, m.Estado.GetDescription(),
                l.Contexto.FazendaNome, l.Contexto.ParcelaNome, m.DataProposta, m.EstadoVisita, m.EstadoVisita?.GetDescription(), m.MotivoVisita,
                m.DataLimite, pode, pode ? $"/api/v1/missoes/{m.Id}/visita/responder" : null);
        }).ToList();
        return new PaginaNumeradaResponse<VisitaAgricultorResponse>(itens, pg, tm, todas.Count);
    }

    private static PagamentoAgricultorResponse Pagamento(Domain.Entities.PagamentoIndemnizacao p, string? eventoReferencia) =>
        new(p.Id, p.Referencia, p.EventoSinistroId, eventoReferencia, p.Valor, Moeda, p.Estado, p.Estado.GetDescription(), p.ValorObservado,
            p.Limite, p.RegraAplicada, p.CreatedAt, p.EnviadoEm, p.RecebidoEm);
}

/// <summary>Listas do hub de dados (N08): backtests, calibrações e ficheiros enviados, as mais recentes primeiro.</summary>
public interface IListasDadosService
{
    Task<PaginaNumeradaResponse<TrabalhoResponse>> TrabalhosAsync(TipoTrabalho tipo, int? pagina, int? tamanho, CancellationToken ct);
    Task<PaginaNumeradaResponse<FicheiroDadosResumoResponse>> FicheirosAsync(int? pagina, int? tamanho, CancellationToken ct);
}

public class ListasDadosService(IConsultasAreaFront consultas, ITrabalhoService trabalhos, OpcoesPaineis? opcoes = null) : IListasDadosService
{
    private int Maximo => opcoes?.TamanhoMaximoPagina ?? 100;

    public async Task<PaginaNumeradaResponse<TrabalhoResponse>> TrabalhosAsync(TipoTrabalho tipo, int? pagina, int? tamanho, CancellationToken ct)
    {
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, Maximo);
        var (itens, total) = await consultas.TrabalhosAsync(tipo, pg, tm, ct);
        return new PaginaNumeradaResponse<TrabalhoResponse>(itens.Select(trabalhos.ToResponse).ToList(), pg, tm, total);
    }

    public async Task<PaginaNumeradaResponse<FicheiroDadosResumoResponse>> FicheirosAsync(int? pagina, int? tamanho, CancellationToken ct)
    {
        var (pg, tm) = Paginacao.Normalizar(pagina, tamanho, Maximo);
        var (itens, total) = await consultas.FicheirosAsync(pg, tm, ct);
        return new PaginaNumeradaResponse<FicheiroDadosResumoResponse>(itens.Select(f => new FicheiroDadosResumoResponse(f.Hash, f.Nome,
            f.Contrato, f.RecebidoEm, f.RecebidoPor, f.TamanhoBytes, f.UsoPermitido, f.UsoPermitido.GetDescription())).ToList(), pg, tm, total);
    }
}
