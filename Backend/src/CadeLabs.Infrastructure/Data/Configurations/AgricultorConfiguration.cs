using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class AgricultorConfiguration : IEntityTypeConfiguration<Agricultor>
{
    public void Configure(EntityTypeBuilder<Agricultor> builder)
    {
        builder.ToTable("farmers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.NomeCompleto).HasColumnName("full_name").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Telefone).HasColumnName("phone_number").HasMaxLength(32).IsRequired();
        builder.Property(x => x.Email).HasColumnName("email").HasMaxLength(254);
        builder.Property(x => x.CriadoEm).HasColumnName("created_at").HasColumnType("timestamp with time zone");
        builder.HasIndex(x => new { x.CriadoEm, x.Id }).HasDatabaseName("IX_farmers_created_at_id");
    }
}
