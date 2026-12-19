using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>
/// Arquiva as propostas e apólices que não são do Anexo A: sem condições gravadas ("{}") ou de uma cultura que saiu do piloto. Idempotente.
/// Nada se apaga: muda só o estado, e o anterior fica na auditoria.
/// </summary>
public static class ArquivoModeloAnteriorSeed
{
    private const string SemCondicoes = "{}";

    public static async Task SeedAsync(AppDbContext context, CancellationToken ct)
    {
        var activas = CatalogoCulturas.Suportadas.ToList();
        foreach (var a in await context.Apolices.Where(x => x.Estado != EstadoApolice.Arquivada
                     && (x.CondicoesJson == SemCondicoes || x.Cultura != null && !activas.Contains(x.Cultura.Value))).ToListAsync(ct))
        {
            Auditar(context, EntidadesAuditoria.Apolice, a.Id, a.Estado.ToString(), a.CondicoesJson == SemCondicoes);
            a.Estado = EstadoApolice.Arquivada;
        }
        foreach (var p in await context.Propostas.Where(x => x.Estado != EstadoProposta.Arquivada
                     && (x.CondicoesJson == SemCondicoes || !activas.Contains(x.Cultura))).ToListAsync(ct))
        {
            Auditar(context, EntidadesAuditoria.Proposta, p.Id, p.Estado.ToString(), p.CondicoesJson == SemCondicoes);
            p.Estado = EstadoProposta.Arquivada;
        }
        await context.SaveChangesAsync(ct);
    }

    private static void Auditar(AppDbContext context, string entidade, Guid id, string antes, bool semCondicoes) =>
        context.RegistosAuditoria.Add(new RegistoAuditoria
        {
            Actor = AuditoriaService.NomeSistema, Accao = AccoesAuditoria.ArquivarModeloAnterior, Entidade = entidade, EntidadeId = id,
            Detalhe = $"Estado: {antes} → Arquivada. {(semCondicoes ? "Anterior ao Anexo A: sem período, normal nem tabela gravados." : "De uma cultura que já não faz parte do piloto.")}"
        });
}
