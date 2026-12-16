using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NoiteEstadoEstacoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "FundidaEmId",
                table: "locais_observacao",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoEstado",
                table: "locais_observacao",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_locais_observacao_FundidaEmId",
                table: "locais_observacao",
                column: "FundidaEmId");

            migrationBuilder.AddForeignKey(
                name: "FK_locais_observacao_locais_observacao_FundidaEmId",
                table: "locais_observacao",
                column: "FundidaEmId",
                principalTable: "locais_observacao",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_locais_observacao_locais_observacao_FundidaEmId",
                table: "locais_observacao");

            migrationBuilder.DropIndex(
                name: "IX_locais_observacao_FundidaEmId",
                table: "locais_observacao");

            migrationBuilder.DropColumn(
                name: "FundidaEmId",
                table: "locais_observacao");

            migrationBuilder.DropColumn(
                name: "MotivoEstado",
                table: "locais_observacao");
        }
    }
}
