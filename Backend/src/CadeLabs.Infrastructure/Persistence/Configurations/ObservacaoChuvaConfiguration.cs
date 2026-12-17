using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ObservacaoChuvaConfiguration : IEntityTypeConfiguration<ObservacaoChuva>
{
    public void Configure(EntityTypeBuilder<ObservacaoChuva> builder)
    {
        builder.ToTable("observacoes_chuva");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Milimetros).HasPrecision(8, 2);
        builder.Property(x => x.Fonte).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.IdExterno).HasMaxLength(100);
        // Idempotência por identificador externo (fecho dos dados, D8): único por fonte quando existe.
        builder.HasIndex(x => new { x.Fonte, x.IdExterno }).IsUnique().HasFilter("\"IdExterno\" IS NOT NULL");
        builder.HasOne<EstacaoMeteorologica>().WithMany().HasForeignKey(x => x.EstacaoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.EstacaoId, x.Data }).IsUnique();
    }
}
