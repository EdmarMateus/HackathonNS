using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class UtilizadorConfiguration : IEntityTypeConfiguration<Utilizador>
{
    public void Configure(EntityTypeBuilder<Utilizador> builder)
    {
        builder.ToTable("utilizadores");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).HasMaxLength(150).IsRequired();
        builder.Property(x => x.NomeCompleto).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Perfil).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
        builder.HasIndex(x => x.Email).IsUnique();
        // Um agricultor tem no máximo uma conta de Cliente.
        builder.HasIndex(x => x.AgricultorId).IsUnique();
        builder.HasOne<Agricultor>().WithMany().HasForeignKey(x => x.AgricultorId).OnDelete(DeleteBehavior.Restrict);
    }
}
