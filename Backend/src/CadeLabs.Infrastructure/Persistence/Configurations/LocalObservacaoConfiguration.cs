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
        builder.Property(x => x.Provincia).HasConversion<string>().HasMaxLength(30);
        // Os locais que já existem (seed e ingestões anteriores) ficam validados.
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.MotivoEstado).HasMaxLength(500);
        builder.Property(x => x.Virtual).HasDefaultValue(false);
        builder.HasOne<LocalObservacao>().WithMany().HasForeignKey(x => x.FundidaEmId).OnDelete(DeleteBehavior.Restrict); // linhas antigas: "Validado" (na migração)
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasIndex(x => x.Regiao);
    }
}
