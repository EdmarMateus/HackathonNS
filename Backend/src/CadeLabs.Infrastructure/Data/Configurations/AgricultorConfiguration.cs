using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class AgricultorConfiguration : IEntityTypeConfiguration<Agricultor>
{
    public void Configure(EntityTypeBuilder<Agricultor> builder)
    {
        builder.ToTable("agricultores");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Telefone).HasColumnName("telefone").HasMaxLength(32).IsRequired();
        builder.Property(x => x.Email).HasColumnName("email").HasMaxLength(254);
        builder.Property(x => x.CriadoEm).HasColumnName("criado_em").HasColumnType("timestamp with time zone");
        builder.HasIndex(x => new { x.CriadoEm, x.Id }).HasDatabaseName("ix_agricultores_criado_em_id");
    }
}
