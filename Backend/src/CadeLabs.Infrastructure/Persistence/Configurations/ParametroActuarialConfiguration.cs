using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ParametroActuarialConfiguration : IEntityTypeConfiguration<ParametroActuarial>
{
    public void Configure(EntityTypeBuilder<ParametroActuarial> builder)
    {
        builder.ToTable("parametros_actuariais");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Codigo).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Descricao).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Valor).HasPrecision(18, 6);
        builder.Property(x => x.Unidade).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Escopo).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.EscopoId).HasMaxLength(80);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Origem).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Justificacao).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.AprovadoPor).HasMaxLength(150);
        builder.Property(x => x.ReferenciaDocumento).HasMaxLength(300);
        builder.Property(x => x.Incerteza).HasPrecision(18, 6);
        builder.Property(x => x.Metodo).HasMaxLength(1000);
        builder.HasIndex(x => x.Codigo).IsUnique();
    }
}
