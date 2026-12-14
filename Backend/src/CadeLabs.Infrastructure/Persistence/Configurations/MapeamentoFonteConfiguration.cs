using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class MapeamentoFonteConfiguration : IEntityTypeConfiguration<MapeamentoFonte>
{
    public void Configure(EntityTypeBuilder<MapeamentoFonte> builder)
    {
        builder.ToTable("mapeamentos_fonte");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Formato).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ConfigJson).HasColumnType("text").IsRequired();
        builder.Property(x => x.CriadoPor).HasMaxLength(150).IsRequired();
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.FonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.FonteDadosId, x.Versao }).IsUnique();
    }
}
