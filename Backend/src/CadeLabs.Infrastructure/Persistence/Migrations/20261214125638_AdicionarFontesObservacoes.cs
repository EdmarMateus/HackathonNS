using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarFontesObservacoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ficheiros_recebidos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Contrato = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Conteudo = table.Column<byte[]>(type: "bytea", nullable: false),
                    RecebidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RecebidoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ficheiros_recebidos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "fontes_dados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Nome = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Papel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false),
                    ResolucaoTemporal = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Licenca = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CustoNota = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Justificacao = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fontes_dados", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "locais_observacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Codigo = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_locais_observacao", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "atribuicoes_fonte",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegiaoClimatica = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Provincia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FonteDadosId = table.Column<Guid>(type: "uuid", nullable: false),
                    Papel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Prioridade = table.Column<int>(type: "integer", nullable: false),
                    RegiaoValidada = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_atribuicoes_fonte", x => x.Id);
                    table.ForeignKey(
                        name: "FK_atribuicoes_fonte_fontes_dados_FonteDadosId",
                        column: x => x.FonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "versoes_conjunto_dados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FonteDadosId = table.Column<Guid>(type: "uuid", nullable: false),
                    Versao = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PublicadaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_versoes_conjunto_dados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_versoes_conjunto_dados_fontes_dados_FonteDadosId",
                        column: x => x.FonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "observacoes_precipitacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FonteDadosId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    LocalObservacaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    Fim = table.Column<DateOnly>(type: "date", nullable: false),
                    Granularidade = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Milimetros = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    Qualidade = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IngeridaEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HashOrigem = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_observacoes_precipitacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_observacoes_precipitacao_fontes_dados_FonteDadosId",
                        column: x => x.FonteDadosId,
                        principalTable: "fontes_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_observacoes_precipitacao_locais_observacao_LocalObservacaoId",
                        column: x => x.LocalObservacaoId,
                        principalTable: "locais_observacao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_observacoes_precipitacao_versoes_conjunto_dados_VersaoId",
                        column: x => x.VersaoId,
                        principalTable: "versoes_conjunto_dados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_atribuicoes_fonte_FonteDadosId",
                table: "atribuicoes_fonte",
                column: "FonteDadosId");

            migrationBuilder.CreateIndex(
                name: "IX_atribuicoes_fonte_Provincia_FonteDadosId_Papel",
                table: "atribuicoes_fonte",
                columns: new[] { "Provincia", "FonteDadosId", "Papel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ficheiros_recebidos_Hash",
                table: "ficheiros_recebidos",
                column: "Hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fontes_dados_Codigo",
                table: "fontes_dados",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_locais_observacao_Codigo",
                table: "locais_observacao",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_precipitacao_FonteDadosId_VersaoId_LocalObserva~",
                table: "observacoes_precipitacao",
                columns: new[] { "FonteDadosId", "VersaoId", "LocalObservacaoId", "Inicio", "Fim" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_precipitacao_LocalObservacaoId_Inicio",
                table: "observacoes_precipitacao",
                columns: new[] { "LocalObservacaoId", "Inicio" });

            migrationBuilder.CreateIndex(
                name: "IX_observacoes_precipitacao_VersaoId",
                table: "observacoes_precipitacao",
                column: "VersaoId");

            migrationBuilder.CreateIndex(
                name: "IX_versoes_conjunto_dados_FonteDadosId_Versao",
                table: "versoes_conjunto_dados",
                columns: new[] { "FonteDadosId", "Versao" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "atribuicoes_fonte");

            migrationBuilder.DropTable(
                name: "ficheiros_recebidos");

            migrationBuilder.DropTable(
                name: "observacoes_precipitacao");

            migrationBuilder.DropTable(
                name: "locais_observacao");

            migrationBuilder.DropTable(
                name: "versoes_conjunto_dados");

            migrationBuilder.DropTable(
                name: "fontes_dados");
        }
    }
}
