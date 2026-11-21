using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class ProdutoConfiguration : IEntityTypeConfiguration<Produto>
{
    public void Configure(EntityTypeBuilder<Produto> builder)
    {
        builder.ToTable("produtos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Codigo).HasColumnName("codigo").HasMaxLength(40).IsRequired();
        builder.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(160).IsRequired();
        builder.Property(x => x.Descricao).HasColumnName("descricao").HasMaxLength(1000).IsRequired();
        builder.Property(x => x.TipoRisco).HasColumnName("tipo_risco").HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Estado).HasColumnName("estado").HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.RegrasJson).HasColumnName("regras_json").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.VersaoRegras).HasColumnName("versao_regras");
        builder.Property(x => x.ComponentesPremioJson).HasColumnName("componentes_premio_json").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.FornecedorPrincipal).HasColumnName("fornecedor_principal").HasMaxLength(120).IsRequired();
        builder.Property(x => x.FornecedorConfirmacao).HasColumnName("fornecedor_confirmacao").HasMaxLength(120).IsRequired();
        builder.Property(x => x.RegiaoJson).HasColumnName("regiao_json").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.CapitalMinimoAoa).HasColumnName("capital_minimo_aoa").HasPrecision(18, 2);
        builder.Property(x => x.CapitalMaximoAoa).HasColumnName("capital_maximo_aoa").HasPrecision(18, 2);
        builder.Property(x => x.TextoCondicoes).HasColumnName("texto_condicoes").HasMaxLength(12000).IsRequired();
        builder.Property(x => x.CriadoEm).HasColumnName("criado_em").HasColumnType("timestamp with time zone");
        builder.HasIndex(x => x.Codigo).IsUnique().HasDatabaseName("ux_produtos_codigo");
        builder.ToTable(t => t.HasCheckConstraint("ck_produtos_capital", "capital_minimo_aoa >= 0 AND capital_maximo_aoa >= capital_minimo_aoa"));
        builder.ToTable(t => t.HasCheckConstraint("ck_produtos_versao_regras", "versao_regras > 0"));
    }
}
