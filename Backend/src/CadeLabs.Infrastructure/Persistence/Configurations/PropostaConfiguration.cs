using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class PropostaConfiguration : IEntityTypeConfiguration<Proposta>
{
    public void Configure(EntityTypeBuilder<Proposta> builder)
    {
        builder.ToTable("propostas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Cultura).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.FonteTipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Campanha).HasMaxLength(12).IsRequired();
        builder.Property(x => x.RegiaoCodigo).HasMaxLength(4);
        builder.Property(x => x.MotivoRecusa).HasMaxLength(1000);
        builder.Property(x => x.CriadaPor).HasMaxLength(200).IsRequired();
        foreach (var p in new[] { nameof(Proposta.Capital), nameof(Proposta.PremioPuro), nameof(Proposta.Margem), nameof(Proposta.Imposto), nameof(Proposta.PremioTotal) })
            builder.Property(p).HasPrecision(14, 2);
        builder.Property(x => x.PremioPassosJson).HasColumnType("text").IsRequired();
        builder.Property(x => x.SnapshotRegrasJson).HasColumnType("text").IsRequired();
        builder.Property(x => x.NormalMm).HasPrecision(10, 4);
        builder.Property(x => x.CelulaCodigo).HasMaxLength(40);
        builder.Property(x => x.ProvinciaRisco).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.CondicoesJson).HasColumnType("text").IsRequired().HasDefaultValue("{}");
        builder.HasIndex(x => x.PeriodoInicio);
        builder.HasOne<Parcela>().WithMany().HasForeignKey(x => x.ParcelaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProdutoSeguro>().WithMany().HasForeignKey(x => x.ProdutoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ParcelaId, x.Campanha });
        builder.Property(x => x.Referencia).HasMaxLength(30);
        builder.HasIndex(x => x.Referencia).IsUnique().HasFilter("\"Referencia\" IS NOT NULL");
        builder.HasIndex(x => new { x.Estado, x.CotadaEm });
    }
}

public class AceitacaoCondicoesConfiguration : IEntityTypeConfiguration<AceitacaoCondicoes>
{
    public void Configure(EntityTypeBuilder<AceitacaoCondicoes> builder)
    {
        builder.ToTable("aceitacoes_condicoes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TextoCondicoes).HasColumnType("text").IsRequired();
        builder.Property(x => x.HashCondicoes).HasMaxLength(64).IsRequired();
        builder.Property(x => x.AceitePor).HasMaxLength(200).IsRequired();
        builder.HasOne<Proposta>().WithMany().HasForeignKey(x => x.PropostaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PropostaId).IsUnique();
    }
}

public class PagamentoPremioConfiguration : IEntityTypeConfiguration<PagamentoPremio>
{
    public void Configure(EntityTypeBuilder<PagamentoPremio> builder)
    {
        builder.ToTable("pagamentos_premio");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Valor).HasPrecision(14, 2);
        builder.Property(x => x.Referencia).HasMaxLength(40).IsRequired();
        builder.Property(x => x.ConfirmadoPor).HasMaxLength(200);
        builder.HasOne<Proposta>().WithMany().HasForeignKey(x => x.PropostaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.Referencia).IsUnique();
        builder.HasIndex(x => x.PropostaId);
        builder.Property(x => x.ReferenciaPagamento).HasMaxLength(9);
        builder.HasIndex(x => x.ReferenciaPagamento).IsUnique().HasFilter("\"ReferenciaPagamento\" IS NOT NULL");
        builder.Property(x => x.Metodo).HasConversion<string>().HasMaxLength(30);
    }
}
