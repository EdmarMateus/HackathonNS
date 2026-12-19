using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EventosAnexoA : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContaDestino",
                table: "pagamentos_indemnizacao",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PrazoEm",
                table: "pagamentos_indemnizacao",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmQuarentena",
                table: "observacoes_chuva",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "FonteVersao",
                table: "eventos_sinistro",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AlertaRiscoBase",
                table: "eventos_sinistro",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Campanha",
                table: "eventos_sinistro",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EvidenciaJson",
                table: "eventos_sinistro",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<DateTime>(
                name: "ExtraidoEm",
                table: "eventos_sinistro",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HashDados",
                table: "eventos_sinistro",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "IndicePct",
                table: "eventos_sinistro",
                type: "numeric(10,4)",
                precision: 10,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tipo",
                table: "eventos_sinistro",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContaNumero",
                table: "agricultores",
                type: "character varying(34)",
                maxLength: 34,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContaTipo",
                table: "agricultores",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ContaValidadaEm",
                table: "agricultores",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pedidos_evento_duplicados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventoSinistroId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApoliceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Chave = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    PedidoPor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RecebidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pedidos_evento_duplicados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pedidos_evento_duplicados_eventos_sinistro_EventoSinistroId",
                        column: x => x.EventoSinistroId,
                        principalTable: "eventos_sinistro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_evento_duplicados_EventoSinistroId",
                table: "pedidos_evento_duplicados",
                column: "EventoSinistroId");

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_evento_duplicados_RecebidoEm",
                table: "pedidos_evento_duplicados",
                column: "RecebidoEm");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pedidos_evento_duplicados");

            migrationBuilder.DropColumn(
                name: "ContaDestino",
                table: "pagamentos_indemnizacao");

            migrationBuilder.DropColumn(
                name: "PrazoEm",
                table: "pagamentos_indemnizacao");

            migrationBuilder.DropColumn(
                name: "EmQuarentena",
                table: "observacoes_chuva");

            migrationBuilder.DropColumn(
                name: "AlertaRiscoBase",
                table: "eventos_sinistro");

            migrationBuilder.DropColumn(
                name: "Campanha",
                table: "eventos_sinistro");

            migrationBuilder.DropColumn(
                name: "EvidenciaJson",
                table: "eventos_sinistro");

            migrationBuilder.DropColumn(
                name: "ExtraidoEm",
                table: "eventos_sinistro");

            migrationBuilder.DropColumn(
                name: "HashDados",
                table: "eventos_sinistro");

            migrationBuilder.DropColumn(
                name: "IndicePct",
                table: "eventos_sinistro");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "eventos_sinistro");

            migrationBuilder.DropColumn(
                name: "ContaNumero",
                table: "agricultores");

            migrationBuilder.DropColumn(
                name: "ContaTipo",
                table: "agricultores");

            migrationBuilder.DropColumn(
                name: "ContaValidadaEm",
                table: "agricultores");

            migrationBuilder.AlterColumn<string>(
                name: "FonteVersao",
                table: "eventos_sinistro",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200,
                oldNullable: true);
        }
    }
}
