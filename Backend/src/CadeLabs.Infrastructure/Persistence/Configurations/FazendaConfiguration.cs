using CadeLabs.Domain.Entities;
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
        builder.Property(x => x.AreaHectares).HasPrecision(12, 2);
        builder.HasOne<Agricultor>().WithMany().HasForeignKey(x => x.AgricultorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.AgricultorId, x.Nome }).IsUnique();
    }
}
