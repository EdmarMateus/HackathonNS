using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class CamadaGeograficaConfiguration : IEntityTypeConfiguration<CamadaGeografica>
{
    public void Configure(EntityTypeBuilder<CamadaGeografica> builder)
    {
        builder.ToTable("camadas_geograficas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nome).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Origem).HasMaxLength(100).IsRequired();
        builder.Property(x => x.HashSha256).HasMaxLength(64).IsRequired();
        builder.Property(x => x.GeoJson).HasColumnType("text").IsRequired();
        builder.Property(x => x.RecebidoPor).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => x.HashSha256).IsUnique();
    }
}
