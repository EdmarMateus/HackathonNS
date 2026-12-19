using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ParcelaNoMapa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FonteAgua",
                table: "parcelas",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FonteAguaTodoOAno",
                table: "parcelas",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Municipio",
                table: "parcelas",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Provincia",
                table: "parcelas",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenciaCodigo",
                table: "parcelas",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "ReferenciaDistanciaKm",
                table: "parcelas",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReferenciaEstacao",
                table: "parcelas",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenciaMotivo",
                table: "parcelas",
                type: "character varying(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenciaNome",
                table: "parcelas",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReferenciaVirtual",
                table: "parcelas",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FonteAgua",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "FonteAguaTodoOAno",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "Municipio",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "Provincia",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "ReferenciaCodigo",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "ReferenciaDistanciaKm",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "ReferenciaEstacao",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "ReferenciaMotivo",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "ReferenciaNome",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "ReferenciaVirtual",
                table: "parcelas");
        }
    }
}
