using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class AvaliacaoFaseConfiguration : IEntityTypeConfiguration<AvaliacaoFase>
{
    public void Configure(EntityTypeBuilder<AvaliacaoFase> builder)
    {
        builder.ToTable("avaliacoes_fase");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AcumuladoMm).HasPrecision(8, 2);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.Severidade).HasPrecision(5, 4);
        builder.Property(x => x.ValorCalculado).HasPrecision(14, 2);
        builder.Property(x => x.Explicacao).HasColumnType("text").IsRequired();
        builder.Property(x => x.PassosJson).HasColumnType("text").IsRequired();
        builder.HasOne<Apolice>().WithMany().HasForeignKey(x => x.ApoliceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FaseCobertura>().WithMany().HasForeignKey(x => x.FaseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ApoliceId, x.FaseId }).IsUnique();
    }
}
