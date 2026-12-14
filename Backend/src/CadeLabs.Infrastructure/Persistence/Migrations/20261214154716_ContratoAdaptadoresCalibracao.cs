using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ContratoAdaptadoresCalibracao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CalibracaoId",
                table: "observacoes_precipitacao",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HashBruto",
                table: "observacoes_precipitacao",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "MilimetrosCalibrados",
                table: "observacoes_precipitacao",
                type: "numeric(12,4)",
                precision: 12,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Altitude",
                table: "locais_observacao",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Regiao",
                table: "locais_observacao",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConfigJson",
                table: "fontes_dados",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoAdapter",
                table: "fontes_dados",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "ImportadorFicheiro");

            migrationBuilder.CreateTable(
                name: "calibracoes_fonte",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FonteDadosId = table.Column<Guid>(type: "uuid", nullable: false),
                    Regiao = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Metodo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ParametrosJson = table.Column<string>(type: "text", nullable: false),
                    PeriodoReferenciaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodoReferenciaFim = table.Column<DateOnly>(type: "date", nullable: false),
                    Versao = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Justificacao = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_calibracoes_fonte", x => x.Id);
                    table.ForeignKey(
                        name: "FK_calibracoes_fonte_fontes_dados_FonteDadosId",
                        column: x => x.FonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_precipitacao_CalibracaoId",
                table: "observacoes_precipitacao",
                column: "CalibracaoId");

            migrationBuilder.CreateIndex(
                name: "IX_locais_observacao_Regiao",
                table: "locais_observacao",
                column: "Regiao");

            migrationBuilder.CreateIndex(
                name: "IX_calibracoes_fonte_FonteDadosId_Regiao_Versao",
                table: "calibracoes_fonte",
                columns: new[] { "FonteDadosId", "Regiao", "Versao" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_observacoes_precipitacao_calibracoes_fonte_CalibracaoId",
                table: "observacoes_precipitacao",
                column: "CalibracaoId",
                principalTable: "calibracoes_fonte",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_observacoes_precipitacao_calibracoes_fonte_CalibracaoId",
                table: "observacoes_precipitacao");

            migrationBuilder.DropTable(
                name: "calibracoes_fonte");

            migrationBuilder.DropIndex(
                name: "IX_observacoes_precipitacao_CalibracaoId",
                table: "observacoes_precipitacao");

            migrationBuilder.DropIndex(
                name: "IX_locais_observacao_Regiao",
                table: "locais_observacao");

            migrationBuilder.DropColumn(
                name: "CalibracaoId",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "HashBruto",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "MilimetrosCalibrados",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "Altitude",
                table: "locais_observacao");

            migrationBuilder.DropColumn(
                name: "Regiao",
                table: "locais_observacao");

            migrationBuilder.DropColumn(
                name: "ConfigJson",
                table: "fontes_dados");

            migrationBuilder.DropColumn(
                name: "TipoAdapter",
                table: "fontes_dados");
        }
    }
}
