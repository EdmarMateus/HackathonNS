using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarCoberturaNacional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_produtos_seguro_cultura_activo",
                table: "produtos_seguro");

            migrationBuilder.AddColumn<decimal>(
                name: "RaioMaximoEstacaoKm",
                table: "produtos_seguro",
                type: "numeric(6,2)",
                precision: 6,
                scale: 2,
                nullable: false,
                defaultValue: 30m);

            migrationBuilder.AddColumn<string>(
                name: "RegiaoCodigo",
                table: "produtos_seguro",
                type: "character varying(4)",
                maxLength: 4,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<decimal>(
                name: "AreaHectares",
                table: "parcelas",
                type: "numeric(14,4)",
                precision: 14,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(12,2)",
                oldPrecision: 12,
                oldScale: 2);

            migrationBuilder.AddColumn<string>(
                name: "AreaUnidade",
                table: "parcelas",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Ha");

            migrationBuilder.AddColumn<decimal>(
                name: "AreaValorOriginal",
                table: "parcelas",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "AreaHectares",
                table: "fazendas",
                type: "numeric(14,4)",
                precision: 14,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(12,2)",
                oldPrecision: 12,
                oldScale: 2);

            migrationBuilder.AddColumn<string>(
                name: "AreaUnidade",
                table: "fazendas",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Ha");

            migrationBuilder.AddColumn<decimal>(
                name: "AreaValorOriginal",
                table: "fazendas",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Indice",
                table: "fases_cobertura",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "AcumuladaMm");

            migrationBuilder.AddColumn<string>(
                name: "Codigo",
                table: "estacoes_meteorologicas",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Demo",
                table: "estacoes_meteorologicas",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Tipo",
                table: "estacoes_meteorologicas",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Estacao");

            migrationBuilder.AddColumn<string>(
                name: "MotivoPrioridade",
                table: "casos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Cultura",
                table: "apolices",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "DistanciaFonteKm",
                table: "apolices",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FonteTipo",
                table: "apolices",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LocalizacaoAproximada",
                table: "apolices",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ParcelaCulturaId",
                table: "apolices",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegiaoCodigo",
                table: "apolices",
                type: "character varying(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "parcela_culturas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ParcelaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cultura = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Campanha = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    PercentagemArea = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parcela_culturas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_parcela_culturas_parcelas_ParcelaId",
                        column: x => x.ParcelaId,
                        principalTable: "parcelas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Dados (só INSERT): cada parcela existente passa a ter a sua cultura a 100% na campanha em que foi criada
            // (campanha de 1/Ago a 31/Jul). O campo antigo parcelas."Cultura" não é apagado.
            migrationBuilder.Sql("""
                INSERT INTO parcela_culturas ("Id", "ParcelaId", "Cultura", "Campanha", "PercentagemArea", "CreatedAt")
                SELECT gen_random_uuid(), p."Id", p."Cultura",
                       CASE WHEN EXTRACT(MONTH FROM p."CreatedAt") >= 8
                            THEN EXTRACT(YEAR FROM p."CreatedAt")::int || '/' || (EXTRACT(YEAR FROM p."CreatedAt")::int + 1)
                            ELSE (EXTRACT(YEAR FROM p."CreatedAt")::int - 1) || '/' || EXTRACT(YEAR FROM p."CreatedAt")::int END,
                       100, NOW()
                FROM parcelas p
                WHERE NOT EXISTS (SELECT 1 FROM parcela_culturas pc WHERE pc."ParcelaId" = p."Id");
                """);

            // O índice antigo "uma versão activa por cultura" é substituído (DropIndex no início) por
            // "uma versão activa por cultura e região". Com RegiaoCodigo = '' (todos os produtos existentes) a regra é a mesma.
            migrationBuilder.CreateIndex(
                name: "ux_produtos_seguro_cultura_regiao_activo",
                table: "produtos_seguro",
                columns: new[] { "Cultura", "RegiaoCodigo" },
                unique: true,
                filter: "\"Activo\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_estacoes_meteorologicas_Codigo",
                table: "estacoes_meteorologicas",
                column: "Codigo",
                unique: true,
                filter: "\"Codigo\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_estacoes_meteorologicas_Tipo",
                table: "estacoes_meteorologicas",
                column: "Tipo");

            migrationBuilder.CreateIndex(
                name: "IX_apolices_ParcelaCulturaId",
                table: "apolices",
                column: "ParcelaCulturaId");

            migrationBuilder.CreateIndex(
                name: "IX_parcela_culturas_ParcelaId_Campanha_Cultura",
                table: "parcela_culturas",
                columns: new[] { "ParcelaId", "Campanha", "Cultura" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_apolices_parcela_culturas_ParcelaCulturaId",
                table: "apolices",
                column: "ParcelaCulturaId",
                principalTable: "parcela_culturas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_apolices_parcela_culturas_ParcelaCulturaId",
                table: "apolices");

            migrationBuilder.DropTable(
                name: "parcela_culturas");

            migrationBuilder.DropIndex(
                name: "ux_produtos_seguro_cultura_regiao_activo",
                table: "produtos_seguro");

            migrationBuilder.DropIndex(
                name: "IX_estacoes_meteorologicas_Codigo",
                table: "estacoes_meteorologicas");

            migrationBuilder.DropIndex(
                name: "IX_estacoes_meteorologicas_Tipo",
                table: "estacoes_meteorologicas");

            migrationBuilder.DropIndex(
                name: "IX_apolices_ParcelaCulturaId",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "RaioMaximoEstacaoKm",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "RegiaoCodigo",
                table: "produtos_seguro");

            migrationBuilder.DropColumn(
                name: "AreaUnidade",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "AreaValorOriginal",
                table: "parcelas");

            migrationBuilder.DropColumn(
                name: "AreaUnidade",
                table: "fazendas");

            migrationBuilder.DropColumn(
                name: "AreaValorOriginal",
                table: "fazendas");

            migrationBuilder.DropColumn(
                name: "Indice",
                table: "fases_cobertura");

            migrationBuilder.DropColumn(
                name: "Codigo",
                table: "estacoes_meteorologicas");

            migrationBuilder.DropColumn(
                name: "Demo",
                table: "estacoes_meteorologicas");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "estacoes_meteorologicas");

            migrationBuilder.DropColumn(
                name: "MotivoPrioridade",
                table: "casos");

            migrationBuilder.DropColumn(
                name: "Cultura",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "DistanciaFonteKm",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "FonteTipo",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "LocalizacaoAproximada",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "ParcelaCulturaId",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "RegiaoCodigo",
                table: "apolices");

            migrationBuilder.AlterColumn<decimal>(
                name: "AreaHectares",
                table: "parcelas",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(14,4)",
                oldPrecision: 14,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "AreaHectares",
                table: "fazendas",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(14,4)",
                oldPrecision: 14,
                oldScale: 4);

            migrationBuilder.CreateIndex(
                name: "ux_produtos_seguro_cultura_activo",
                table: "produtos_seguro",
                column: "Cultura",
                unique: true,
                filter: "\"Activo\" = TRUE");
        }
    }
}
