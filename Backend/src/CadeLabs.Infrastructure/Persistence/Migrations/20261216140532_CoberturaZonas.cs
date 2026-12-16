using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CoberturaZonas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "zonas_geograficas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Nivel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Provincia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    CentroideLatitude = table.Column<double>(type: "double precision", nullable: false),
                    CentroideLongitude = table.Column<double>(type: "double precision", nullable: false),
                    CentroideOrigem = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    GeometriaGeoJson = table.Column<string>(type: "text", nullable: true),
                    LimiteAnterior2024 = table.Column<bool>(type: "boolean", nullable: false),
                    FonteLimites = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Licenca = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_zonas_geograficas", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_zonas_geograficas_Codigo",
                table: "zonas_geograficas",
                column: "Codigo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "zonas_geograficas");
        }
    }
}
