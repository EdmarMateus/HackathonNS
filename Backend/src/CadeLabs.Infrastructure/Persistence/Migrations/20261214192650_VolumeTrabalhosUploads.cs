using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class VolumeTrabalhosUploads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "TamanhoBytes",
                table: "ficheiros_recebidos",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "UsoPermitido",
                table: "ficheiros_recebidos",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Restrito");

            // Ficheiros já recebidos: tamanho real; o uso fica Restrito até alguém decidir (PUT /api/v1/ficheiros/{hash}/uso).
            migrationBuilder.Sql("""UPDATE ficheiros_recebidos SET "TamanhoBytes" = octet_length("Conteudo");""");

            migrationBuilder.CreateTable(
                name: "acumulados_pentada",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LocalObservacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    FonteDadosId = table.Column<Guid>(type: "uuid", nullable: false),
                    Inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    Fim = table.Column<DateOnly>(type: "date", nullable: false),
                    PentadaDoAno = table.Column<int>(type: "integer", nullable: false),
                    Milimetros = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    DiasComDado = table.Column<int>(type: "integer", nullable: false),
                    DiasEsperados = table.Column<int>(type: "integer", nullable: false),
                    CompletudePct = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    Publicada = table.Column<bool>(type: "boolean", nullable: false),
                    CalculadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_acumulados_pentada", x => x.Id);
                    table.ForeignKey(
                        name: "FK_acumulados_pentada_fontes_dados_FonteDadosId",
                        column: x => x.FonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_acumulados_pentada_locais_observacao_LocalObservacaoId",
                        column: x => x.LocalObservacaoId,
                        principalTable: "locais_observacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "climatologias_pentada",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LocalObservacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    FonteDadosId = table.Column<Guid>(type: "uuid", nullable: false),
                    PentadaDoAno = table.Column<int>(type: "integer", nullable: false),
                    AnoInicio = table.Column<int>(type: "integer", nullable: false),
                    AnoFim = table.Column<int>(type: "integer", nullable: false),
                    AnosComDado = table.Column<int>(type: "integer", nullable: false),
                    MediaMm = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    PercentisJson = table.Column<string>(type: "text", nullable: false),
                    Metodo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CalculadaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_climatologias_pentada", x => x.Id);
                    table.ForeignKey(
                        name: "FK_climatologias_pentada_fontes_dados_FonteDadosId",
                        column: x => x.FonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_climatologias_pentada_locais_observacao_LocalObservacaoId",
                        column: x => x.LocalObservacaoId,
                        principalTable: "locais_observacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "trabalhos_segundo_plano",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Progresso = table.Column<int>(type: "integer", nullable: false),
                    Mensagem = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CriadoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    EntradaJson = table.Column<string>(type: "text", nullable: false),
                    ResultadoJson = table.Column<string>(type: "text", nullable: true),
                    Tentativas = table.Column<int>(type: "integer", nullable: false),
                    ProximaTentativa = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ChaveIdempotencia = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IniciadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TerminadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BloqueadoAte = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Worker = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CancelamentoPedido = table.Column<bool>(type: "boolean", nullable: false),
                    Versao = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trabalhos_segundo_plano", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_precipitacao_FonteDadosId_Inicio",
                table: "observacoes_precipitacao",
                columns: new[] { "FonteDadosId", "Inicio" });

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_precipitacao_HashOrigem",
                table: "observacoes_precipitacao",
                column: "HashOrigem");

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_precipitacao_Inicio_brin",
                table: "observacoes_precipitacao",
                column: "Inicio")
                .Annotation("Npgsql:IndexMethod", "brin");

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_precipitacao_LocalObservacaoId_FonteDadosId_Ini~",
                table: "observacoes_precipitacao",
                columns: new[] { "LocalObservacaoId", "FonteDadosId", "Inicio" });

            migrationBuilder.CreateIndex(
                name: "IX_acumulados_pentada_FonteDadosId_Inicio",
                table: "acumulados_pentada",
                columns: new[] { "FonteDadosId", "Inicio" });

            migrationBuilder.CreateIndex(
                name: "IX_acumulados_pentada_LocalObservacaoId_FonteDadosId_Inicio",
                table: "acumulados_pentada",
                columns: new[] { "LocalObservacaoId", "FonteDadosId", "Inicio" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_climatologias_pentada_FonteDadosId",
                table: "climatologias_pentada",
                column: "FonteDadosId");

            migrationBuilder.CreateIndex(
                name: "IX_climatologias_pentada_LocalObservacaoId_FonteDadosId_Pentad~",
                table: "climatologias_pentada",
                columns: new[] { "LocalObservacaoId", "FonteDadosId", "PentadaDoAno", "AnoInicio", "AnoFim" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_trabalhos_segundo_plano_ChaveIdempotencia",
                table: "trabalhos_segundo_plano",
                column: "ChaveIdempotencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_trabalhos_segundo_plano_CreatedAt_Id",
                table: "trabalhos_segundo_plano",
                columns: new[] { "CreatedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_trabalhos_segundo_plano_Estado_BloqueadoAte",
                table: "trabalhos_segundo_plano",
                columns: new[] { "Estado", "BloqueadoAte" });

            migrationBuilder.CreateIndex(
                name: "IX_trabalhos_segundo_plano_Estado_ProximaTentativa",
                table: "trabalhos_segundo_plano",
                columns: new[] { "Estado", "ProximaTentativa" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "acumulados_pentada");

            migrationBuilder.DropTable(
                name: "climatologias_pentada");

            migrationBuilder.DropTable(
                name: "trabalhos_segundo_plano");

            migrationBuilder.DropIndex(
                name: "IX_observacoes_precipitacao_FonteDadosId_Inicio",
                table: "observacoes_precipitacao");

            migrationBuilder.DropIndex(
                name: "IX_observacoes_precipitacao_HashOrigem",
                table: "observacoes_precipitacao");

            migrationBuilder.DropIndex(
                name: "IX_observacoes_precipitacao_Inicio_brin",
                table: "observacoes_precipitacao");

            migrationBuilder.DropIndex(
                name: "IX_observacoes_precipitacao_LocalObservacaoId_FonteDadosId_Ini~",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "TamanhoBytes",
                table: "ficheiros_recebidos");

            migrationBuilder.DropColumn(
                name: "UsoPermitido",
                table: "ficheiros_recebidos");
        }
    }
}
