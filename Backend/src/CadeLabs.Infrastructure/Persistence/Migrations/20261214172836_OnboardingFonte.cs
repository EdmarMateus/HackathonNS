using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OnboardingFonte : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LoteImportacaoId",
                table: "observacoes_precipitacao",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "locais_observacao",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Validado"); // os locais que já existem (seed e ingestões anteriores) ficam validados

            migrationBuilder.AddColumn<string>(
                name: "Provincia",
                table: "locais_observacao",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MargemErroFonteId",
                table: "atribuicoes_fonte",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "camadas_geograficas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Origem = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    HashSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    GeoJson = table.Column<string>(type: "text", nullable: false),
                    NumeroPoligonos = table.Column<int>(type: "integer", nullable: false),
                    RecebidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RecebidoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_camadas_geograficas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "mapeamentos_fonte",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FonteDadosId = table.Column<Guid>(type: "uuid", nullable: false),
                    Versao = table.Column<int>(type: "integer", nullable: false),
                    Formato = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ConfigJson = table.Column<string>(type: "text", nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CriadoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mapeamentos_fonte", x => x.Id);
                    table.ForeignKey(
                        name: "FK_mapeamentos_fonte_fontes_dados_FonteDadosId",
                        column: x => x.FonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "margens_erro_fonte",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FonteDadosId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenciaFonteDadosId = table.Column<Guid>(type: "uuid", nullable: true),
                    Regiao = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Granularidade = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ViesMedioMm = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    EamMm = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    RmseMm = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    Correlacao = table.Column<decimal>(type: "numeric(6,4)", precision: 6, scale: 4, nullable: true),
                    N = table.Column<int>(type: "integer", nullable: false),
                    Referencia = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PeriodoReferenciaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodoReferenciaFim = table.Column<DateOnly>(type: "date", nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CompletudePct = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    NumeroPentadas = table.Column<int>(type: "integer", nullable: false),
                    Metodo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CalculadoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_margens_erro_fonte", x => x.Id);
                    table.ForeignKey(
                        name: "FK_margens_erro_fonte_fontes_dados_FonteDadosId",
                        column: x => x.FonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_margens_erro_fonte_fontes_dados_ReferenciaFonteDadosId",
                        column: x => x.ReferenciaFonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "parametros_actuariais",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Descricao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Unidade = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Escopo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    EscopoId = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Origem = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Justificacao = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Versao = table.Column<int>(type: "integer", nullable: false),
                    ValidoDe = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidoAte = table.Column<DateOnly>(type: "date", nullable: true),
                    AprovadoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    ReferenciaDocumento = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Incerteza = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Metodo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PeriodoInicio = table.Column<DateOnly>(type: "date", nullable: true),
                    PeriodoFim = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parametros_actuariais", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "lotes_importacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FonteDadosId = table.Column<Guid>(type: "uuid", nullable: false),
                    NomeFicheiro = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    HashSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TamanhoBytes = table.Column<long>(type: "bigint", nullable: false),
                    RecebidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RecebidoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    MapeamentoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RelatorioJson = table.Column<string>(type: "text", nullable: true),
                    ArmazenamentoRef = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lotes_importacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_lotes_importacao_fontes_dados_FonteDadosId",
                        column: x => x.FonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_lotes_importacao_mapeamentos_fonte_MapeamentoId",
                        column: x => x.MapeamentoId,
                        principalTable: "mapeamentos_fonte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_precipitacao_LoteImportacaoId",
                table: "observacoes_precipitacao",
                column: "LoteImportacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_atribuicoes_fonte_MargemErroFonteId",
                table: "atribuicoes_fonte",
                column: "MargemErroFonteId");

            migrationBuilder.CreateIndex(
                name: "IX_camadas_geograficas_HashSha256",
                table: "camadas_geograficas",
                column: "HashSha256",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_lotes_importacao_FonteDadosId_HashSha256",
                table: "lotes_importacao",
                columns: new[] { "FonteDadosId", "HashSha256" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_lotes_importacao_MapeamentoId",
                table: "lotes_importacao",
                column: "MapeamentoId");

            migrationBuilder.CreateIndex(
                name: "IX_mapeamentos_fonte_FonteDadosId_Versao",
                table: "mapeamentos_fonte",
                columns: new[] { "FonteDadosId", "Versao" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_margens_erro_fonte_FonteDadosId_Regiao_PeriodoReferenciaIni~",
                table: "margens_erro_fonte",
                columns: new[] { "FonteDadosId", "Regiao", "PeriodoReferenciaInicio", "PeriodoReferenciaFim" });

            migrationBuilder.CreateIndex(
                name: "IX_margens_erro_fonte_ReferenciaFonteDadosId",
                table: "margens_erro_fonte",
                column: "ReferenciaFonteDadosId");

            migrationBuilder.CreateIndex(
                name: "IX_parametros_actuariais_Codigo",
                table: "parametros_actuariais",
                column: "Codigo",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_atribuicoes_fonte_margens_erro_fonte_MargemErroFonteId",
                table: "atribuicoes_fonte",
                column: "MargemErroFonteId",
                principalTable: "margens_erro_fonte",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_observacoes_precipitacao_lotes_importacao_LoteImportacaoId",
                table: "observacoes_precipitacao",
                column: "LoteImportacaoId",
                principalTable: "lotes_importacao",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_atribuicoes_fonte_margens_erro_fonte_MargemErroFonteId",
                table: "atribuicoes_fonte");

            migrationBuilder.DropForeignKey(
                name: "FK_observacoes_precipitacao_lotes_importacao_LoteImportacaoId",
                table: "observacoes_precipitacao");

            migrationBuilder.DropTable(
                name: "camadas_geograficas");

            migrationBuilder.DropTable(
                name: "lotes_importacao");

            migrationBuilder.DropTable(
                name: "margens_erro_fonte");

            migrationBuilder.DropTable(
                name: "parametros_actuariais");

            migrationBuilder.DropTable(
                name: "mapeamentos_fonte");

            migrationBuilder.DropIndex(
                name: "IX_observacoes_precipitacao_LoteImportacaoId",
                table: "observacoes_precipitacao");

            migrationBuilder.DropIndex(
                name: "IX_atribuicoes_fonte_MargemErroFonteId",
                table: "atribuicoes_fonte");

            migrationBuilder.DropColumn(
                name: "LoteImportacaoId",
                table: "observacoes_precipitacao");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "locais_observacao");

            migrationBuilder.DropColumn(
                name: "Provincia",
                table: "locais_observacao");

            migrationBuilder.DropColumn(
                name: "MargemErroFonteId",
                table: "atribuicoes_fonte");
        }
    }
}
