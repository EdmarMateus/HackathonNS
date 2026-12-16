using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ProdutoSeguroConfiguration : IEntityTypeConfiguration<ProdutoSeguro>
{
    public void Configure(EntityTypeBuilder<ProdutoSeguro> builder)
    {
        builder.ToTable("produtos_seguro");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nome).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Cultura).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.TaxaPremio).HasPrecision(9, 6);
        builder.Property(x => x.MargemPercentual).HasPrecision(9, 6);
        builder.Property(x => x.ImpostoPercentual).HasPrecision(9, 6);
        builder.Property(x => x.CapitalPorHectare).HasPrecision(14, 2);
        builder.HasMany(x => x.Fases).WithOne().HasForeignKey(f => f.ProdutoId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Property(x => x.Versao).HasDefaultValue(1);
        builder.Property(x => x.MotivoAlteracao).HasMaxLength(500);
        builder.Property(x => x.CriadoPor).HasMaxLength(150);
        builder.Property(x => x.Risco).HasConversion<string>().HasMaxLength(20).HasDefaultValue(RiscoCoberto.Seca).HasSentinel((RiscoCoberto)0).IsRequired();
        builder.Property(x => x.Campanha).HasMaxLength(9).HasDefaultValue("").IsRequired();
        builder.Property(x => x.MinimoCoberturaDadosPercentual).HasPrecision(5, 4).HasDefaultValue(0.80m);
        // Sentinela -1: o valor 0 é válido (tudo precisa de autorização) e tem de ser gravado, não trocado pelo default.
        builder.Property(x => x.LimiteAutorizacaoAutomatica).HasPrecision(14, 2).HasDefaultValue(1_000_000m).HasSentinel(-1m);
        builder.Ignore(x => x.RaizId);
        builder.HasIndex(x => x.Nome).IsUnique();
        builder.HasIndex(x => new { x.ProdutoRaizId, x.Versao }).IsUnique();
        // "" = todas as regiões (produto nacional); "R5" = só a região Sudoeste.
        builder.Property(x => x.RegiaoCodigo).HasMaxLength(4).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.RaioMaximoEstacaoKm).HasPrecision(6, 2).HasDefaultValue(30m).HasSentinel(-1m);
        // Só uma versão activa por cultura E região (substitui o índice antigo só por cultura; com RegiaoCodigo = '' é o mesmo).
        builder.HasIndex(x => new { x.Cultura, x.RegiaoCodigo }, "ux_produtos_seguro_cultura_regiao_activo").IsUnique().HasFilter("\"Activo\" = TRUE");
        builder.HasIndex(x => x.Cultura);
    }
}
