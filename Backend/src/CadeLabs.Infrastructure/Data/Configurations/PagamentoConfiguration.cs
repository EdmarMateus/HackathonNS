using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class PagamentoConfiguration : IEntityTypeConfiguration<Pagamento>
{
    public void Configure(EntityTypeBuilder<Pagamento> builder)
    {
        builder.ToTable("pagamentos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ApoliceId).HasColumnName("apolice_id");
        builder.Property(x => x.SinistroId).HasColumnName("sinistro_id");
        builder.Property(x => x.Tipo).HasColumnName("tipo").HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.Estado).HasColumnName("estado").HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.ChaveIdempotencia).HasColumnName("chave_idempotencia").HasMaxLength(160).IsRequired();
        builder.Property(x => x.ValorAoa).HasColumnName("valor_aoa").HasPrecision(18, 2);
        builder.Property(x => x.ReferenciaFornecedor).HasColumnName("referencia_fornecedor").HasMaxLength(160);
        builder.Property(x => x.CriadoEm).HasColumnName("criado_em").HasColumnType("timestamp with time zone");
        builder.Property(x => x.PagoEm).HasColumnName("pago_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Apolice>().WithMany().HasForeignKey(x => x.ApoliceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Sinistro>().WithMany().HasForeignKey(x => x.SinistroId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.ChaveIdempotencia).IsUnique().HasDatabaseName("ux_pagamentos_chave_idempotencia");
        builder.HasIndex(x => new { x.ApoliceId, x.CriadoEm }).HasDatabaseName("ix_pagamentos_apolice_criado");
        builder.ToTable(t => t.HasCheckConstraint("ck_pagamentos_valor_positivo", "valor_aoa > 0"));
    }
}
