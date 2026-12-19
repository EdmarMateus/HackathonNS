using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence;

/// <param name="versoes">Para invalidar a cache de catálogos e mapa quando mudam (opcional: fora da API não há cache).</param>
/// <param name="contadores">Contadores das referências na base em memória (testes); no PostgreSQL não se usam.</param>
public class AppDbContext(DbContextOptions<AppDbContext> options, IVersoesRecursos? versoes = null,
    ContadoresReferenciaMemoria? contadores = null) : DbContext(options), IUnitOfWork
{
    internal ContadoresReferenciaMemoria Contadores => contadores ?? ContadoresReferenciaMemoria.Global;

    public DbSet<Agricultor> Agricultores => Set<Agricultor>();
    public DbSet<Fazenda> Fazendas => Set<Fazenda>();
    public DbSet<Parcela> Parcelas => Set<Parcela>();
    public DbSet<ParcelaCultura> ParcelaCulturas => Set<ParcelaCultura>();
    public DbSet<ProdutoSeguro> ProdutosSeguro => Set<ProdutoSeguro>();
    public DbSet<EstacaoMeteorologica> EstacoesMeteorologicas => Set<EstacaoMeteorologica>();
    public DbSet<Apolice> Apolices => Set<Apolice>();
    public DbSet<Proposta> Propostas => Set<Proposta>();
    public DbSet<AceitacaoCondicoes> AceitacoesCondicoes => Set<AceitacaoCondicoes>();
    public DbSet<PagamentoPremio> PagamentosPremio => Set<PagamentoPremio>();
    public DbSet<EventoSinistro> EventosSinistro => Set<EventoSinistro>();
    public DbSet<PedidoDuplicado> PedidosDuplicados => Set<PedidoDuplicado>();
    public DbSet<DecisaoOperador> DecisoesOperador => Set<DecisaoOperador>();
    public DbSet<ObservacaoChuva> ObservacoesChuva => Set<ObservacaoChuva>();
    public DbSet<EventoRecebido> EventosRecebidos => Set<EventoRecebido>();
    public DbSet<RiscoLocalizacao> RiscosLocalizacao => Set<RiscoLocalizacao>();
    public DbSet<Endosso> Endossos => Set<Endosso>();
    public DbSet<Indemnizacao> Indemnizacoes => Set<Indemnizacao>();
    public DbSet<Notificacao> Notificacoes => Set<Notificacao>();
    public DbSet<NotificacaoEquipa> NotificacoesEquipa => Set<NotificacaoEquipa>();
    public DbSet<RegistoAuditoria> RegistosAuditoria => Set<RegistoAuditoria>();
    public DbSet<Caso> Casos => Set<Caso>();
    public DbSet<CasoEvento> CasoEventos => Set<CasoEvento>();
    public DbSet<FonteDados> FontesDados => Set<FonteDados>();
    public DbSet<VersaoConjuntoDados> VersoesConjuntoDados => Set<VersaoConjuntoDados>();
    public DbSet<LocalObservacao> LocaisObservacao => Set<LocalObservacao>();
    public DbSet<ZonaGeografica> ZonasGeograficas => Set<ZonaGeografica>();
    public DbSet<Missao> Missoes => Set<Missao>();
    // Fecho dos dados: quarentena de conflitos, NDVI e áreas agrícolas do GGPEN, temperatura do INAMET.
    public DbSet<ConflitoObservacao> ConflitosObservacao => Set<ConflitoObservacao>();
    public DbSet<IndiceVegetacao> IndicesVegetacao => Set<IndiceVegetacao>();
    public DbSet<AreaAgricola> AreasAgricolas => Set<AreaAgricola>();
    public DbSet<TemperaturaObservada> TemperaturasObservadas => Set<TemperaturaObservada>();
    public DbSet<ObservacaoPrecipitacao> ObservacoesPrecipitacao => Set<ObservacaoPrecipitacao>();
    public DbSet<AtribuicaoFonte> AtribuicoesFonte => Set<AtribuicaoFonte>();
    public DbSet<FicheiroRecebido> FicheirosRecebidos => Set<FicheiroRecebido>();
    public DbSet<CalibracaoFonte> CalibracoesFonte => Set<CalibracaoFonte>();
    public DbSet<LoteImportacao> LotesImportacao => Set<LoteImportacao>();
    public DbSet<MapeamentoFonte> MapeamentosFonte => Set<MapeamentoFonte>();
    public DbSet<LotePacote> LotesPacote => Set<LotePacote>();
    public DbSet<ParametroActuarial> ParametrosActuariais => Set<ParametroActuarial>();
    public DbSet<ParametroActuarialVersao> ParametrosActuariaisVersoes => Set<ParametroActuarialVersao>();
    public DbSet<LigacaoParametro> LigacoesParametro => Set<LigacaoParametro>();
    public DbSet<MargemErroFonte> MargensErroFonte => Set<MargemErroFonte>();
    public DbSet<CamadaGeografica> CamadasGeograficas => Set<CamadaGeografica>();
    public DbSet<TrabalhoSegundoPlano> Trabalhos => Set<TrabalhoSegundoPlano>();
    public DbSet<AcumuladoPentada> AcumuladosPentada => Set<AcumuladoPentada>();
    public DbSet<ClimatologiaPentada> ClimatologiasPentada => Set<ClimatologiaPentada>();
    public DbSet<SegredoSistema> SegredosSistema => Set<SegredoSistema>();
    public DbSet<Utilizador> Utilizadores => Set<Utilizador>();
    public DbSet<SessaoUtilizador> SessoesUtilizador => Set<SessaoUtilizador>();
    public DbSet<EventoSeguranca> EventosSeguranca => Set<EventoSeguranca>();
    public DbSet<SequenciaReferencia> SequenciasReferencia => Set<SequenciaReferencia>();
    public DbSet<PagamentoIndemnizacao> PagamentosIndemnizacao => Set<PagamentoIndemnizacao>();
    public DbSet<Anexo> Anexos => Set<Anexo>();
    public DbSet<RelatorioMissaoVersao> RelatoriosMissao => Set<RelatorioMissaoVersao>();
    public DbSet<ComplementoMissao> ComplementosMissao => Set<ComplementoMissao>();
    public DbSet<ChaveIdempotencia> ChavesIdempotencia => Set<ChaveIdempotencia>();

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

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>()
                     .Where(e => e.State == EntityState.Modified))
            entry.Entity.UpdatedAt = DateTime.UtcNow;
        // Versão publicada imutável (T2): numa versão gravada só muda Activo e a ligação à raiz.
        foreach (var entry in ChangeTracker.Entries<ProdutoSeguro>().Where(e => e.State == EntityState.Modified))
        {
            var proibidas = Domain.Regras.RegrasVersaoProduto.Proibidas(entry.Properties.Where(p => p.IsModified).Select(p => p.Metadata.Name));
            if (proibidas.Count > 0)
                throw new Domain.Exceptions.DomainException($"{Domain.Regras.RegrasVersaoProduto.Imutavel}: a versão publicada de {entry.Entity.Nome} não muda ({string.Join(", ", proibidas)}). Publique uma nova versão.");
        }
        // Apólice emitida imutável (Anexo A.4): só o ciclo de vida muda; uma alteração regista-se como endosso, que também não muda.
        foreach (var entry in ChangeTracker.Entries<Apolice>().Where(e => e.State == EntityState.Modified))
        {
            var proibidas = Domain.Regras.RegrasApolice.Proibidas(entry.Properties.Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue)).Select(p => p.Metadata.Name));
            if (proibidas.Count > 0)
                throw new Domain.Exceptions.ConflitoException(Domain.Regras.RegrasApolice.Imutavel,
                    $"A apólice {entry.Entity.Numero} já foi emitida e não muda ({string.Join(", ", proibidas)}). Registe um endosso.");
        }
        if (ChangeTracker.Entries<Endosso>().Any(e => e.State == EntityState.Modified))
            throw new Domain.Exceptions.ConflitoException(Domain.Regras.RegrasApolice.Imutavel, "Um endosso registado não muda. Registe outro.");
        // Concorrência optimista da fila: cada gravação muda a versão; quem gravar com a versão antiga perde.
        foreach (var entry in ChangeTracker.Entries<TrabalhoSegundoPlano>().Where(e => e.State == EntityState.Modified))
            entry.Entity.Versao = Guid.NewGuid();

        // A1: referências legíveis dos recursos novos (contador por tipo e ano, sem condições de corrida).
        await ReferenciasLegiveis.AtribuirAsync(this, Contadores, ct);

        var mudados = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(e => e.Entity.GetType()).ToHashSet();
        int r;
        try { r = await base.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: "23505" } pg)
        {
            // Fecho dos dados (D11 b): chave única violada (dois pedidos ao mesmo tempo) → conflito de domínio, nunca 500.
            throw new Domain.Exceptions.ChaveDuplicadaException($"Já existe um registo com a mesma chave ({pg.ConstraintName}).");
        }
        if (versoes is not null)
        {
            if (mudados.Overlaps(TiposMapa)) versoes.Invalidar(IVersoesRecursos.Mapa);
            if (mudados.Overlaps(TiposCatalogos)) versoes.Invalidar(IVersoesRecursos.Catalogos);
        }
        return r;
    }

    private static readonly Type[] TiposMapa =
        [typeof(ObservacaoPrecipitacao), typeof(LocalObservacao), typeof(VersaoConjuntoDados), typeof(FonteDados)];
    private static readonly Type[] TiposCatalogos =
        [typeof(ProdutoSeguro), typeof(FonteDados), typeof(ParametroActuarial), typeof(CamadaGeografica), typeof(EstacaoMeteorologica)];
}