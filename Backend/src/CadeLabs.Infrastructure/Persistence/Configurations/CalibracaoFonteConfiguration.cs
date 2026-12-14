using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class CalibracaoFonteConfiguration : IEntityTypeConfiguration<CalibracaoFonte>
{
    public void Configure(EntityTypeBuilder<CalibracaoFonte> builder)
    {
        builder.ToTable("calibracoes_fonte");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Regiao).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Metodo).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ParametrosJson).HasColumnType("text").IsRequired();
        builder.Property(x => x.Versao).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Justificacao).HasMaxLength(1000);
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.FonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.FonteDadosId, x.Regiao, x.Versao }).IsUnique();
    }
}
