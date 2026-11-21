using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class NotificacaoConfiguration : IEntityTypeConfiguration<Notificacao>
{
    public void Configure(EntityTypeBuilder<Notificacao> builder)
    {
        builder.ToTable("notificacoes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.AgricultorId).HasColumnName("agricultor_id");
        builder.Property(x => x.Canal).HasColumnName("canal").HasMaxLength(24).IsRequired();
        builder.Property(x => x.Assunto).HasColumnName("assunto").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Conteudo).HasColumnName("conteudo").HasMaxLength(4000).IsRequired();
        builder.Property(x => x.Estado).HasColumnName("estado").HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.CriadaEm).HasColumnName("criada_em").HasColumnType("timestamp with time zone");
        builder.Property(x => x.EnviadaEm).HasColumnName("enviada_em").HasColumnType("timestamp with time zone");
        builder.Property(x => x.LidaEm).HasColumnName("lida_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Agricultor>().WithMany().HasForeignKey(x => x.AgricultorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.AgricultorId, x.CriadaEm }).HasDatabaseName("ix_notificacoes_agricultor_criada");
    }
}
