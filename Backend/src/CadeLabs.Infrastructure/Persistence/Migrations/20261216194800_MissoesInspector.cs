using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MissoesInspector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "missoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ParcelaId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventoSinistroId = table.Column<Guid>(type: "uuid", nullable: true),
                    InspectorId = table.Column<Guid>(type: "uuid", nullable: false),
                    CriadaPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    DataLimite = table.Column<DateOnly>(type: "date", nullable: false),
                    Instrucoes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Relatorio = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    RelatorioLatitude = table.Column<double>(type: "double precision", nullable: true),
                    RelatorioLongitude = table.Column<double>(type: "double precision", nullable: true),
                    IniciadaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcluidaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MotivoCancelamento = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_missoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_missoes_eventos_sinistro_EventoSinistroId",
                        column: x => x.EventoSinistroId,
                        principalTable: "eventos_sinistro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_missoes_parcelas_ParcelaId",
                        column: x => x.ParcelaId,
                        principalTable: "parcelas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_missoes_utilizadores_InspectorId",
                        column: x => x.InspectorId,
                        principalTable: "utilizadores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_missoes_EventoSinistroId",
                table: "missoes",
                column: "EventoSinistroId");

            migrationBuilder.CreateIndex(
                name: "IX_missoes_InspectorId_Estado",
                table: "missoes",
                columns: new[] { "InspectorId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_missoes_ParcelaId",
                table: "missoes",
                column: "ParcelaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "missoes");
        }
    }
}
