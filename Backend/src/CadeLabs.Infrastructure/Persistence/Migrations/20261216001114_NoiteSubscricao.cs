using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NoiteSubscricao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PropostaId",
                table: "apolices",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "propostas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ParcelaId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParcelaCulturaId = table.Column<Guid>(type: "uuid", nullable: true),
                    Cultura = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Campanha = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    ProdutoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProdutoVersao = table.Column<int>(type: "integer", nullable: false),
                    EstacaoId = table.Column<Guid>(type: "uuid", nullable: true),
                    FonteTipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DistanciaFonteKm = table.Column<double>(type: "double precision", nullable: true),
                    LocalizacaoAproximada = table.Column<bool>(type: "boolean", nullable: false),
                    RegiaoCodigo = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                    DataSementeira = table.Column<DateOnly>(type: "date", nullable: false),
                    Capital = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PremioPuro = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Margem = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Imposto = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PremioTotal = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PremioPassosJson = table.Column<string>(type: "text", nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CotadaEm = table.Column<DateOnly>(type: "date", nullable: false),
                    ExpiraEm = table.Column<DateOnly>(type: "date", nullable: false),
                    MotivoRecusa = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ApoliceId = table.Column<Guid>(type: "uuid", nullable: true),
                    SnapshotRegrasJson = table.Column<string>(type: "text", nullable: false),
                    CriadaPor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_propostas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_propostas_parcelas_ParcelaId",
                        column: x => x.ParcelaId,
                        principalTable: "parcelas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_propostas_produtos_seguro_ProdutoId",
                        column: x => x.ProdutoId,
                        principalTable: "produtos_seguro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "aceitacoes_condicoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PropostaId = table.Column<Guid>(type: "uuid", nullable: false),
                    TextoCondicoes = table.Column<string>(type: "text", nullable: false),
                    HashCondicoes = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AceitePor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    AceiteEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_aceitacoes_condicoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_aceitacoes_condicoes_propostas_PropostaId",
                        column: x => x.PropostaId,
                        principalTable: "propostas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pagamentos_premio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PropostaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Referencia = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Simulado = table.Column<bool>(type: "boolean", nullable: false),
                    PedidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConfirmadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConfirmadoPor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pagamentos_premio", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pagamentos_premio_propostas_PropostaId",
                        column: x => x.PropostaId,
                        principalTable: "propostas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_apolices_PropostaId",
                table: "apolices",
                column: "PropostaId",
                unique: true,
                filter: "\"PropostaId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_aceitacoes_condicoes_PropostaId",
                table: "aceitacoes_condicoes",
                column: "PropostaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pagamentos_premio_PropostaId",
                table: "pagamentos_premio",
                column: "PropostaId");

            migrationBuilder.CreateIndex(
                name: "IX_pagamentos_premio_Referencia",
                table: "pagamentos_premio",
                column: "Referencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_propostas_ParcelaId_Campanha",
                table: "propostas",
                columns: new[] { "ParcelaId", "Campanha" });

            migrationBuilder.CreateIndex(
                name: "IX_propostas_ProdutoId",
                table: "propostas",
                column: "ProdutoId");

            migrationBuilder.AddForeignKey(
                name: "FK_apolices_propostas_PropostaId",
                table: "apolices",
                column: "PropostaId",
                principalTable: "propostas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_apolices_propostas_PropostaId",
                table: "apolices");

            migrationBuilder.DropTable(
                name: "aceitacoes_condicoes");

            migrationBuilder.DropTable(
                name: "pagamentos_premio");

            migrationBuilder.DropTable(
                name: "propostas");

            migrationBuilder.DropIndex(
                name: "IX_apolices_PropostaId",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "PropostaId",
                table: "apolices");
        }
    }
}
