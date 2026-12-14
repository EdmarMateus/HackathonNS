using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class SegredoSistemaConfiguration : IEntityTypeConfiguration<SegredoSistema>
{
    public void Configure(EntityTypeBuilder<SegredoSistema> builder)
    {
        builder.ToTable("segredos_sistema");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nome).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Valor).HasMaxLength(500).IsRequired();
        builder.HasIndex(x => x.Nome).IsUnique();
    }
}
