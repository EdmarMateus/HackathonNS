using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ParcelaConfiguration : IEntityTypeConfiguration<Parcela>
{
    public void Configure(EntityTypeBuilder<Parcela> builder)
    {
        builder.ToTable("parcelas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nome).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Cultura).HasConversion<string>().HasMaxLength(30).IsRequired();
        // 4 casas para aceitar m² (1 m² = 0,0001 ha). Alarga a coluna (12,2 → 14,4): nenhum valor existente muda.
        builder.Property(x => x.AreaHectares).HasPrecision(14, 4);
        builder.Property(x => x.AreaUnidade).HasConversion<string>().HasMaxLength(10).HasDefaultValue(UnidadeArea.Ha).HasSentinel((UnidadeArea)0);
        builder.Property(x => x.AreaValorOriginal).HasPrecision(18, 4);
        builder.Property(x => x.GeometriaGeoJson).HasColumnType("text");
        builder.Property(x => x.AreaMedidaHa).HasPrecision(14, 4);
        builder.Property(x => x.Provincia).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Municipio).HasMaxLength(100);
        builder.Property(x => x.ReferenciaCodigo).HasMaxLength(60);
        builder.Property(x => x.ReferenciaNome).HasMaxLength(150);
        builder.Property(x => x.ReferenciaMotivo).HasMaxLength(400);
        builder.Property(x => x.FonteAgua).HasConversion<string>().HasMaxLength(20);
        builder.HasOne<Fazenda>().WithMany().HasForeignKey(x => x.FazendaId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.FazendaId, x.Nome }).IsUnique();
    }
}
