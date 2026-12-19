using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class SequenciaReferenciaConfiguration : IEntityTypeConfiguration<SequenciaReferencia>
{
    public void Configure(EntityTypeBuilder<SequenciaReferencia> builder)
    {
        builder.ToTable("sequencias_referencia");
        builder.HasKey(x => new { x.Tipo, x.Ano });
        builder.Property(x => x.Tipo).HasMaxLength(40);
    }
}

public class PagamentoIndemnizacaoConfiguration : IEntityTypeConfiguration<PagamentoIndemnizacao>
{
    public void Configure(EntityTypeBuilder<PagamentoIndemnizacao> builder)
    {
        builder.ToTable("pagamentos_indemnizacao");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Referencia).HasMaxLength(30);
        builder.HasIndex(x => x.Referencia).IsUnique().HasFilter("\"Referencia\" IS NOT NULL");
        builder.Property(x => x.Valor).HasPrecision(18, 2);
        builder.Property(x => x.ValorObservado).HasPrecision(18, 2);
        builder.Property(x => x.Limite).HasPrecision(18, 2);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.RegraAplicada).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContaDestino).HasMaxLength(60);
        foreach (var p in new[] { nameof(PagamentoIndemnizacao.CriadoPor), nameof(PagamentoIndemnizacao.DecididoPor),
                     nameof(PagamentoIndemnizacao.AutorizadoPor), nameof(PagamentoIndemnizacao.RejeitadoPor) })
            builder.Property(p).HasMaxLength(150);
        foreach (var p in new[] { nameof(PagamentoIndemnizacao.CriadoPorSub), nameof(PagamentoIndemnizacao.DecididoPorSub),
                     nameof(PagamentoIndemnizacao.AutorizadoPorSub) })
            builder.Property(p).HasMaxLength(200);
        builder.Property(x => x.MotivoRejeicao).HasMaxLength(500);
        builder.Property(x => x.MotivoExcepcao).HasMaxLength(500);
        builder.HasOne<EventoSinistro>().WithMany().HasForeignKey(x => x.EventoSinistroId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Apolice>().WithMany().HasForeignKey(x => x.ApoliceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.EventoSinistroId).IsUnique();
        builder.HasIndex(x => new { x.Estado, x.CreatedAt });
    }
}

public class AnexoConfiguration : IEntityTypeConfiguration<Anexo>
{
    public void Configure(EntityTypeBuilder<Anexo> builder)
    {
        builder.ToTable("anexos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Dono).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.NomeFicheiro).HasMaxLength(200).IsRequired();
        builder.Property(x => x.TipoConteudo).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Conteudo).IsRequired();
        builder.Property(x => x.Legenda).HasMaxLength(300);
        builder.Property(x => x.CarregadoPor).HasMaxLength(150).IsRequired();
        builder.Property(x => x.CarregadoPorSub).HasMaxLength(200);
        builder.HasIndex(x => new { x.Dono, x.DonoId });
        builder.HasIndex(x => new { x.Dono, x.DonoId, x.Sha256 }).IsUnique();
    }
}

public class RelatorioMissaoVersaoConfiguration : IEntityTypeConfiguration<RelatorioMissaoVersao>
{
    public void Configure(EntityTypeBuilder<RelatorioMissaoVersao> builder)
    {
        builder.ToTable("relatorios_missao");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FaseCultura).HasMaxLength(100);
        builder.Property(x => x.ExtensaoDanosPct).HasPrecision(5, 2);
        builder.Property(x => x.CausaProvavel).HasMaxLength(500);
        builder.Property(x => x.Observacoes).HasMaxLength(8000);
        builder.Property(x => x.Recomendacao).HasMaxLength(2000);
        builder.Property(x => x.EnviadoPor).HasMaxLength(150);
        builder.HasOne<Missao>().WithMany().HasForeignKey(x => x.MissaoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.MissaoId, x.Versao }).IsUnique();
    }
}

public class ComplementoMissaoConfiguration : IEntityTypeConfiguration<ComplementoMissao>
{
    public void Configure(EntityTypeBuilder<ComplementoMissao> builder)
    {
        builder.ToTable("complementos_missao");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Texto).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.RevistoPor).HasMaxLength(150).IsRequired();
        builder.HasOne<Missao>().WithMany().HasForeignKey(x => x.MissaoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.MissaoId, x.RevistoEm });
    }
}

public class ChaveIdempotenciaConfiguration : IEntityTypeConfiguration<ChaveIdempotencia>
{
    public void Configure(EntityTypeBuilder<ChaveIdempotencia> builder)
    {
        builder.ToTable("chaves_idempotencia");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Ambito).HasMaxLength(400).IsRequired();
        builder.Property(x => x.Chave).HasMaxLength(200).IsRequired();
        builder.Property(x => x.HashCorpo).HasMaxLength(64).IsRequired();
        builder.Property(x => x.TipoConteudo).HasMaxLength(100);
        builder.Property(x => x.ActorSub).HasMaxLength(200);
        builder.HasIndex(x => new { x.Ambito, x.Chave }).IsUnique();
        builder.HasIndex(x => x.ExpiraEm);
    }
}
