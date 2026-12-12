using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class IndemnizacaoConfiguration : IEntityTypeConfiguration<Indemnizacao>
{
    public void Configure(EntityTypeBuilder<Indemnizacao> builder)
    {
        builder.ToTable("indemnizacoes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ValorCalculado).HasPrecision(14, 2);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Explicacao).HasColumnType("text").IsRequired();
        builder.HasOne<Apolice>().WithMany().HasForeignKey(x => x.ApoliceId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.AutorizadoPor).HasMaxLength(150);
        builder.HasIndex(x => x.ApoliceId);
    }
}
