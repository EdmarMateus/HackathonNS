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
        builder.Property(x => x.Provincia).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Municipio).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Localizacao).HasMaxLength(300);
        builder.Property(x => x.AreaHectares).HasPrecision(12, 2);
        builder.HasOne<Agricultor>().WithMany().HasForeignKey(x => x.AgricultorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.AgricultorId, x.Nome }).IsUnique();
    }
}
