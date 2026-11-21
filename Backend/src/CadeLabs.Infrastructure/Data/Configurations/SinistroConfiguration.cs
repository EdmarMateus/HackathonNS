using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class SinistroConfiguration : IEntityTypeConfiguration<Sinistro>
{
    public void Configure(EntityTypeBuilder<Sinistro> builder)
    {
        builder.ToTable("sinistros");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ApoliceId).HasColumnName("apolice_id");
        builder.Property(x => x.TipoRisco).HasColumnName("tipo_risco").HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Estado).HasColumnName("estado").HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.NivelSeveridade).HasColumnName("nivel_severidade").HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.InicioPeriodo).HasColumnName("inicio_periodo").HasColumnType("timestamp with time zone");
        builder.Property(x => x.FimPeriodo).HasColumnName("fim_periodo").HasColumnType("timestamp with time zone");
        builder.Property(x => x.ChaveIdempotencia).HasColumnName("chave_idempotencia").HasMaxLength(160).IsRequired();
        builder.Property(x => x.AcumuladoMm).HasColumnName("acumulado_mm").HasPrecision(14, 4);
        builder.Property(x => x.Motivo).HasColumnName("motivo").HasMaxLength(2000).IsRequired();
        builder.Property(x => x.EvidenciaJson).HasColumnName("evidencia_json").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.VersaoRegras).HasColumnName("versao_regras");
        builder.Property(x => x.ValorIndemnizacaoAoa).HasColumnName("valor_indemnizacao_aoa").HasPrecision(18, 2);
        builder.Property(x => x.RegistadoEm).HasColumnName("registado_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Apolice>().WithMany().HasForeignKey(x => x.ApoliceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.ChaveIdempotencia).IsUnique().HasDatabaseName("ux_sinistros_chave_idempotencia");
        builder.HasIndex(x => new { x.ApoliceId, x.TipoRisco, x.InicioPeriodo, x.FimPeriodo }).IsUnique()
            .HasDatabaseName("ux_sinistros_apolice_risco_janela");
        builder.ToTable(t => t.HasCheckConstraint("ck_sinistros_periodo", "inicio_periodo < fim_periodo"));
    }
}
