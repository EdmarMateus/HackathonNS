using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ImportacaoFicheiro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AjusteJson",
                table: "lotes_importacao",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoLocal",
                table: "lotes_importacao",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Municipio",
                table: "lotes_importacao",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PreviaEm",
                table: "lotes_importacao",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Provincia",
                table: "lotes_importacao",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Municipio",
                table: "locais_observacao",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MunicipioNormalizado",
                table: "locais_observacao",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrigemCoordenadas",
                table: "locais_observacao",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_locais_observacao_Provincia_MunicipioNormalizado",
                table: "locais_observacao",
                columns: new[] { "Provincia", "MunicipioNormalizado" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_locais_observacao_Provincia_MunicipioNormalizado",
                table: "locais_observacao");

            migrationBuilder.DropColumn(
                name: "AjusteJson",
                table: "lotes_importacao");

            migrationBuilder.DropColumn(
                name: "CodigoLocal",
                table: "lotes_importacao");

            migrationBuilder.DropColumn(
                name: "Municipio",
                table: "lotes_importacao");

            migrationBuilder.DropColumn(
                name: "PreviaEm",
                table: "lotes_importacao");

            migrationBuilder.DropColumn(
                name: "Provincia",
                table: "lotes_importacao");

            migrationBuilder.DropColumn(
                name: "Municipio",
                table: "locais_observacao");

            migrationBuilder.DropColumn(
                name: "MunicipioNormalizado",
                table: "locais_observacao");

            migrationBuilder.DropColumn(
                name: "OrigemCoordenadas",
                table: "locais_observacao");
        }
    }
}
