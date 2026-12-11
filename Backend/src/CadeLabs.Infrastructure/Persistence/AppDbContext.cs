using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Agricultor> Agricultores => Set<Agricultor>();
    public DbSet<Fazenda> Fazendas => Set<Fazenda>();
    public DbSet<Parcela> Parcelas => Set<Parcela>();
    public DbSet<ProdutoSeguro> ProdutosSeguro => Set<ProdutoSeguro>();
    public DbSet<FaseCobertura> FasesCobertura => Set<FaseCobertura>();
    public DbSet<EstacaoMeteorologica> EstacoesMeteorologicas => Set<EstacaoMeteorologica>();
    public DbSet<Apolice> Apolices => Set<Apolice>();
    public DbSet<ObservacaoChuva> ObservacoesChuva => Set<ObservacaoChuva>();
    public DbSet<EventoRecebido> EventosRecebidos => Set<EventoRecebido>();
    public DbSet<AvaliacaoFase> AvaliacoesFase => Set<AvaliacaoFase>();
    public DbSet<Indemnizacao> Indemnizacoes => Set<Indemnizacao>();
    public DbSet<Notificacao> Notificacoes => Set<Notificacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>()
                     .Where(e => e.State == EntityState.Modified))
            entry.Entity.UpdatedAt = DateTime.UtcNow;

        return base.SaveChangesAsync(ct);
    }
}