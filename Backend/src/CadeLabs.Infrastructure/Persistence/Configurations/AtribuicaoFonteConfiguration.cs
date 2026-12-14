using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class AtribuicaoFonteConfiguration : IEntityTypeConfiguration<AtribuicaoFonte>
{
    public void Configure(EntityTypeBuilder<AtribuicaoFonte> builder)
    {
        builder.ToTable("atribuicoes_fonte");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RegiaoClimatica).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Provincia).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Papel).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.FonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.Provincia, x.FonteDadosId, x.Papel }).IsUnique();
        builder.HasOne<MargemErroFonte>().WithMany().HasForeignKey(x => x.MargemErroFonteId).OnDelete(DeleteBehavior.Restrict);
    }
}
