using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ParametroActuarialConfiguration : IEntityTypeConfiguration<ParametroActuarial>
{
    public void Configure(EntityTypeBuilder<ParametroActuarial> builder)
    {
        builder.ToTable("parametros_actuariais");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Codigo).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Descricao).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Valor).HasPrecision(18, 6);
        builder.Property(x => x.Unidade).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Escopo).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.EscopoId).HasMaxLength(80);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Origem).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Justificacao).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.AprovadoPor).HasMaxLength(150);
        builder.Property(x => x.ReferenciaDocumento).HasMaxLength(300);
        builder.Property(x => x.Incerteza).HasPrecision(18, 6);
        builder.Property(x => x.Metodo).HasMaxLength(1000);
        builder.Property(x => x.OrigemTipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.IncertezaMin).HasPrecision(18, 6);
        builder.Property(x => x.IncertezaMax).HasPrecision(18, 6);
        builder.Property(x => x.ValorMin).HasPrecision(18, 6);
        builder.Property(x => x.ValorMax).HasPrecision(18, 6);
        builder.HasIndex(x => x.Codigo).IsUnique();
    }
}

public class ParametroActuarialVersaoConfiguration : IEntityTypeConfiguration<ParametroActuarialVersao>
{
    public void Configure(EntityTypeBuilder<ParametroActuarialVersao> builder)
    {
        builder.ToTable("parametros_actuariais_versoes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Codigo).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Valor).HasPrecision(18, 6);
        builder.Property(x => x.Unidade).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.OrigemTipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Origem).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Justificacao).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Metodo).HasMaxLength(1000);
        builder.Property(x => x.IncertezaMin).HasPrecision(18, 6);
        builder.Property(x => x.IncertezaMax).HasPrecision(18, 6);
        builder.Property(x => x.AprovadoPor).HasMaxLength(150);
        builder.Property(x => x.ReferenciaDocumento).HasMaxLength(300);
        builder.Property(x => x.Motivo).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.CriadaPor).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => new { x.Codigo, x.Versao }).IsUnique();
        builder.HasOne<ParametroActuarial>().WithMany().HasForeignKey(x => x.ParametroActuarialId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LigacaoParametroConfiguration : IEntityTypeConfiguration<LigacaoParametro>
{
    public void Configure(EntityTypeBuilder<LigacaoParametro> builder)
    {
        builder.ToTable("ligacoes_parametro");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EntidadeTipo).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ParametroCodigo).HasMaxLength(80).IsRequired();
        builder.Property(x => x.EstadoNaAltura).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.MotivoNaoOficial).HasMaxLength(1000);
        builder.HasIndex(x => new { x.EntidadeTipo, x.EntidadeId, x.ParametroCodigo }).IsUnique();
        builder.HasIndex(x => new { x.ParametroCodigo, x.VersaoParametro });
    }
}
