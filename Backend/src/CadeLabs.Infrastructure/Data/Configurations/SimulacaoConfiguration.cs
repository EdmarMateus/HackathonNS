using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class SimulacaoConfiguration : IEntityTypeConfiguration<Simulacao>
{
    public void Configure(EntityTypeBuilder<Simulacao> builder)
    {
        builder.ToTable("simulacoes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.AgricultorId).HasColumnName("agricultor_id");
        builder.Property(x => x.ParcelaId).HasColumnName("parcela_id");
        builder.Property(x => x.CampanhaId).HasColumnName("campanha_id");
        builder.Property(x => x.ProdutoId).HasColumnName("produto_id");
        builder.Property(x => x.CapitalAoa).HasColumnName("capital_aoa").HasPrecision(18, 2);
        builder.Property(x => x.TaxaPremioPercentual).HasColumnName("taxa_premio_percentual").HasPrecision(9, 4);
        builder.Property(x => x.PremioAoa).HasColumnName("premio_aoa").HasPrecision(18, 2);
        builder.Property(x => x.NivelSeveridade).HasColumnName("nivel_severidade").HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.DetalheJson).HasColumnName("detalhe_json").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.VersaoRegras).HasColumnName("versao_regras");
        builder.Property(x => x.AceiteEm).HasColumnName("aceite_em").HasColumnType("timestamp with time zone");
        builder.Property(x => x.VersaoCondicoes).HasColumnName("versao_condicoes").HasMaxLength(64);
        builder.Property(x => x.PremioPagoEm).HasColumnName("premio_pago_em").HasColumnType("timestamp with time zone");
        builder.Property(x => x.ReferenciaPagamentoPremio).HasColumnName("referencia_pagamento_premio").HasMaxLength(160);
        builder.Property(x => x.CriadaEm).HasColumnName("criada_em").HasColumnType("timestamp with time zone");
        builder.Property(x => x.ExpiraEm).HasColumnName("expira_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Agricultor>().WithMany().HasForeignKey(x => x.AgricultorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Parcela>().WithMany().HasForeignKey(x => x.ParcelaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Campanha>().WithMany().HasForeignKey(x => x.CampanhaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Produto>().WithMany().HasForeignKey(x => x.ProdutoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.AgricultorId, x.CriadaEm }).HasDatabaseName("ix_simulacoes_agricultor_criada");
    }
}
