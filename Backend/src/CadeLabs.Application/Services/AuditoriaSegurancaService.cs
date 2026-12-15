using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class AuditoriaSegurancaService(
    IEventoSegurancaRepository eventos,
    IUtilizadorRepository utilizadores,
    IContextoPedido pedido,
    IActorContext actor,
    IClock clock) : IAuditoriaSegurancaService
{
    public const string Anonimo = "Anónimo";

    public Task RegistarAsync(TipoEventoSeguranca tipo, Guid? utilizadorId, string? email, string detalhe, CancellationToken ct) =>
        eventos.AddAsync(new EventoSeguranca
        {
            Em = clock.AgoraUtc,
            Tipo = tipo,
            UtilizadorId = utilizadorId,
            EmailMascarado = string.IsNullOrWhiteSpace(email) ? null : Cortar(PoliticaPalavraPasse.MascararEmail(email.Trim()), 160),
            Actor = Cortar(actor.Perfil == PerfilActor.Sistema && actor.Sub is null ? Anonimo : actor.Nome, 150)!,
            Ip = Cortar(pedido.Ip, 64),
            UserAgent = Cortar(pedido.UserAgent, 300),
            CorrelationId = Cortar(pedido.CorrelationId, 64),
            Detalhe = Cortar(detalhe, 1000)!
        }, ct);

    public async Task<IReadOnlyList<EventoSegurancaResponse>> ListAsync(TipoEventoSeguranca? tipo, string? utilizador, int limite, CancellationToken ct)
    {
        Guid? id = null;
        if (!string.IsNullOrWhiteSpace(utilizador))
        {
            if (Guid.TryParse(utilizador.Trim(), out var g))
                id = g;
            else if (await utilizadores.GetByEmailAsync(PoliticaPalavraPasse.NormalizarEmail(utilizador), ct) is { } u)
                id = u.Id;
            else
                return [];
        }
        return (await eventos.ListAsync(tipo, id, Math.Clamp(limite, 1, 500), ct))
            .Select(e => new EventoSegurancaResponse(e.Id, e.Em, e.Tipo, e.UtilizadorId, e.EmailMascarado, e.Actor, e.Ip, e.UserAgent,
                e.CorrelationId, e.Detalhe))
            .ToList();
    }

    private static string? Cortar(string? s, int max) => s is null ? null : s.Length > max ? s[..max] : s;
}
