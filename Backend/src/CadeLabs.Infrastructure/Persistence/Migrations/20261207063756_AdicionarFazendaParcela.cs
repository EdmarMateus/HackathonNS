using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarFazendaParcela : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TABLE IF EXISTS "parcelas" CASCADE;
                DROP TABLE IF EXISTS "fazendas" CASCADE;
                DELETE FROM "__EFMigrationsHistory"
                WHERE "MigrationId" = '20261206192224_AdicionarFazendaParcela';
                """);

            migrationBuilder.CreateTable(
                name: "fazendas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Provincia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Municipio = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Comuna = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Referencia = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Latitude = table.Column<double>(type: "double precision", nullable: true),
                    Longitude = table.Column<double>(type: "double precision", nullable: true),
                    PrecisaoMetros = table.Column<double>(type: "double precision", nullable: true),
                    OrigemCoordenadas = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    AreaHectares = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    AgricultorId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fazendas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_fazendas_agricultores_AgricultorId",
                        column: x => x.AgricultorId,
                        principalTable: "agricultores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "parcelas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Cultura = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AreaHectares = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    FazendaId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parcelas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_parcelas_fazendas_FazendaId",
                        column: x => x.FazendaId,
                        principalTable: "fazendas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_fazendas_AgricultorId_Nome",
                table: "fazendas",
                columns: new[] { "AgricultorId", "Nome" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_parcelas_FazendaId_Nome",
                table: "parcelas",
                columns: new[] { "FazendaId", "Nome" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "parcelas");

            migrationBuilder.DropTable(
                name: "fazendas");
        }
    }
}
