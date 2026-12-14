using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class FaseCoberturaConfiguration : IEntityTypeConfiguration<FaseCobertura>
{
    public void Configure(EntityTypeBuilder<FaseCobertura> builder)
    {
        builder.ToTable("fases_cobertura");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nome).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PesoCapital).HasPrecision(5, 4);
        builder.Property(x => x.Indice).HasConversion<string>().HasMaxLength(20).HasDefaultValue(TipoIndice.AcumuladaMm).HasSentinel((TipoIndice)0);
        builder.Property(x => x.GatilhoMm).HasPrecision(8, 2);
        builder.Property(x => x.SaidaMm).HasPrecision(8, 2);
        builder.HasIndex(x => new { x.ProdutoId, x.Nome }).IsUnique();
    }
}
