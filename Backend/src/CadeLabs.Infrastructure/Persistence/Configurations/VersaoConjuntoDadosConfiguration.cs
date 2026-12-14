using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class VersaoConjuntoDadosConfiguration : IEntityTypeConfiguration<VersaoConjuntoDados>
{
    public void Configure(EntityTypeBuilder<VersaoConjuntoDados> builder)
    {
        builder.ToTable("versoes_conjunto_dados");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Versao).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.FonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.FonteDadosId, x.Versao }).IsUnique();
    }
}
