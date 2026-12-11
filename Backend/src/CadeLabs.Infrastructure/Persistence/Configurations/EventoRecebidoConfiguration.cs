using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class EventoRecebidoConfiguration : IEntityTypeConfiguration<EventoRecebido>
{
    public void Configure(EntityTypeBuilder<EventoRecebido> builder)
    {
        builder.ToTable("eventos_recebidos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Fonte).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Provincia).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Descricao).HasMaxLength(500).IsRequired();
        builder.Property(x => x.PayloadJson).HasColumnType("text").IsRequired();
        builder.HasIndex(x => x.RecebidoEm);
    }
}
