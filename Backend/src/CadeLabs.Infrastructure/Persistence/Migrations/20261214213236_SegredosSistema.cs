using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SegredosSistema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "segredos_sistema",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Valor = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_segredos_sistema", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_segredos_sistema_Nome",
                table: "segredos_sistema",
                column: "Nome",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "segredos_sistema");
        }
    }
}
