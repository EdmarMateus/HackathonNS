using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class ObservacaoClimaticaConfiguration : IEntityTypeConfiguration<ObservacaoClimatica>
{
    public void Configure(EntityTypeBuilder<ObservacaoClimatica> builder)
    {
        builder.ToTable("observacoes_climaticas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ParcelaId).HasColumnName("parcela_id");
        builder.Property(x => x.Fonte).HasColumnName("fonte").HasMaxLength(120).IsRequired();
        builder.Property(x => x.VersaoDataset).HasColumnName("versao_dataset").HasMaxLength(120).IsRequired();
        builder.Property(x => x.Indicador).HasColumnName("indicador").HasMaxLength(80).IsRequired();
        builder.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(10, 7);
        builder.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(10, 7);
        builder.Property(x => x.InicioPeriodo).HasColumnName("inicio_periodo").HasColumnType("timestamp with time zone");
        builder.Property(x => x.FimPeriodo).HasColumnName("fim_periodo").HasColumnType("timestamp with time zone");
        builder.Property(x => x.Valor).HasColumnName("valor").HasPrecision(14, 4);
        builder.Property(x => x.Unidade).HasColumnName("unidade").HasMaxLength(32).IsRequired();
        builder.Property(x => x.EstadoFinalizacao).HasColumnName("estado_finalizacao").HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.ValorOriginal).HasColumnName("valor_original").HasPrecision(18, 8);
        builder.Property(x => x.UnidadeOriginal).HasColumnName("unidade_original").HasMaxLength(32).IsRequired();
        builder.Property(x => x.Checksum).HasColumnName("checksum").HasMaxLength(128).IsRequired();
        builder.Property(x => x.Qualidade).HasColumnName("qualidade").HasMaxLength(32).IsRequired();
        builder.Property(x => x.ReferenciaOrigem).HasColumnName("referencia_origem").HasMaxLength(500);
        builder.Property(x => x.RecebidaEm).HasColumnName("recebida_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Parcela>().WithMany().HasForeignKey(x => x.ParcelaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.Fonte, x.ParcelaId, x.InicioPeriodo }).IsUnique()
            .AreNullsDistinct(false)
            .HasDatabaseName("ux_observacoes_fonte_parcela_inicio");
        builder.HasIndex(x => new { x.ParcelaId, x.InicioPeriodo, x.FimPeriodo })
            .HasDatabaseName("ix_observacoes_parcela_periodo");
        builder.ToTable(t => t.HasCheckConstraint("ck_observacoes_periodo", "inicio_periodo < fim_periodo"));
    }
}
