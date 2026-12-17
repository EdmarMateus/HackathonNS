using System.Text;
using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Trabalhos;

public interface ITrabalhoService
{
    /// <summary>Cria um trabalho Pendente. Com a mesma chave de idempotência devolve o existente (Novo = false).</summary>
    Task<(TrabalhoResponse Trabalho, bool Novo)> EnfileirarAsync(TipoTrabalho tipo, object entrada, string? chave, CancellationToken ct);
    Task<TrabalhoResponse> GetAsync(Guid id, CancellationToken ct);
    Task<PaginaResponse<TrabalhoResponse>> ListAsync(EstadoTrabalho? estado, string? cursor, int? limite, CancellationToken ct);
    /// <summary>Pendente → Cancelado já; EmCurso → pede o cancelamento (o worker pára no próximo ponto de progresso).</summary>
    Task<TrabalhoResponse> CancelarAsync(Guid id, string? motivo, CancellationToken ct);
    /// <summary>Resposta de um trabalho já lido (listas sem um pedido por linha).</summary>
    TrabalhoResponse ToResponse(TrabalhoSegundoPlano t);
}

public class TrabalhoService(ITrabalhoRepository trabalhos, IAuditoriaService auditoria, IActorContext actor, IClock clock,
    OpcoesTrabalhos opcoes, OpcoesConsultas consultas, IUnitOfWork unitOfWork) : ITrabalhoService
{
    public async Task<(TrabalhoResponse Trabalho, bool Novo)> EnfileirarAsync(TipoTrabalho tipo, object entrada, string? chave, CancellationToken ct)
    {
        if (chave is not null && await trabalhos.GetByChaveAsync(chave, ct) is { } existente)
            return (ToResponse(existente), false);
        var t = new TrabalhoSegundoPlano
        {
            Tipo = tipo,
            Estado = EstadoTrabalho.Pendente,
            Mensagem = "Na fila.",
            CriadoPor = actor.Nome,
            EntradaJson = EntradaTrabalho.Serializar(entrada),
            ChaveIdempotencia = chave,
            ProximaTentativa = clock.AgoraUtc
        };
        await trabalhos.AddAsync(t, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return (ToResponse(t), true);
    }

    public async Task<TrabalhoResponse> GetAsync(Guid id, CancellationToken ct) =>
        ToResponse(await trabalhos.GetByIdAsync(id, ct) ?? throw new NotFoundException("Trabalho não encontrado."));

    public async Task<PaginaResponse<TrabalhoResponse>> ListAsync(EstadoTrabalho? estado, string? cursor, int? limite, CancellationToken ct)
    {
        var n = Math.Clamp(limite ?? consultas.LimitePaginaPorDefeito, 1, consultas.LimitePaginaMaximo);
        var (antesDe, antesDeId) = Cursor.Ler(cursor);
        var lista = await trabalhos.ListAsync(estado, antesDe, antesDeId, n + 1, ct);
        var pagina = lista.Take(n).ToList();
        return new PaginaResponse<TrabalhoResponse>(pagina.Select(ToResponse).ToList(),
            lista.Count > n ? Cursor.Escrever(pagina[^1].CreatedAt, pagina[^1].Id) : null);
    }

    public async Task<TrabalhoResponse> CancelarAsync(Guid id, string? motivo, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "cancelar um trabalho");
        var t = await trabalhos.GetByIdAsync(id, ct) ?? throw new NotFoundException("Trabalho não encontrado.");
        if (t.Estado is EstadoTrabalho.Concluido or EstadoTrabalho.Falhou or EstadoTrabalho.Cancelado)
            throw new ValidacaoException("TRABALHO_TERMINADO", "estado", $"O trabalho já está {t.Estado.GetDescription().ToLowerInvariant()}.");
        var antes = t.Estado;
        if (t.Estado == EstadoTrabalho.Pendente)
        {
            t.Estado = EstadoTrabalho.Cancelado;
            t.TerminadoEm = clock.AgoraUtc;
            t.Mensagem = $"Cancelado por {actor.Nome}.";
        }
        else
        {
            t.CancelamentoPedido = true;
            t.Mensagem = $"Cancelamento pedido por {actor.Nome}; pára no próximo ponto de progresso.";
        }
        await auditoria.RegistarAsync(AccoesAuditoria.CancelarTrabalho, EntidadesAuditoria.Trabalho, t.Id,
            $"{t.Tipo.GetDescription()}: antes {antes.GetDescription().ToLowerInvariant()}, depois {(t.Estado == EstadoTrabalho.Cancelado ? "cancelado" : "cancelamento pedido")}. " +
            $"Motivo: {(string.IsNullOrWhiteSpace(motivo) ? "não indicado" : motivo.Trim())}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(t);
    }

    public TrabalhoResponse ToResponse(TrabalhoSegundoPlano t)
    {
        int? retry = t.Estado switch
        {
            EstadoTrabalho.Pendente when t.ProximaTentativa is { } p && p > clock.AgoraUtc =>
                (int)Math.Ceiling((p - clock.AgoraUtc).TotalSeconds),
            EstadoTrabalho.Pendente or EstadoTrabalho.EmCurso => Math.Max(opcoes.IntervaloSondagemSegundos, 1) * 2,
            _ => null
        };
        var mensagens = new List<string> { t.Mensagem };
        JsonElement? resultado = null;
        if (t.ResultadoJson is { } rj)
        {
            resultado = JsonDocument.Parse(rj).RootElement.Clone();
            if (resultado.Value.ValueKind == JsonValueKind.Object && resultado.Value.TryGetProperty("erros", out var erros) && erros.ValueKind == JsonValueKind.Array)
                mensagens.AddRange(erros.EnumerateArray().Select(e => e.ToString()).Take(20));
        }
        return new TrabalhoResponse(t.Id, t.Tipo, t.Estado, t.Progresso, mensagens.Where(m => m.Length > 0).ToList(), t.CriadoPor, t.CreatedAt,
            t.IniciadoEm, t.TerminadoEm, t.Tentativas, t.ProximaTentativa, resultado, retry, t.ChaveIdempotencia);
    }
}

/// <summary>Cursor opaco (data de criação + Id), em base64url. Estável mesmo com linhas novas a chegar.</summary>
public static class Cursor
{
    public static string Escrever(DateTime criadoEm, Guid id) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes($"{criadoEm.Ticks}:{id}")).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static (DateTime? Antes, Guid? Id) Ler(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor)) return (null, null);
        try
        {
            var b = cursor.Replace('-', '+').Replace('_', '/');
            b += new string('=', (4 - b.Length % 4) % 4);
            var partes = Encoding.UTF8.GetString(Convert.FromBase64String(b)).Split(':');
            return (new DateTime(long.Parse(partes[0]), DateTimeKind.Utc), Guid.Parse(partes[1]));
        }
        catch (Exception e) when (e is FormatException or IndexOutOfRangeException or ArgumentException or OverflowException)
        {
            throw new ValidacaoException("CURSOR_INVALIDO", "cursor", "Cursor inválido: use o valor devolvido pela página anterior.");
        }
    }
}
