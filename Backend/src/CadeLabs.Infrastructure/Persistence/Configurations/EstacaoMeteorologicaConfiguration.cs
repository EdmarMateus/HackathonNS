using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class EstacaoMeteorologicaConfiguration : IEntityTypeConfiguration<EstacaoMeteorologica>
{
    public void Configure(EntityTypeBuilder<EstacaoMeteorologica> builder)
    {
        builder.ToTable("estacoes_meteorologicas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nome).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Provincia).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Fonte).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Codigo).HasMaxLength(60);
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20).HasDefaultValue(TipoFonteChuva.Estacao).HasSentinel((TipoFonteChuva)0);
        builder.Property(x => x.Demo).HasDefaultValue(false);
        builder.HasIndex(x => x.Nome).IsUnique();
        builder.HasIndex(x => x.Codigo).IsUnique().HasFilter("\"Codigo\" IS NOT NULL");
        builder.HasIndex(x => x.Tipo);
        builder.HasIndex(x => x.Provincia);
    }
}
