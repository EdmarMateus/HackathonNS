using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class MargemErroFonteConfiguration : IEntityTypeConfiguration<MargemErroFonte>
{
    public void Configure(EntityTypeBuilder<MargemErroFonte> builder)
    {
        builder.ToTable("margens_erro_fonte");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Regiao).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Granularidade).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Referencia).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ViesMedioMm).HasPrecision(12, 4);
        builder.Property(x => x.EamMm).HasPrecision(12, 4);
        builder.Property(x => x.RmseMm).HasPrecision(12, 4);
        builder.Property(x => x.Correlacao).HasPrecision(6, 4);
        builder.Property(x => x.CompletudePct).HasPrecision(6, 2);
        builder.Property(x => x.Metodo).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.CalculadoPor).HasMaxLength(150).IsRequired();
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.FonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.ReferenciaFonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.FonteDadosId, x.Regiao, x.PeriodoReferenciaInicio, x.PeriodoReferenciaFim });
    }
}
