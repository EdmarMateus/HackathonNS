using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ParcelaConfiguration : IEntityTypeConfiguration<Parcela>
{
    public void Configure(EntityTypeBuilder<Parcela> builder)
    {
        builder.ToTable("parcelas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nome).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Cultura).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.AreaHectares).HasPrecision(12, 2);
        builder.HasOne<Fazenda>().WithMany().HasForeignKey(x => x.FazendaId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.FazendaId, x.Nome }).IsUnique();
    }
}
