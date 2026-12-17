using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IEventosAutomaticosService
{
    /// <summary>Um ciclo: cada janela fechada de uma apólice activa sem evento gera o evento a partir das pêntadas (idempotente).</summary>
    Task<CicloGeracaoResponse> CicloAsync(CancellationToken ct);
    Task<EvidenciaEventoResponse> EvidenciaAsync(Guid eventoId, CancellationToken ct);
}

/// <summary>
/// Fecho dos dados (D11 b, e). A geração usa o mesmo GerarAsync do pedido manual: a chave de idempotência (apólice, janela, versão da
/// regra), o bloqueio por chave e o índice único garantem um só evento por apólice e janela, mesmo com dois ciclos ao mesmo tempo.
/// </summary>
public class EventosAutomaticosService(
    IEventoSinistroService eventos,
    IEventoSinistroRepository repository,
    IApoliceRepository apolices,
    IRegistoAuditoriaRepository auditoria,
    IClock clock) : IEventosAutomaticosService
{
    public async Task<CicloGeracaoResponse> CicloAsync(CancellationToken ct)
    {
        var m = await eventos.MonitorizarAsync(ct);
        var fechadas = m.Janelas.Where(j => j.EstadoJanela == "Fechada").ToList();
        int gerados = 0, existiam = 0, semDados = 0;
        var detalhes = new List<string>();
        foreach (var j in fechadas)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var e = await eventos.GerarAsync(new GerarEventoRequest(j.ApoliceId, j.JanelaInicio, j.JanelaFim, null, null, null), ct);
                if (e.Duplicado) existiam++;
                else { gerados++; detalhes.Add($"{j.Numero}: evento {e.Estado} (nível {e.Nivel?.ToString() ?? "—"})."); }
            }
            catch (DomainException ex) when (ex is ValidacaoException { Codigo: ChuvaJanelaService.SemDados })
            {
                semDados++;
                detalhes.Add($"{j.Numero}: {ChuvaJanelaService.SemDados} (tenta no próximo ciclo).");
            }
            catch (DomainException ex)
            {
                detalhes.Add($"{j.Numero}: {ex.Message}");
            }
        }
        return new CicloGeracaoResponse(clock.Hoje, fechadas.Count, gerados, existiam, semDados, detalhes);
    }

    public async Task<EvidenciaEventoResponse> EvidenciaAsync(Guid eventoId, CancellationToken ct)
    {
        var e = await repository.GetByIdAsync(eventoId, ct) ?? throw new NotFoundException("Evento de sinistro não encontrado.");
        var r = await eventos.GetAsync(eventoId, ct);
        var apolice = await apolices.GetByIdAsync(e.ApoliceId, ct);
        JsonElement entradas;
        try { entradas = JsonDocument.Parse(string.IsNullOrWhiteSpace(e.EntradasJson) ? "{}" : e.EntradasJson).RootElement.Clone(); }
        catch (JsonException) { entradas = JsonDocument.Parse("{}").RootElement.Clone(); }
        var trilho = (await auditoria.ListAsync(EntidadesAuditoria.EventoSinistro, null, 1000, ct))
            .Where(a => a.EntidadeId == eventoId).OrderBy(a => a.Em)
            .Select(a => new PassoAuditoriaResponse(a.Em, a.Actor, a.Perfil.ToString(), a.Accao, a.Detalhe)).ToList();
        return new EvidenciaEventoResponse(e.Id, e.ApoliceId, apolice?.Numero ?? "", e.JanelaInicio, e.JanelaFim, e.VersaoRegra, e.ChaveIdempotencia, e.Estado,
            e.Fonte, e.FonteVersao, e.MedidoEm, e.OrigemDados, e.ChuvaMm, e.NormalMm,
            e.NormalMm > 0 ? Math.Round(e.ChuvaMm / e.NormalMm * 100m, 1, MidpointRounding.AwayFromZero) : null, e.Nivel, e.ValorCalculado, e.Limitrofe,
            entradas, r.Passos, r.Motivos, r.Decisoes, trilho,
            $"GET /api/v1/eventos/{e.Id}/recalculo volta a calcular com as entradas gravadas e diz se o resultado é igual.");
    }
}
