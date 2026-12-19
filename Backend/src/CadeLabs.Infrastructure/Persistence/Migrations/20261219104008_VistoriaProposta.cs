using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VistoriaProposta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PropostaId",
                table: "missoes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "notificacoes_equipa",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Titulo = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Mensagem = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    PropostaId = table.Column<Guid>(type: "uuid", nullable: true),
                    Lida = table.Column<bool>(type: "boolean", nullable: false),
                    CriadaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LidaPor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notificacoes_equipa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_notificacoes_equipa_propostas_PropostaId",
                        column: x => x.PropostaId,
                        principalTable: "propostas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_missoes_PropostaId",
                table: "missoes",
                column: "PropostaId",
                unique: true,
                filter: "\"PropostaId\" IS NOT NULL AND \"Estado\" <> 'Cancelada'");

            migrationBuilder.CreateIndex(
                name: "IX_notificacoes_equipa_Lida_CriadaEm",
                table: "notificacoes_equipa",
                columns: new[] { "Lida", "CriadaEm" });

            migrationBuilder.CreateIndex(
                name: "IX_notificacoes_equipa_PropostaId",
                table: "notificacoes_equipa",
                column: "PropostaId");

            migrationBuilder.AddForeignKey(
                name: "FK_missoes_propostas_PropostaId",
                table: "missoes",
                column: "PropostaId",
                principalTable: "propostas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_missoes_propostas_PropostaId",
                table: "missoes");

            migrationBuilder.DropTable(
                name: "notificacoes_equipa");

            migrationBuilder.DropIndex(
                name: "IX_missoes_PropostaId",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "PropostaId",
                table: "missoes");
        }
    }
}
