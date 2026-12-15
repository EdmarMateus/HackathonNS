using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class SessaoUtilizadorConfiguration : IEntityTypeConfiguration<SessaoUtilizador>
{
    public void Configure(EntityTypeBuilder<SessaoUtilizador> builder)
    {
        builder.ToTable("sessoes_utilizador");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.HashRefresh).HasMaxLength(64).IsRequired();
        builder.Property(x => x.MotivoRevogacao).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Ip).HasMaxLength(64);
        builder.Property(x => x.UserAgent).HasMaxLength(300);
        builder.HasIndex(x => x.HashRefresh).IsUnique();
        builder.HasIndex(x => x.FamiliaId);
        builder.HasIndex(x => x.UtilizadorId);
        builder.HasOne<Utilizador>().WithMany().HasForeignKey(x => x.UtilizadorId).OnDelete(DeleteBehavior.Cascade);
    }
}
