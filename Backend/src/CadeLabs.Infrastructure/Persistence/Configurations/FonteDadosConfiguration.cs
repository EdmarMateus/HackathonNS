using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class FonteDadosConfiguration : IEntityTypeConfiguration<FonteDados>
{
    public void Configure(EntityTypeBuilder<FonteDados> builder)
    {
        builder.ToTable("fontes_dados");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Codigo).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Nome).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Papel).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ResolucaoTemporal).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Licenca).HasMaxLength(300);
        builder.Property(x => x.CustoNota).HasMaxLength(500);
        builder.Property(x => x.Justificacao).HasMaxLength(1000);
        // Valor por omissão para as linhas que já existem: todas as fontes reais entram por ficheiro no contrato.
        builder.Property(x => x.TipoAdapter).HasMaxLength(60).IsRequired().HasDefaultValue("ImportadorFicheiro");
        builder.Property(x => x.ConfigJson).HasColumnType("text");
        builder.HasIndex(x => x.Codigo).IsUnique();
    }
}
