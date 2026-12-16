using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ZonaGeograficaConfiguration : IEntityTypeConfiguration<ZonaGeografica>
{
    public void Configure(EntityTypeBuilder<ZonaGeografica> builder)
    {
        builder.ToTable("zonas_geograficas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Codigo).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Nome).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Nivel).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Provincia).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.CentroideOrigem).HasMaxLength(200).IsRequired();
        builder.Property(x => x.GeometriaGeoJson).HasColumnType("text");
        builder.Property(x => x.FonteLimites).HasMaxLength(200);
        builder.Property(x => x.Licenca).HasMaxLength(100);
        builder.HasIndex(x => x.Codigo).IsUnique();
    }
}
