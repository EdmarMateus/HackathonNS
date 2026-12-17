using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class EventoSinistroConfiguration : IEntityTypeConfiguration<EventoSinistro>
{
    public void Configure(EntityTypeBuilder<EventoSinistro> builder)
    {
        builder.ToTable("eventos_sinistro");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ChaveIdempotencia).HasMaxLength(120).IsRequired();
        builder.HasIndex(x => x.ChaveIdempotencia).IsUnique();
        builder.Property(x => x.Consenso).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Referencia).HasMaxLength(30);
        builder.HasIndex(x => x.Referencia).IsUnique().HasFilter("\"Referencia\" IS NOT NULL");
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Fonte).HasMaxLength(60).IsRequired();
        builder.Property(x => x.FonteVersao).HasMaxLength(60);
        builder.Property(x => x.OrigemDados).HasMaxLength(20).HasDefaultValue("manual").IsRequired();
        builder.Property(x => x.ChuvaMm).HasPrecision(10, 4);
        builder.Property(x => x.NormalMm).HasPrecision(10, 4);
        builder.Property(x => x.ValorCalculado).HasPrecision(14, 2);
        builder.Property(x => x.ReferenciaPagamento).HasMaxLength(40);
        builder.Property(x => x.EntradasJson).HasColumnType("text").IsRequired();
        builder.Property(x => x.PassosJson).HasColumnType("text").IsRequired();
        builder.Property(x => x.MotivosJson).HasColumnType("text").IsRequired();
        builder.HasOne<Apolice>().WithMany().HasForeignKey(x => x.ApoliceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ApoliceId, x.Estado });
    }
}

public class DecisaoOperadorConfiguration : IEntityTypeConfiguration<DecisaoOperador>
{
    public void Configure(EntityTypeBuilder<DecisaoOperador> builder)
    {
        builder.ToTable("decisoes_operador");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Motivo).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Operador).HasMaxLength(200).IsRequired();
        builder.Property(x => x.EstadoAntes).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.EstadoDepois).HasConversion<string>().HasMaxLength(20);
        builder.HasOne<EventoSinistro>().WithMany().HasForeignKey(x => x.EventoSinistroId).OnDelete(DeleteBehavior.Restrict);
    }
}
