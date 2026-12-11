using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ProdutoSeguroConfiguration : IEntityTypeConfiguration<ProdutoSeguro>
{
    public void Configure(EntityTypeBuilder<ProdutoSeguro> builder)
    {
        builder.ToTable("produtos_seguro");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nome).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Cultura).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.TaxaPremio).HasPrecision(9, 6);
        builder.Property(x => x.MargemPercentual).HasPrecision(9, 6);
        builder.Property(x => x.ImpostoPercentual).HasPrecision(9, 6);
        builder.Property(x => x.CapitalPorHectare).HasPrecision(14, 2);
        builder.HasMany(x => x.Fases).WithOne().HasForeignKey(f => f.ProdutoId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => x.Nome).IsUnique();
        builder.HasIndex(x => x.Cultura);
    }
}
