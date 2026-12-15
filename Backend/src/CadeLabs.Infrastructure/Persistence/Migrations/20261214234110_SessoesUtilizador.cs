using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SessoesUtilizador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sessoes_utilizador",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UtilizadorId = table.Column<Guid>(type: "uuid", nullable: false),
                    FamiliaId = table.Column<Guid>(type: "uuid", nullable: false),
                    HashRefresh = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiraEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevogadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MotivoRevogacao = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sessoes_utilizador", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sessoes_utilizador_utilizadores_UtilizadorId",
                        column: x => x.UtilizadorId,
                        principalTable: "utilizadores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sessoes_utilizador_FamiliaId",
                table: "sessoes_utilizador",
                column: "FamiliaId");

            migrationBuilder.CreateIndex(
                name: "IX_sessoes_utilizador_HashRefresh",
                table: "sessoes_utilizador",
                column: "HashRefresh",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sessoes_utilizador_UtilizadorId",
                table: "sessoes_utilizador",
                column: "UtilizadorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sessoes_utilizador");
        }
    }
}
