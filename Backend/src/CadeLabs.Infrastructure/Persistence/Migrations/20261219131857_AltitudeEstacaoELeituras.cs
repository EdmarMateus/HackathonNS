using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AltitudeEstacaoELeituras : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Altitude",
                table: "estacoes_meteorologicas",
                type: "double precision",
                nullable: true);

            // Leitura simples da série diária e mensal (fonte, versão, hash e ingestão) sobre a tabela que o motor já usa: sem dados em duplicado.
            migrationBuilder.Sql("""
                CREATE VIEW leituras_precipitacao AS
                SELECT f."Codigo" AS fonte, v."Versao" AS versao, l."Codigo" AS local, l."Provincia" AS provincia, o."Inicio" AS inicio, o."Fim" AS fim,
                       o."Granularidade" AS granularidade, o."Milimetros" AS mm,
                       CASE WHEN o."EstadoQualidade" <> 'Valida' THEN 'QUARENTENA' WHEN o."Milimetros" IS NULL THEN 'FALTA' ELSE 'OK' END AS flag,
                       o."MotivoQualidade" AS motivo, o."ValorBruto" AS valor_bruto, o."HashOrigem" AS hash_sha256, o."IngeridaEm" AS ingerida_em,
                       o."OrigemDados" AS origem
                FROM observacoes_precipitacao o
                JOIN fontes_dados f ON f."Id" = o."FonteDadosId"
                JOIN versoes_conjunto_dados v ON v."Id" = o."VersaoId"
                JOIN locais_observacao l ON l."Id" = o."LocalObservacaoId"
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS leituras_precipitacao");

            migrationBuilder.DropColumn(
                name: "Altitude",
                table: "estacoes_meteorologicas");
        }
    }
}
