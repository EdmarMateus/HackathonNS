using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MotorAnexoA : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "avaliacoes_fase");

            migrationBuilder.DropTable(
                name: "fases_cobertura");

            migrationBuilder.DropColumn(
                name: "CapitalPorHectare",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "ImpostoPercentual",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "MargemPercentual",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "MinimoCoberturaDadosPercentual",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "PrazoAdesaoDiasAposSementeira",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "RaioMaximoEstacaoKm",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "TaxaPremio",
                table: "produtos_seguro");

            migrationBuilder.AddColumn<string>(
                name: "CelulaCodigo",
                table: "propostas",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CondicoesJson",
                table: "propostas",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<decimal>(
                name: "NormalMm",
                table: "propostas",
                type: "numeric(10,4)",
                precision: 10,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PeriodoFim",
                table: "propostas",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PeriodoInicio",
                table: "propostas",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProvinciaRisco",
                table: "propostas",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Risco",
                table: "produtos_seguro",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "SecaEExcesso",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldDefaultValue: "Seca");

            // Um só motor (Anexo A): o milho passa a cobrir seca e excesso; os produtos antigos deixam de se vender (os registos ficam).
            migrationBuilder.Sql("""
                UPDATE produtos_seguro SET "Activo" = false WHERE "Cultura" <> 'Milho' OR "Risco" = 'ExcessoChuva';
                UPDATE produtos_seguro SET "Risco" = 'SecaEExcesso' WHERE "Cultura" = 'Milho' AND "Risco" = 'Seca';
                """);

            migrationBuilder.AddColumn<decimal>(
                name: "AreaMedidaHa",
                table: "parcelas",
                type: "numeric(14,4)",
                precision: 14,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GeometriaGeoJson",
                table: "parcelas",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "parcelas",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "parcelas",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CelulaCodigo",
                table: "apolices",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CondicoesJson",
                table: "apolices",
                type: "text",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<decimal>(
                name: "NormalMm",
                table: "apolices",
                type: "numeric(10,4)",
                precision: 10,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PeriodoFim",
                table: "apolices",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PeriodoInicio",
                table: "apolices",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProvinciaRisco",
                table: "apolices",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "endossos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApoliceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Numero = table.Column<int>(type: "integer", nullable: false),
                    Motivo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    AlteracoesJson = table.Column<string>(type: "text", nullable: false),
                    RegistadoPor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RegistadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_endossos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_endossos_apolices_ApoliceId",
                        column: x => x.ApoliceId,
                        principalTable: "apolices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "riscos_localizacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenciaCodigo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    ReferenciaNome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ReferenciaTipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Provincia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Cultura = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Periodo = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    VersaoParametros = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    VersaoDados = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    PerdaEsperada = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    DesvioPadrao = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    Frequencia = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    NormalMm = table.Column<decimal>(type: "numeric(10,4)", precision: 10, scale: 4, nullable: true),
                    TaxaComercialPct = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: true),
                    CalculadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResultadoJson = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_riscos_localizacao", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_propostas_PeriodoInicio",
                table: "propostas",
                column: "PeriodoInicio");

            migrationBuilder.CreateIndex(
                name: "IX_apolices_PeriodoInicio",
                table: "apolices",
                column: "PeriodoInicio");

            migrationBuilder.CreateIndex(
                name: "IX_endossos_ApoliceId_Numero",
                table: "endossos",
                columns: new[] { "ApoliceId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_riscos_localizacao_ReferenciaCodigo_Cultura_Periodo_VersaoP~",
                table: "riscos_localizacao",
                columns: new[] { "ReferenciaCodigo", "Cultura", "Periodo", "VersaoParametros", "VersaoDados" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "endossos");

            migrationBuilder.DropTable(
                name: "riscos_localizacao");

            migrationBuilder.DropIndex(
                name: "IX_propostas_PeriodoInicio",
                table: "propostas");

            migrationBuilder.DropIndex(
                name: "IX_apolices_PeriodoInicio",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "CelulaCodigo",
                table: "propostas");

            migrationBuilder.DropColumn(
                name: "CondicoesJson",
                table: "propostas");

            migrationBuilder.DropColumn(
                name: "NormalMm",
                table: "propostas");

            migrationBuilder.DropColumn(
                name: "PeriodoFim",
                table: "propostas");

            migrationBuilder.DropColumn(
                name: "PeriodoInicio",
                table: "propostas");

            migrationBuilder.DropColumn(
                name: "ProvinciaRisco",
                table: "propostas");

            migrationBuilder.DropColumn(
                name: "AreaMedidaHa",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "GeometriaGeoJson",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "CelulaCodigo",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "CondicoesJson",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "NormalMm",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "PeriodoFim",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "PeriodoInicio",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "ProvinciaRisco",
                table: "apolices");

            migrationBuilder.AlterColumn<string>(
                name: "Risco",
                table: "produtos_seguro",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Seca",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldDefaultValue: "SecaEExcesso");

            migrationBuilder.AddColumn<decimal>(
                name: "CapitalPorHectare",
                table: "produtos_seguro",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ImpostoPercentual",
                table: "produtos_seguro",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MargemPercentual",
                table: "produtos_seguro",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimoCoberturaDadosPercentual",
                table: "produtos_seguro",
                type: "numeric(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0.80m);

            migrationBuilder.AddColumn<int>(
                name: "PrazoAdesaoDiasAposSementeira",
                table: "produtos_seguro",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "RaioMaximoEstacaoKm",
                table: "produtos_seguro",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: false,
                defaultValue: 30m);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxaPremio",
                table: "produtos_seguro",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "fases_cobertura",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DiaFim = table.Column<int>(type: "integer", nullable: false),
                    DiaInicio = table.Column<int>(type: "integer", nullable: false),
                    GatilhoMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    Indice = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "AcumuladaMm"),
                    Nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PesoCapital = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    ProdutoId = table.Column<Guid>(type: "uuid", nullable: false),
                    SaidaMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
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
                name: "avaliacoes_fase",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AcumuladoMm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    ApoliceId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DiasComDados = table.Column<int>(type: "integer", nullable: false),
                    DiasJanela = table.Column<int>(type: "integer", nullable: false),
                    Estado = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Explicacao = table.Column<string>(type: "text", nullable: false),
                    FaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    PassosJson = table.Column<string>(type: "text", nullable: false),
                    Severidade = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ValorCalculado = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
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
                name: "IX_avaliacoes_fase_ApoliceId_FaseId",
                table: "avaliacoes_fase",
                columns: new[] { "ApoliceId", "FaseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_avaliacoes_fase_FaseId",
                table: "avaliacoes_fase",
                column: "FaseId");

            migrationBuilder.CreateIndex(
                name: "IX_fases_cobertura_ProdutoId_Nome",
                table: "fases_cobertura",
                columns: new[] { "ProdutoId", "Nome" },
                unique: true);
        }
    }
}
