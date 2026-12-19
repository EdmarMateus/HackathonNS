using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class AgricultorConfiguration : IEntityTypeConfiguration<Agricultor>
{
    public void Configure(EntityTypeBuilder<Agricultor> builder)
    {
        builder.ToTable("agricultores");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nome).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Nif).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Telefone).HasMaxLength(30);
        builder.Property(x => x.ContaTipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ContaNumero).HasMaxLength(34);
        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => x.Nif).IsUnique();
    }
}