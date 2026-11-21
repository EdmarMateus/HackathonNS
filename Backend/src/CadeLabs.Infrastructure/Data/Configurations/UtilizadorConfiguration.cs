using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class UtilizadorConfiguration : IEntityTypeConfiguration<Utilizador>
{
    public void Configure(EntityTypeBuilder<Utilizador> builder)
    {
        builder.ToTable("utilizadores");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.AgricultorId).HasColumnName("agricultor_id");
        builder.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
        builder.Property(x => x.HashSenha).HasColumnName("hash_senha").HasMaxLength(512).IsRequired();
        builder.Property(x => x.Perfil).HasColumnName("perfil").HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.Activo).HasColumnName("activo");
        builder.Property(x => x.CriadoEm).HasColumnName("criado_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Agricultor>().WithMany().HasForeignKey(x => x.AgricultorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.Email).IsUnique().HasDatabaseName("ux_utilizadores_email");
        builder.HasIndex(x => x.AgricultorId).IsUnique().HasDatabaseName("ux_utilizadores_agricultor_id");
    }
}
