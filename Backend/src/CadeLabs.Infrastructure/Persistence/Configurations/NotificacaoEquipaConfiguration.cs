using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class NotificacaoEquipaConfiguration : IEntityTypeConfiguration<NotificacaoEquipa>
{
    public void Configure(EntityTypeBuilder<NotificacaoEquipa> builder)
    {
        builder.ToTable("notificacoes_equipa");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Titulo).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Mensagem).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.LidaPor).HasMaxLength(200);
        // O aviso não faz sentido sem a proposta (ex.: limpeza da demonstração).
        builder.HasOne<Proposta>().WithMany().HasForeignKey(x => x.PropostaId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Missao>().WithMany().HasForeignKey(x => x.MissaoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Utilizador>().WithMany().HasForeignKey(x => x.InspectorId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.InspectorId, x.Lida, x.CriadaEm });
    }
}
