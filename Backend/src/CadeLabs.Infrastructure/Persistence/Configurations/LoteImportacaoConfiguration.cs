using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class LoteImportacaoConfiguration : IEntityTypeConfiguration<LoteImportacao>
{
    public void Configure(EntityTypeBuilder<LoteImportacao> builder)
    {
        builder.ToTable("lotes_importacao");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.NomeFicheiro).HasMaxLength(200).IsRequired();
        builder.Property(x => x.HashSha256).HasMaxLength(64).IsRequired();
        builder.Property(x => x.RecebidoPor).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.RelatorioJson).HasColumnType("text");
        builder.Property(x => x.ArmazenamentoRef).HasMaxLength(200).IsRequired();
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.FonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MapeamentoFonte>().WithMany().HasForeignKey(x => x.MapeamentoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.FonteDadosId, x.HashSha256 }).IsUnique();
        // Importação por ficheiro (F2): formulário do painel.
        builder.Property(x => x.Provincia).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Municipio).HasMaxLength(120);
        builder.Property(x => x.CodigoLocal).HasMaxLength(80);
    }
}
