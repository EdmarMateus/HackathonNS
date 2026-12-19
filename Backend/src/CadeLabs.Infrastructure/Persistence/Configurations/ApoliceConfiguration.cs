using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ApoliceConfiguration : IEntityTypeConfiguration<Apolice>
{
    public void Configure(EntityTypeBuilder<Apolice> builder)
    {
        builder.ToTable("apolices");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Numero).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.MotivoRecusa).HasMaxLength(1000);
        builder.Property(x => x.Capital).HasPrecision(14, 2);
        builder.Property(x => x.PremioPuro).HasPrecision(14, 2);
        builder.Property(x => x.Margem).HasPrecision(14, 2);
        builder.Property(x => x.Imposto).HasPrecision(14, 2);
        builder.Property(x => x.PremioTotal).HasPrecision(14, 2);
        builder.HasOne<Parcela>().WithMany().HasForeignKey(x => x.ParcelaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProdutoSeguro>().WithMany().HasForeignKey(x => x.ProdutoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<EstacaoMeteorologica>().WithMany().HasForeignKey(x => x.EstacaoId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Cultura).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.FonteTipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.RegiaoCodigo).HasMaxLength(4);
        builder.Property(x => x.LocalizacaoAproximada).HasDefaultValue(false);
        builder.HasOne<ParcelaCultura>().WithMany().HasForeignKey(x => x.ParcelaCulturaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.Numero).IsUnique();
        builder.Property(x => x.Referencia).HasMaxLength(30);
        builder.HasIndex(x => x.Referencia).IsUnique().HasFilter("\"Referencia\" IS NOT NULL");
        builder.HasIndex(x => new { x.Estado, x.DataSementeira });
        builder.Property(x => x.SnapshotRegrasJson).HasColumnType("text").IsRequired().HasDefaultValue("{}");
        builder.Property(x => x.NormalMm).HasPrecision(10, 4);
        builder.Property(x => x.CelulaCodigo).HasMaxLength(40);
        builder.Property(x => x.ProvinciaRisco).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.CondicoesJson).HasColumnType("text").IsRequired().HasDefaultValue("{}");
        builder.HasIndex(x => x.PeriodoInicio);
        builder.HasOne<Proposta>().WithMany().HasForeignKey(x => x.PropostaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PropostaId).IsUnique().HasFilter("\"PropostaId\" IS NOT NULL");
    }
}
