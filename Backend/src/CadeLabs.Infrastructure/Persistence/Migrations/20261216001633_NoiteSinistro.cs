using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NoiteSinistro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "eventos_sinistro",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApoliceId = table.Column<Guid>(type: "uuid", nullable: false),
                    JanelaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    JanelaFim = table.Column<DateOnly>(type: "date", nullable: false),
                    VersaoRegra = table.Column<int>(type: "integer", nullable: false),
                    ChaveIdempotencia = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Fonte = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    FonteVersao = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    MedidoEm = table.Column<DateOnly>(type: "date", nullable: true),
                    ChuvaMm = table.Column<decimal>(type: "numeric(10,4)", precision: 10, scale: 4, nullable: false),
                    NormalMm = table.Column<decimal>(type: "numeric(10,4)", precision: 10, scale: 4, nullable: false),
                    Nivel = table.Column<int>(type: "integer", nullable: true),
                    ValorCalculado = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Limitrofe = table.Column<bool>(type: "boolean", nullable: false),
                    EntradasJson = table.Column<string>(type: "text", nullable: false),
                    PassosJson = table.Column<string>(type: "text", nullable: false),
                    MotivosJson = table.Column<string>(type: "text", nullable: false),
                    PagoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReferenciaPagamento = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eventos_sinistro", x => x.Id);
                    table.ForeignKey(
                        name: "FK_eventos_sinistro_apolices_ApoliceId",
                        column: x => x.ApoliceId,
                        principalTable: "apolices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "decisoes_operador",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventoSinistroId = table.Column<Guid>(type: "uuid", nullable: false),
                    Aprovar = table.Column<bool>(type: "boolean", nullable: false),
                    Motivo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Operador = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    EstadoAntes = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    EstadoDepois = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DecididoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_decisoes_operador", x => x.Id);
                    table.ForeignKey(
                        name: "FK_decisoes_operador_eventos_sinistro_EventoSinistroId",
                        column: x => x.EventoSinistroId,
                        principalTable: "eventos_sinistro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_decisoes_operador_EventoSinistroId",
                table: "decisoes_operador",
                column: "EventoSinistroId");

            migrationBuilder.CreateIndex(
                name: "IX_eventos_sinistro_ApoliceId_Estado",
                table: "eventos_sinistro",
                columns: new[] { "ApoliceId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_eventos_sinistro_ChaveIdempotencia",
                table: "eventos_sinistro",
                column: "ChaveIdempotencia",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "decisoes_operador");

            migrationBuilder.DropTable(
                name: "eventos_sinistro");
        }
    }
}
