using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class LocalObservacaoConfiguration : IEntityTypeConfiguration<LocalObservacao>
{
    public void Configure(EntityTypeBuilder<LocalObservacao> builder)
    {
        builder.ToTable("locais_observacao");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Codigo).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Regiao).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasIndex(x => x.Regiao);
    }
}
