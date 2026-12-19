using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class RiscoLocalizacaoConfiguration : IEntityTypeConfiguration<RiscoLocalizacao>
{
    public void Configure(EntityTypeBuilder<RiscoLocalizacao> builder)
    {
        builder.ToTable("riscos_localizacao");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReferenciaCodigo).HasMaxLength(60).IsRequired();
        builder.Property(x => x.ReferenciaNome).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ReferenciaTipo).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Provincia).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Cultura).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Periodo).HasMaxLength(12).IsRequired();
        builder.Property(x => x.VersaoParametros).HasMaxLength(40).IsRequired();
        builder.Property(x => x.VersaoDados).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.PerdaEsperada).HasPrecision(9, 6);
        builder.Property(x => x.DesvioPadrao).HasPrecision(9, 6);
        builder.Property(x => x.Frequencia).HasPrecision(9, 6);
        builder.Property(x => x.NormalMm).HasPrecision(10, 4);
        builder.Property(x => x.TaxaComercialPct).HasPrecision(9, 4);
        builder.Property(x => x.ResultadoJson).HasColumnType("text").IsRequired();
        builder.HasIndex(x => new { x.ReferenciaCodigo, x.Cultura, x.Periodo, x.VersaoParametros, x.VersaoDados }).IsUnique();
    }
}

public class EndossoConfiguration : IEntityTypeConfiguration<Endosso>
{
    public void Configure(EntityTypeBuilder<Endosso> builder)
    {
        builder.ToTable("endossos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Motivo).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.AlteracoesJson).HasColumnType("text").IsRequired();
        builder.Property(x => x.RegistadoPor).HasMaxLength(200).IsRequired();
        builder.HasOne<Apolice>().WithMany().HasForeignKey(x => x.ApoliceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ApoliceId, x.Numero }).IsUnique();
    }
}
