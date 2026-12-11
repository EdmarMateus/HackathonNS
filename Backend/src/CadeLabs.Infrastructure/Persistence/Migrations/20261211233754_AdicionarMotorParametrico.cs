using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarMotorParametrico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "estacoes_meteorologicas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Provincia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    Fonte = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_estacoes_meteorologicas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "eventos_recebidos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Fonte = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Provincia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Descricao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    PayloadJson = table.Column<string>(type: "text", nullable: false),
                    RecebidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eventos_recebidos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "produtos_seguro",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Cultura = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TaxaPremio = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: false),
                    MargemPercentual = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: false),
                    ImpostoPercentual = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: false),
                    CapitalPorHectare = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PrazoAdesaoDiasAposSementeira = table.Column<int>(type: "integer", nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_produtos_seguro", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "observacoes_chuva",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EstacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Data = table.Column<DateOnly>(type: "date", nullable: false),
                    Milimetros = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    Fonte = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RecebidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_observacoes_chuva", x => x.Id);
                    table.ForeignKey(
                        name: "FK_observacoes_chuva_estacoes_meteorologicas_EstacaoId",
                        column: x => x.EstacaoId,
                        principalTable: "estacoes_meteorologicas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "apolices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Numero = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ParcelaId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProdutoId = table.Column<Guid>(type: "uuid", nullable: true),
                    EstacaoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Capital = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    DataSementeira = table.Column<DateOnly>(type: "date", nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MotivoRecusa = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PremioPuro = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Margem = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Imposto = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    PremioTotal = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    DataAdesao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DataActivacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_apolices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_apolices_estacoes_meteorologicas_EstacaoId",
                        column: x => x.EstacaoId,
                        principalTable: "estacoes_meteorologicas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_apolices_parcelas_ParcelaId",
                        column: x => x.ParcelaId,
                        principalTable: "parcelas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_apolices_produtos_seguro_ProdutoId",
                        column: x => x.ProdutoId,
                        principalTable: "produtos_seguro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fases_cobertura",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProdutoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DiaInicio = table.Column<int>(type: "integer", nullable: false),
                    DiaFim = table.Column<int>(type: "integer", nullable: false),
                    PesoCapital = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    GatilhoMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    SaidaMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fases_cobertura", x => x.Id);
                    table.ForeignKey(
                        name: "FK_fases_cobertura_produtos_seguro_ProdutoId",
                        column: x => x.ProdutoId,
                        principalTable: "produtos_seguro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "indemnizacoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApoliceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ValorCalculado = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Explicacao = table.Column<string>(type: "text", nullable: false),
                    CalculadaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_indemnizacoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_indemnizacoes_apolices_ApoliceId",
                        column: x => x.ApoliceId,
                        principalTable: "apolices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "notificacoes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AgricultorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApoliceId = table.Column<Guid>(type: "uuid", nullable: true),
                    Tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Titulo = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Mensagem = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Lida = table.Column<bool>(type: "boolean", nullable: false),
                    CriadaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notificacoes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_notificacoes_agricultores_AgricultorId",
                        column: x => x.AgricultorId,
                        principalTable: "agricultores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_notificacoes_apolices_ApoliceId",
                        column: x => x.ApoliceId,
                        principalTable: "apolices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "avaliacoes_fase",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApoliceId = table.Column<Guid>(type: "uuid", nullable: false),
                    FaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    AcumuladoMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    DiasComDados = table.Column<int>(type: "integer", nullable: false),
                    DiasJanela = table.Column<int>(type: "integer", nullable: false),
                    Estado = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Severidade = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    ValorCalculado = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    Explicacao = table.Column<string>(type: "text", nullable: false),
                    PassosJson = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_avaliacoes_fase", x => x.Id);
                    table.ForeignKey(
                        name: "FK_avaliacoes_fase_apolices_ApoliceId",
                        column: x => x.ApoliceId,
                        principalTable: "apolices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_avaliacoes_fase_fases_cobertura_FaseId",
                        column: x => x.FaseId,
                        principalTable: "fases_cobertura",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_apolices_EstacaoId",
                table: "apolices",
                column: "EstacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_apolices_Numero",
                table: "apolices",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_apolices_ParcelaId",
                table: "apolices",
                column: "ParcelaId");

            migrationBuilder.CreateIndex(
                name: "IX_apolices_ProdutoId",
                table: "apolices",
                column: "ProdutoId");

            migrationBuilder.CreateIndex(
                name: "IX_avaliacoes_fase_ApoliceId_FaseId",
                table: "avaliacoes_fase",
                columns: new[] { "ApoliceId", "FaseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_avaliacoes_fase_FaseId",
                table: "avaliacoes_fase",
                column: "FaseId");

            migrationBuilder.CreateIndex(
                name: "IX_estacoes_meteorologicas_Nome",
                table: "estacoes_meteorologicas",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_estacoes_meteorologicas_Provincia",
                table: "estacoes_meteorologicas",
                column: "Provincia");

            migrationBuilder.CreateIndex(
                name: "IX_eventos_recebidos_RecebidoEm",
                table: "eventos_recebidos",
                column: "RecebidoEm");

            migrationBuilder.CreateIndex(
                name: "IX_fases_cobertura_ProdutoId_Nome",
                table: "fases_cobertura",
                columns: new[] { "ProdutoId", "Nome" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_indemnizacoes_ApoliceId",
                table: "indemnizacoes",
                column: "ApoliceId");

            migrationBuilder.CreateIndex(
                name: "IX_notificacoes_AgricultorId_CriadaEm",
                table: "notificacoes",
                columns: new[] { "AgricultorId", "CriadaEm" });

            migrationBuilder.CreateIndex(
                name: "IX_notificacoes_ApoliceId",
                table: "notificacoes",
                column: "ApoliceId");

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_chuva_EstacaoId_Data",
                table: "observacoes_chuva",
                columns: new[] { "EstacaoId", "Data" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_produtos_seguro_Cultura",
                table: "produtos_seguro",
                column: "Cultura");

            migrationBuilder.CreateIndex(
                name: "IX_produtos_seguro_Nome",
                table: "produtos_seguro",
                column: "Nome",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "avaliacoes_fase");

            migrationBuilder.DropTable(
                name: "eventos_recebidos");

            migrationBuilder.DropTable(
                name: "indemnizacoes");

            migrationBuilder.DropTable(
                name: "notificacoes");

            migrationBuilder.DropTable(
                name: "observacoes_chuva");

            migrationBuilder.DropTable(
                name: "fases_cobertura");

            migrationBuilder.DropTable(
                name: "apolices");

            migrationBuilder.DropTable(
                name: "estacoes_meteorologicas");

            migrationBuilder.DropTable(
                name: "produtos_seguro");
        }
    }
}
