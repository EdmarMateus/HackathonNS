using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Infra;

public static class SaudeEndpoints
{
    /// <summary>
    /// 200 se a base responde e o worker (quando ligado) fez um ciclo recente; 503 caso contrário. Diz também quantos
    /// trabalhos estão pendentes e em curso. Não expõe a connection string nem erros internos.
    /// </summary>
    public static async Task<IResult> ProntoAsync(AppDbContext db, IEstadoWorker worker, OpcoesTrabalhos opcoes, IClock clock,
        EstadoArranque arranque, CancellationToken ct)
    {
        if (!arranque.Concluido)
            return Results.Json(new { status = "not-ready", arranque = arranque.Etapa }, statusCode: 503);

        bool baseOk;
        int? pendentes = null, emCurso = null;
        try
        {
            baseOk = await db.Database.CanConnectAsync(ct);
            if (baseOk)
            {
                pendentes = await db.Trabalhos.CountAsync(t => t.Estado == EstadoTrabalho.Pendente, ct);
                emCurso = await db.Trabalhos.CountAsync(t => t.Estado == EstadoTrabalho.EmCurso, ct);
            }
        }
        catch (Exception) { baseOk = false; }

        var limite = TimeSpan.FromSeconds(Math.Max(1, opcoes.IntervaloSondagemSegundos) * 5 + 30);
        string estadoWorker;
        bool workerOk;
        if (!opcoes.WorkerActivo) { estadoWorker = "desligado"; workerOk = true; }
        else if (worker.Activo && worker.UltimoCicloUtc is { } u && clock.AgoraUtc - u <= limite) { estadoWorker = "activo"; workerOk = true; }
        else { estadoWorker = worker.Activo ? "parado" : "a arrancar"; workerOk = false; }

        var corpo = new
        {
            status = baseOk && workerOk ? "ready" : "not-ready",
            arranque = arranque.Etapa,
            baseDados = baseOk ? "ok" : "indisponivel",
            worker = new { estado = estadoWorker, ultimoCiclo = worker.UltimoCicloUtc, emCursoNesteProcesso = worker.EmCurso, opcoes.Concorrencia },
            trabalhos = new { pendentes, emCurso }
        };
        return baseOk && workerOk ? Results.Ok(corpo) : Results.Json(corpo, statusCode: 503);
    }
}
