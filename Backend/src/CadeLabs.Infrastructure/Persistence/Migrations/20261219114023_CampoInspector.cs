using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CampoInspector : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_notificacoes_equipa_Lida_CriadaEm",
                table: "notificacoes_equipa");

            migrationBuilder.AddColumn<Guid>(
                name: "InspectorId",
                table: "notificacoes_equipa",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MissaoId",
                table: "notificacoes_equipa",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImpedimentoDescricao",
                table: "missoes",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ImpedimentoEm",
                table: "missoes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImpedimentoTipo",
                table: "missoes",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_notificacoes_equipa_InspectorId_Lida_CriadaEm",
                table: "notificacoes_equipa",
                columns: new[] { "InspectorId", "Lida", "CriadaEm" });

            migrationBuilder.CreateIndex(
                name: "IX_notificacoes_equipa_MissaoId",
                table: "notificacoes_equipa",
                column: "MissaoId");

            migrationBuilder.AddForeignKey(
                name: "FK_notificacoes_equipa_missoes_MissaoId",
                table: "notificacoes_equipa",
                column: "MissaoId",
                principalTable: "missoes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_notificacoes_equipa_utilizadores_InspectorId",
                table: "notificacoes_equipa",
                column: "InspectorId",
                principalTable: "utilizadores",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_notificacoes_equipa_missoes_MissaoId",
                table: "notificacoes_equipa");

            migrationBuilder.DropForeignKey(
                name: "FK_notificacoes_equipa_utilizadores_InspectorId",
                table: "notificacoes_equipa");

            migrationBuilder.DropIndex(
                name: "IX_notificacoes_equipa_InspectorId_Lida_CriadaEm",
                table: "notificacoes_equipa");

            migrationBuilder.DropIndex(
                name: "IX_notificacoes_equipa_MissaoId",
                table: "notificacoes_equipa");

            migrationBuilder.DropColumn(
                name: "InspectorId",
                table: "notificacoes_equipa");

            migrationBuilder.DropColumn(
                name: "MissaoId",
                table: "notificacoes_equipa");

            migrationBuilder.DropColumn(
                name: "ImpedimentoDescricao",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "ImpedimentoEm",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "ImpedimentoTipo",
                table: "missoes");

            migrationBuilder.CreateIndex(
                name: "IX_notificacoes_equipa_Lida_CriadaEm",
                table: "notificacoes_equipa",
                columns: new[] { "Lida", "CriadaEm" });
        }
    }
}
