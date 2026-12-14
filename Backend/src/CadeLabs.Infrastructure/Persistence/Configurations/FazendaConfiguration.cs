using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class FazendaConfiguration : IEntityTypeConfiguration<Fazenda>
{
    public void Configure(EntityTypeBuilder<Fazenda> builder)
    {
        builder.ToTable("fazendas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nome).HasMaxLength(150).IsRequired();
        builder.OwnsOne(f => f.Localizacao, l =>
        {
            l.Property(x => x.Provincia).HasColumnName("Provincia").HasConversion<string>().HasMaxLength(30).IsRequired();
            l.Property(x => x.Municipio).HasColumnName("Municipio").HasMaxLength(100).IsRequired();
            l.Property(x => x.Comuna).HasColumnName("Comuna").HasMaxLength(100);
            l.Property(x => x.Referencia).HasColumnName("Referencia").HasMaxLength(300);
            l.Property(x => x.Latitude).HasColumnName("Latitude");
            l.Property(x => x.Longitude).HasColumnName("Longitude");
            l.Property(x => x.PrecisaoMetros).HasColumnName("PrecisaoMetros");
            l.Property(x => x.Origem).HasColumnName("OrigemCoordenadas").HasConversion<string>().HasMaxLength(20);
        });
        // 4 casas para aceitar m² (1 m² = 0,0001 ha). Alarga a coluna (12,2 → 14,4): nenhum valor existente muda.
        builder.Property(x => x.AreaHectares).HasPrecision(14, 4);
        builder.Property(x => x.AreaUnidade).HasConversion<string>().HasMaxLength(10).HasDefaultValue(UnidadeArea.Ha).HasSentinel((UnidadeArea)0);
        builder.Property(x => x.AreaValorOriginal).HasPrecision(18, 4);
        builder.HasOne<Agricultor>().WithMany().HasForeignKey(x => x.AgricultorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.AgricultorId, x.Nome }).IsUnique();
    }
}
