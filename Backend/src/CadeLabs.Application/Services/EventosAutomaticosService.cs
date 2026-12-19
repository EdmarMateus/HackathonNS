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
    /// <summary>Um ciclo: avalia cada apólice activa com a cobertura começada; o excesso pode dar evento antes do fim, a seca só depois (idempotente).</summary>
    Task<CicloGeracaoResponse> CicloAsync(CancellationToken ct);
    Task<EvidenciaEventoResponse> EvidenciaAsync(Guid eventoId, CancellationToken ct);
}

/// <summary>
/// Avaliação automática (o worker corre-a de hora a hora). A chave (apólice, campanha, tipo, nível), o bloqueio por apólice e o índice
/// único garantem um só evento por nível, mesmo com dois ciclos ao mesmo tempo.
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
        foreach (var j in m.Janelas.Where(j => j.EstadoJanela != "PorAbrir"))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var e = await eventos.AvaliarAsync(j.ApoliceId, true, null, ct);
                if (e.Duplicado) existiam++;
                else { gerados++; detalhes.Add($"{j.Numero}: evento {e.Estado} (nível {e.Nivel?.ToString() ?? "—"})."); }
            }
            catch (ConflitoException ex) when (ex.Codigo == EventoSinistroService.PorDeterminar)
            {
                // Normal numa campanha em curso; numa terminada quer dizer que ainda faltam dados.
                if (j.EstadoJanela != "Fechada") continue;
                semDados++;
                detalhes.Add($"{j.Numero}: {ex.Message}");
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
        static JsonElement Json(string? texto)
        {
            try { return JsonDocument.Parse(string.IsNullOrWhiteSpace(texto) ? "{}" : texto).RootElement.Clone(); }
            catch (JsonException) { return JsonDocument.Parse("{}").RootElement.Clone(); }
        }
        var entradas = Json(e.EntradasJson);
        var trilho = (await auditoria.ListAsync(EntidadesAuditoria.EventoSinistro, null, 1000, ct))
            .Where(a => a.EntidadeId == eventoId).OrderBy(a => a.Em)
            .Select(a => new PassoAuditoriaResponse(a.Em, a.Actor, a.Perfil.ToString(), a.Accao, a.Detalhe)).ToList();
        return new EvidenciaEventoResponse(e.Id, e.ApoliceId, apolice?.Numero ?? "", e.JanelaInicio, e.JanelaFim, e.VersaoRegra, e.ChaveIdempotencia, e.Estado,
            e.Fonte, e.FonteVersao, e.MedidoEm, e.OrigemDados, e.ChuvaMm, e.NormalMm,
            e.NormalMm > 0 ? Math.Round(e.ChuvaMm / e.NormalMm * 100m, 1, MidpointRounding.AwayFromZero) : null, e.Nivel, e.ValorCalculado, e.Limitrofe,
            entradas, r.Passos, r.Motivos, r.Decisoes, trilho,
            $"GET /api/v1/eventos/{e.Id}/reproduzir soma outra vez a série gravada, confirma o hash e diz se o valor é igual.")
            { Dados = Json(e.EvidenciaJson), HashDados = e.HashDados };
    }
}
