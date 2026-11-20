using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAgricultores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_farmers",
                table: "farmers");

            migrationBuilder.RenameTable(
                name: "farmers",
                newName: "agricultores");

            migrationBuilder.RenameColumn(
                name: "full_name",
                table: "agricultores",
                newName: "nome");

            migrationBuilder.RenameColumn(
                name: "phone_number",
                table: "agricultores",
                newName: "telefone");

            migrationBuilder.RenameColumn(
                name: "created_at",
                table: "agricultores",
                newName: "criado_em");

            migrationBuilder.RenameIndex(
                name: "IX_farmers_created_at_id",
                table: "agricultores",
                newName: "ix_agricultores_criado_em_id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_agricultores",
                table: "agricultores",
                column: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_agricultores",
                table: "agricultores");

            migrationBuilder.RenameTable(
                name: "agricultores",
                newName: "farmers");

            migrationBuilder.RenameColumn(
                name: "nome",
                table: "farmers",
                newName: "full_name");

            migrationBuilder.RenameColumn(
                name: "telefone",
                table: "farmers",
                newName: "phone_number");

            migrationBuilder.RenameColumn(
                name: "criado_em",
                table: "farmers",
                newName: "created_at");

            migrationBuilder.RenameIndex(
                name: "ix_agricultores_criado_em_id",
                table: "farmers",
                newName: "IX_farmers_created_at_id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_farmers",
                table: "farmers",
                column: "id");
        }
    }
}
