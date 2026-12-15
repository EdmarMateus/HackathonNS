using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AuditoriaSeguranca : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "eventos_seguranca",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    UtilizadorId = table.Column<Guid>(type: "uuid", nullable: true),
                    EmailMascarado = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    Actor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CorrelationId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Detalhe = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eventos_seguranca", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_eventos_seguranca_Em",
                table: "eventos_seguranca",
                column: "Em");

            migrationBuilder.CreateIndex(
                name: "IX_eventos_seguranca_Tipo_Em",
                table: "eventos_seguranca",
                columns: new[] { "Tipo", "Em" });

            migrationBuilder.CreateIndex(
                name: "IX_eventos_seguranca_UtilizadorId_Em",
                table: "eventos_seguranca",
                columns: new[] { "UtilizadorId", "Em" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "eventos_seguranca");
        }
    }
}
