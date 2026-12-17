using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FechoDadosQualidade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoFalta",
                table: "observacoes_precipitacao",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EstadoQualidade",
                table: "observacoes_precipitacao",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValueSql: "'Valida'");

            migrationBuilder.AddColumn<string>(
                name: "LinhaOrigem",
                table: "observacoes_precipitacao",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoQualidade",
                table: "observacoes_precipitacao",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrigemDados",
                table: "observacoes_precipitacao",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValueSql: "'real'");

            migrationBuilder.AddColumn<string>(
                name: "UnidadeOriginal",
                table: "observacoes_precipitacao",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ValorBruto",
                table: "observacoes_precipitacao",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdExterno",
                table: "observacoes_chuva",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ObservadoEm",
                table: "observacoes_chuva",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Virtual",
                table: "locais_observacao",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "areas_agricolas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdExterno = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Provincia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    UsoSolo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    LatitudeMin = table.Column<double>(type: "double precision", nullable: false),
                    LatitudeMax = table.Column<double>(type: "double precision", nullable: false),
                    LongitudeMin = table.Column<double>(type: "double precision", nullable: false),
                    LongitudeMax = table.Column<double>(type: "double precision", nullable: false),
                    Fonte = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RecebidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_areas_agricolas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "conflitos_observacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FonteDadosId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocalObservacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    Fim = table.Column<DateOnly>(type: "date", nullable: false),
                    ObservacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    MilimetrosGravado = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    MilimetrosNovo = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    VersaoNova = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    HashOrigemNovo = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    LinhaOrigemNovo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    LoteImportacaoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MotivoResolucao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ResolvidoPor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ResolvidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conflitos_observacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_conflitos_observacao_fontes_dados_FonteDadosId",
                        column: x => x.FonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_conflitos_observacao_locais_observacao_LocalObservacaoId",
                        column: x => x.LocalObservacaoId,
                        principalTable: "locais_observacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_conflitos_observacao_observacoes_precipitacao_ObservacaoId",
                        column: x => x.ObservacaoId,
                        principalTable: "observacoes_precipitacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "indices_vegetacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdExterno = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Indice = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(8,4)", precision: 8, scale: 4, nullable: false),
                    Anomalia = table.Column<decimal>(type: "numeric(8,4)", precision: 8, scale: 4, nullable: true),
                    ResolucaoMetros = table.Column<int>(type: "integer", nullable: false),
                    Provincia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ParcelaId = table.Column<Guid>(type: "uuid", nullable: true),
                    Fonte = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RecebidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_indices_vegetacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_indices_vegetacao_parcelas_ParcelaId",
                        column: x => x.ParcelaId,
                        principalTable: "parcelas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "temperaturas_observadas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EstacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    MinimaC = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    MaximaC = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    RecebidaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_temperaturas_observadas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_temperaturas_observadas_estacoes_meteorologicas_EstacaoId",
                        column: x => x.EstacaoId,
                        principalTable: "estacoes_meteorologicas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_chuva_Fonte_IdExterno",
                table: "observacoes_chuva",
                columns: new[] { "Fonte", "IdExterno" },
                unique: true,
                filter: "\"IdExterno\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_areas_agricolas_IdExterno",
                table: "areas_agricolas",
                column: "IdExterno",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_areas_agricolas_Provincia",
                table: "areas_agricolas",
                column: "Provincia");

            migrationBuilder.CreateIndex(
                name: "IX_conflitos_observacao_Estado",
                table: "conflitos_observacao",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_conflitos_observacao_FonteDadosId",
                table: "conflitos_observacao",
                column: "FonteDadosId");

            migrationBuilder.CreateIndex(
                name: "IX_conflitos_observacao_LocalObservacaoId",
                table: "conflitos_observacao",
                column: "LocalObservacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_conflitos_observacao_ObservacaoId_HashOrigemNovo",
                table: "conflitos_observacao",
                columns: new[] { "ObservacaoId", "HashOrigemNovo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_indices_vegetacao_IdExterno",
                table: "indices_vegetacao",
                column: "IdExterno",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_indices_vegetacao_ParcelaId_Data",
                table: "indices_vegetacao",
                columns: new[] { "ParcelaId", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_indices_vegetacao_Provincia_Data",
                table: "indices_vegetacao",
                columns: new[] { "Provincia", "Data" });

            migrationBuilder.CreateIndex(
                name: "IX_temperaturas_observadas_EstacaoId_Data",
                table: "temperaturas_observadas",
                columns: new[] { "EstacaoId", "Data" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "areas_agricolas");

            migrationBuilder.DropTable(
                name: "conflitos_observacao");

            migrationBuilder.DropTable(
                name: "indices_vegetacao");

            migrationBuilder.DropTable(
                name: "temperaturas_observadas");

            migrationBuilder.DropIndex(
                name: "IX_observacoes_chuva_Fonte_IdExterno",
                table: "observacoes_chuva");

            migrationBuilder.DropColumn(
                name: "CodigoFalta",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "EstadoQualidade",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "LinhaOrigem",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "MotivoQualidade",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "OrigemDados",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "UnidadeOriginal",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "ValorBruto",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "IdExterno",
                table: "observacoes_chuva");

            migrationBuilder.DropColumn(
                name: "ObservadoEm",
                table: "observacoes_chuva");

            migrationBuilder.DropColumn(
                name: "Virtual",
                table: "locais_observacao");
        }
    }
}
