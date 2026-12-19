using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ObservacaoPrecipitacaoConfiguration : IEntityTypeConfiguration<ObservacaoPrecipitacao>
{
    public void Configure(EntityTypeBuilder<ObservacaoPrecipitacao> builder)
    {
        builder.ToTable("observacoes_precipitacao");
        builder.HasKey(x => x.Id);
        // A chuva injectada na demonstração nunca aparece nas leituras: nem na normal, nem no prémio, nem nos totais das fontes.
        builder.HasQueryFilter(x => x.OrigemDados != Domain.Regras.MarcaDemo.OrigemObservacao);
        // 4 casas: guarda o valor como veio (sem arredondar na entrada). Nulo = em falta.
        builder.Property(x => x.Milimetros).HasPrecision(12, 4);
        builder.Property(x => x.Granularidade).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Qualidade).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.HashOrigem).HasMaxLength(64).IsRequired();
        // As linhas anteriores ao contrato com hashBruto ficam com texto vazio (o bruto delas é o ficheiro recebido, HashOrigem).
        builder.Property(x => x.HashBruto).HasMaxLength(64).IsRequired().HasDefaultValue("");
        builder.Property(x => x.MilimetrosCalibrados).HasPrecision(12, 4);
        builder.HasOne<CalibracaoFonte>().WithMany().HasForeignKey(x => x.CalibracaoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.FonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<VersaoConjuntoDados>().WithMany().HasForeignKey(x => x.VersaoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LocalObservacao>().WithMany().HasForeignKey(x => x.LocalObservacaoId).OnDelete(DeleteBehavior.Restrict);
        // Idempotência: fonte + versão + local + período.
        builder.HasIndex(x => new { x.FonteDadosId, x.VersaoId, x.LocalObservacaoId, x.Inicio, x.Fim }).IsUnique();
        builder.HasIndex(x => new { x.LocalObservacaoId, x.Inicio });
        // P1e: janela de um local por fonte, mapa (fonte + datas) e BRIN na data (barato e eficaz numa tabela que cresce por data).
        builder.HasIndex(x => new { x.LocalObservacaoId, x.FonteDadosId, x.Inicio });
        builder.HasIndex(x => new { x.FonteDadosId, x.Inicio });
        builder.HasIndex(x => x.Inicio).HasMethod("brin").HasDatabaseName("IX_observacoes_precipitacao_Inicio_brin");
        builder.HasIndex(x => x.HashOrigem);
        builder.HasOne<LoteImportacao>().WithMany().HasForeignKey(x => x.LoteImportacaoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.LoteImportacaoId);
        // Fecho dos dados (D3, D4): colunas novas com valor por omissão na base, para o INSERT em massa e as linhas antigas.
        builder.Property(x => x.EstadoQualidade).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValueSql("'Valida'").HasSentinel((CadeLabs.Domain.Enums.EstadoQualidadeObservacao)0);
        builder.Property(x => x.MotivoQualidade).HasMaxLength(300);
        builder.Property(x => x.ValorBruto).HasMaxLength(40);
        builder.Property(x => x.UnidadeOriginal).HasMaxLength(30);
        builder.Property(x => x.CodigoFalta).HasMaxLength(20);
        builder.Property(x => x.LinhaOrigem).HasMaxLength(60);
        builder.Property(x => x.OrigemDados).HasMaxLength(10).IsRequired().HasDefaultValueSql("'real'");
        // Sem índice para EstadoQualidade: cada índice a mais custa na importação em massa (docs/desempenho.md).
    }
}
