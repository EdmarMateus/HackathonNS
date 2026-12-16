using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FluxoReal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Campanha",
                table: "produtos_seguro",
                type: "character varying(9)",
                maxLength: 9,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Risco",
                table: "produtos_seguro",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Seca");

            migrationBuilder.AddColumn<string>(
                name: "OrigemDados",
                table: "eventos_sinistro",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "manual");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Campanha",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "Risco",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "OrigemDados",
                table: "eventos_sinistro");
        }
    }
}
