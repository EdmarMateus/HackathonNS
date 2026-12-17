using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Regras;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence;

/// <summary>
/// Contadores das referências para a base em memória (testes): a mesma garantia de unicidade do PostgreSQL, por um bloqueio no processo.
/// Um por anfitrião (singleton); sem ele usa-se o global.
/// </summary>
public sealed class ContadoresReferenciaMemoria
{
    public static readonly ContadoresReferenciaMemoria Global = new();
    private readonly Dictionary<(string Tipo, int Ano), long> _valores = [];
    private readonly object _bloqueio = new();

    public long Proximo(string tipo, int ano, long piso, Func<long> valorGuardado)
    {
        lock (_bloqueio)
        {
            if (!_valores.TryGetValue((tipo, ano), out var actual)) actual = valorGuardado();
            var novo = Math.Max(actual + 1, piso + 1);
            _valores[(tipo, ano)] = novo;
            return novo;
        }
    }
}

/// <summary>
/// Atribuição das referências legíveis (A1). No PostgreSQL o número sai de um único INSERT … ON CONFLICT DO UPDATE … RETURNING sobre
/// sequencias_referencia: a linha fica bloqueada até ao fim da instrução (ou da transacção), por isso dois pedidos ao mesmo tempo nunca
/// recebem o mesmo número. Parâmetros sempre ligados (nunca SQL concatenado).
/// </summary>
public static class ReferenciasLegiveis
{
    public static async Task<long> ProximoAsync(AppDbContext db, ContadoresReferenciaMemoria contadores, string tipo, int ano, long piso,
        CancellationToken ct)
    {
        if (db.Database.IsNpgsql())
        {
            var r = await db.Database.SqlQuery<long>($"""
                INSERT INTO sequencias_referencia ("Tipo", "Ano", "Valor") VALUES ({tipo}, {ano}, {piso + 1})
                ON CONFLICT ("Tipo", "Ano") DO UPDATE SET "Valor" = GREATEST(sequencias_referencia."Valor" + 1, EXCLUDED."Valor")
                RETURNING "Valor" AS "Value"
                """).ToListAsync(ct);
            return r[0];
        }
        return contadores.Proximo(tipo, ano, piso, () =>
            db.Set<SequenciaReferencia>().AsNoTracking().Where(s => s.Tipo == tipo && s.Ano == ano).Select(s => (long?)s.Valor).FirstOrDefault() ?? 0);
    }

    /// <summary>Dá referência a cada recurso novo que ainda não a tenha (o Caso já a traz: é o seu número).</summary>
    public static async Task AtribuirAsync(AppDbContext db, ContadoresReferenciaMemoria contadores, CancellationToken ct)
    {
        var novos = db.ChangeTracker.Entries<IComReferencia>()
            .Where(e => e.State == EntityState.Added && string.IsNullOrEmpty(e.Entity.Referencia))
            .Select(e => e.Entity).ToList();
        foreach (var entidade in novos)
        {
            var formato = FormatoReferencia.DoTipo(entidade.GetType());
            if (formato is null) continue;
            var criadoEm = entidade is BaseEntity b ? b.CreatedAt : DateTime.UtcNow;
            var ano = formato.AnoChave(criadoEm);
            var numero = await ProximoAsync(db, contadores, formato.Tipo, ano, 0, ct);
            entidade.Referencia = formato.Formatar(criadoEm.Year, numero);
        }
    }
}
