using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ParametrosJustificados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "IncertezaMax",
                table: "parametros_actuariais",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IncertezaMin",
                table: "parametros_actuariais",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrigemTipo",
                table: "parametros_actuariais",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorMax",
                table: "parametros_actuariais",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorMin",
                table: "parametros_actuariais",
                type: "numeric(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ligacoes_parametro",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntidadeTipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    EntidadeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParametroCodigo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    VersaoParametro = table.Column<int>(type: "integer", nullable: false),
                    EstadoNaAltura = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MotivoNaoOficial = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ligacoes_parametro", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "parametros_actuariais_versoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ParametroActuarialId = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Versao = table.Column<int>(type: "integer", nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Unidade = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OrigemTipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Origem = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Justificacao = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Metodo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PeriodoInicio = table.Column<DateOnly>(type: "date", nullable: true),
                    PeriodoFim = table.Column<DateOnly>(type: "date", nullable: true),
                    IncertezaMin = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    IncertezaMax = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ValidoDe = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidoAte = table.Column<DateOnly>(type: "date", nullable: true),
                    AprovadoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    ReferenciaDocumento = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Motivo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CriadaPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parametros_actuariais_versoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_parametros_actuariais_versoes_parametros_actuariais_Paramet~",
                        column: x => x.ParametroActuarialId,
                        principalTable: "parametros_actuariais",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ligacoes_parametro_EntidadeTipo_EntidadeId_ParametroCodigo",
                table: "ligacoes_parametro",
                columns: new[] { "EntidadeTipo", "EntidadeId", "ParametroCodigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ligacoes_parametro_ParametroCodigo_VersaoParametro",
                table: "ligacoes_parametro",
                columns: new[] { "ParametroCodigo", "VersaoParametro" });

            migrationBuilder.CreateIndex(
                name: "IX_parametros_actuariais_versoes_Codigo_Versao",
                table: "parametros_actuariais_versoes",
                columns: new[] { "Codigo", "Versao" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_parametros_actuariais_versoes_ParametroActuarialId",
                table: "parametros_actuariais_versoes",
                column: "ParametroActuarialId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ligacoes_parametro");

            migrationBuilder.DropTable(
                name: "parametros_actuariais_versoes");

            migrationBuilder.DropColumn(
                name: "IncertezaMax",
                table: "parametros_actuariais");

            migrationBuilder.DropColumn(
                name: "IncertezaMin",
                table: "parametros_actuariais");

            migrationBuilder.DropColumn(
                name: "OrigemTipo",
                table: "parametros_actuariais");

            migrationBuilder.DropColumn(
                name: "ValorMax",
                table: "parametros_actuariais");

            migrationBuilder.DropColumn(
                name: "ValorMin",
                table: "parametros_actuariais");
        }
    }
}
