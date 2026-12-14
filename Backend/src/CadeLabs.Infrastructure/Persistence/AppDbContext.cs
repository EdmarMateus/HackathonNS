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
    public DbSet<ParcelaCultura> ParcelaCulturas => Set<ParcelaCultura>();
    public DbSet<ProdutoSeguro> ProdutosSeguro => Set<ProdutoSeguro>();
    public DbSet<FaseCobertura> FasesCobertura => Set<FaseCobertura>();
    public DbSet<EstacaoMeteorologica> EstacoesMeteorologicas => Set<EstacaoMeteorologica>();
    public DbSet<Apolice> Apolices => Set<Apolice>();
    public DbSet<ObservacaoChuva> ObservacoesChuva => Set<ObservacaoChuva>();
    public DbSet<EventoRecebido> EventosRecebidos => Set<EventoRecebido>();
    public DbSet<AvaliacaoFase> AvaliacoesFase => Set<AvaliacaoFase>();
    public DbSet<Indemnizacao> Indemnizacoes => Set<Indemnizacao>();
    public DbSet<Notificacao> Notificacoes => Set<Notificacao>();
    public DbSet<RegistoAuditoria> RegistosAuditoria => Set<RegistoAuditoria>();
    public DbSet<Caso> Casos => Set<Caso>();
    public DbSet<CasoEvento> CasoEventos => Set<CasoEvento>();
    public DbSet<FonteDados> FontesDados => Set<FonteDados>();
    public DbSet<VersaoConjuntoDados> VersoesConjuntoDados => Set<VersaoConjuntoDados>();
    public DbSet<LocalObservacao> LocaisObservacao => Set<LocalObservacao>();
    public DbSet<ObservacaoPrecipitacao> ObservacoesPrecipitacao => Set<ObservacaoPrecipitacao>();
    public DbSet<AtribuicaoFonte> AtribuicoesFonte => Set<AtribuicaoFonte>();
    public DbSet<FicheiroRecebido> FicheirosRecebidos => Set<FicheiroRecebido>();
    public DbSet<CalibracaoFonte> CalibracoesFonte => Set<CalibracaoFonte>();
    public DbSet<LoteImportacao> LotesImportacao => Set<LoteImportacao>();
    public DbSet<MapeamentoFonte> MapeamentosFonte => Set<MapeamentoFonte>();
    public DbSet<ParametroActuarial> ParametrosActuariais => Set<ParametroActuarial>();
    public DbSet<MargemErroFonte> MargensErroFonte => Set<MargemErroFonte>();
    public DbSet<CamadaGeografica> CamadasGeograficas => Set<CamadaGeografica>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

    public async Task ExecutarEmTransacaoAsync(Func<Task> accao, CancellationToken ct = default)
    {
        if (Database.CurrentTransaction is not null)
        {
            await accao();
            return;
        }
        await using var tx = await Database.BeginTransactionAsync(ct);
        await accao();
        await tx.CommitAsync(ct);
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>()
                     .Where(e => e.State == EntityState.Modified))
            entry.Entity.UpdatedAt = DateTime.UtcNow;

        return base.SaveChangesAsync(ct);
    }
}