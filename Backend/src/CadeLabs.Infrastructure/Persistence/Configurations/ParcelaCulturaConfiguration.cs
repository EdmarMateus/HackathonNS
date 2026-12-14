using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ParcelaCulturaConfiguration : IEntityTypeConfiguration<ParcelaCultura>
{
    public void Configure(EntityTypeBuilder<ParcelaCultura> builder)
    {
        builder.ToTable("parcela_culturas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Cultura).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Campanha).HasMaxLength(9).IsRequired();
        builder.Property(x => x.PercentagemArea).HasPrecision(5, 2);
        builder.HasOne<Parcela>().WithMany().HasForeignKey(x => x.ParcelaId).OnDelete(DeleteBehavior.Restrict);
        // A mesma cultura não se repete na mesma parcela e campanha.
        builder.HasIndex(x => new { x.ParcelaId, x.Campanha, x.Cultura }).IsUnique();
    }
}
