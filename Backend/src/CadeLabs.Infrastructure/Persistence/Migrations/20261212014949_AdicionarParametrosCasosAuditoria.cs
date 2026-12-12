using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarParametrosCasosAuditoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CriadoPor",
                table: "produtos_seguro",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LimiteAutorizacaoAutomatica",
                table: "produtos_seguro",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 1000000m);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimoCoberturaDadosPercentual",
                table: "produtos_seguro",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0.80m);

            migrationBuilder.AddColumn<string>(
                name: "MotivoAlteracao",
                table: "produtos_seguro",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProdutoRaizId",
                table: "produtos_seguro",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Versao",
                table: "produtos_seguro",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<DateTime>(
                name: "AutorizadoEm",
                table: "indemnizacoes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AutorizadoPor",
                table: "indemnizacoes",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PagoEm",
                table: "indemnizacoes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "casos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequencia = table.Column<int>(type: "integer", nullable: false),
                    Numero = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Prioridade = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Origem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AgricultorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApoliceId = table.Column<Guid>(type: "uuid", nullable: true),
                    Assunto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_casos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_casos_agricultores_AgricultorId",
                        column: x => x.AgricultorId,
                        principalTable: "agricultores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_casos_apolices_ApoliceId",
                        column: x => x.ApoliceId,
                        principalTable: "apolices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "registos_auditoria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Perfil = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Actor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Accao = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Entidade = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    EntidadeId = table.Column<Guid>(type: "uuid", nullable: true),
                    Detalhe = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registos_auditoria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "caso_eventos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CasoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Em = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Autor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Perfil = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Texto = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    VisivelAgricultor = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_caso_eventos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_caso_eventos_casos_CasoId",
                        column: x => x.CasoId,
                        principalTable: "casos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Produtos já existentes passam a ser a raiz (versão 1) de si próprios. Só preenche nulos; não apaga nada.
            migrationBuilder.Sql("UPDATE produtos_seguro SET \"ProdutoRaizId\" = \"Id\" WHERE \"ProdutoRaizId\" IS NULL;");

            migrationBuilder.CreateIndex(
                name: "IX_produtos_seguro_ProdutoRaizId_Versao",
                table: "produtos_seguro",
                columns: new[] { "ProdutoRaizId", "Versao" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_produtos_seguro_cultura_activo",
                table: "produtos_seguro",
                column: "Cultura",
                unique: true,
                filter: "\"Activo\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_caso_eventos_CasoId_Em",
                table: "caso_eventos",
                columns: new[] { "CasoId", "Em" });

            migrationBuilder.CreateIndex(
                name: "IX_casos_AgricultorId",
                table: "casos",
                column: "AgricultorId");

            migrationBuilder.CreateIndex(
                name: "IX_casos_ApoliceId",
                table: "casos",
                column: "ApoliceId");

            migrationBuilder.CreateIndex(
                name: "IX_casos_Estado_Tipo",
                table: "casos",
                columns: new[] { "Estado", "Tipo" });

            migrationBuilder.CreateIndex(
                name: "IX_casos_Numero",
                table: "casos",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_casos_Sequencia",
                table: "casos",
                column: "Sequencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_registos_auditoria_Em",
                table: "registos_auditoria",
                column: "Em");

            migrationBuilder.CreateIndex(
                name: "IX_registos_auditoria_Entidade_EntidadeId",
                table: "registos_auditoria",
                columns: new[] { "Entidade", "EntidadeId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "caso_eventos");

            migrationBuilder.DropTable(
                name: "registos_auditoria");

            migrationBuilder.DropTable(
                name: "casos");

            migrationBuilder.DropIndex(
                name: "IX_produtos_seguro_ProdutoRaizId_Versao",
                table: "produtos_seguro");

            migrationBuilder.DropIndex(
                name: "ux_produtos_seguro_cultura_activo",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "CriadoPor",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "LimiteAutorizacaoAutomatica",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "MinimoCoberturaDadosPercentual",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "MotivoAlteracao",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "ProdutoRaizId",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "AutorizadoEm",
                table: "indemnizacoes");

            migrationBuilder.DropColumn(
                name: "AutorizadoPor",
                table: "indemnizacoes");

            migrationBuilder.DropColumn(
                name: "PagoEm",
                table: "indemnizacoes");
        }
    }
}
