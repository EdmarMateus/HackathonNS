using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaineisReferenciasCampo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Referencia",
                table: "propostas",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Metodo",
                table: "pagamentos_premio",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenciaPagamento",
                table: "pagamentos_premio",
                type: "character varying(9)",
                maxLength: 9,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CasoId",
                table: "missoes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CheckInDistanciaM",
                table: "missoes",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CheckInEm",
                table: "missoes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "CheckInForaDoRaio",
                table: "missoes",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CheckInLatitude",
                table: "missoes",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CheckInLongitude",
                table: "missoes",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CheckInPrecisaoM",
                table: "missoes",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataProposta",
                table: "missoes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EstadoRelatorio",
                table: "missoes",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EstadoVisita",
                table: "missoes",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoVisita",
                table: "missoes",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Objectivo",
                table: "missoes",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PreparacaoEm",
                table: "missoes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreparacaoJson",
                table: "missoes",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Referencia",
                table: "missoes",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RelatorioAprovadoEm",
                table: "missoes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RelatorioAprovadoPor",
                table: "missoes",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Consenso",
                table: "eventos_sinistro",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Referencia",
                table: "eventos_sinistro",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssuntoCodigo",
                table: "casos",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Classificacao",
                table: "casos",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PrazoResposta",
                table: "casos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Referencia",
                table: "casos",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmetidoEm",
                table: "casos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TriadoEm",
                table: "casos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TriadoPor",
                table: "casos",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Referencia",
                table: "apolices",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "anexos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Dono = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DonoId = table.Column<Guid>(type: "uuid", nullable: false),
                    NomeFicheiro = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TipoConteudo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Tamanho = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Conteudo = table.Column<byte[]>(type: "bytea", nullable: false),
                    Legenda = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CapturadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Latitude = table.Column<double>(type: "double precision", nullable: true),
                    Longitude = table.Column<double>(type: "double precision", nullable: true),
                    CarregadoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CarregadoPorSub = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_anexos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "chaves_idempotencia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Ambito = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    Chave = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    HashCorpo = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Concluida = table.Column<bool>(type: "boolean", nullable: false),
                    StatusCode = table.Column<int>(type: "integer", nullable: false),
                    CorpoResposta = table.Column<string>(type: "text", nullable: true),
                    TipoConteudo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ActorSub = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ExpiraEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chaves_idempotencia", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "complementos_missao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MissaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersaoRevista = table.Column<int>(type: "integer", nullable: false),
                    Aprovado = table.Column<bool>(type: "boolean", nullable: false),
                    Texto = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    RevistoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    RevistoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RespondidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VersaoResposta = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_complementos_missao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_complementos_missao_missoes_MissaoId",
                        column: x => x.MissaoId,
                        principalTable: "missoes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pagamentos_indemnizacao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Referencia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    EventoSinistroId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApoliceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ValorObservado = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Limite = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    RegraAplicada = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    VersaoProduto = table.Column<int>(type: "integer", nullable: false),
                    CriadoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    CriadoPorSub = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DecididoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    DecididoPorSub = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    AutorizadoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    AutorizadoPorSub = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    AutorizadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EnviadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RecebidoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RejeitadoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    RejeitadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MotivoRejeicao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    MotivoExcepcao = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pagamentos_indemnizacao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pagamentos_indemnizacao_apolices_ApoliceId",
                        column: x => x.ApoliceId,
                        principalTable: "apolices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pagamentos_indemnizacao_eventos_sinistro_EventoSinistroId",
                        column: x => x.EventoSinistroId,
                        principalTable: "eventos_sinistro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "relatorios_missao",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MissaoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Versao = table.Column<int>(type: "integer", nullable: false),
                    FaseCultura = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ExtensaoDanosPct = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    CausaProvavel = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Observacoes = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    Recomendacao = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    EnviadoEm = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EnviadoPor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    ComplementoId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_relatorios_missao", x => x.Id);
                    table.ForeignKey(
                        name: "FK_relatorios_missao_missoes_MissaoId",
                        column: x => x.MissaoId,
                        principalTable: "missoes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sequencias_referencia",
                columns: table => new
                {
                    Tipo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Ano = table.Column<int>(type: "integer", nullable: false),
                    Valor = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sequencias_referencia", x => new { x.Tipo, x.Ano });
                });

            migrationBuilder.CreateIndex(
                name: "IX_propostas_Estado_CotadaEm",
                table: "propostas",
                columns: new[] { "Estado", "CotadaEm" });

            migrationBuilder.CreateIndex(
                name: "IX_propostas_Referencia",
                table: "propostas",
                column: "Referencia",
                unique: true,
                filter: "\"Referencia\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_pagamentos_premio_ReferenciaPagamento",
                table: "pagamentos_premio",
                column: "ReferenciaPagamento",
                unique: true,
                filter: "\"ReferenciaPagamento\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_missoes_CasoId",
                table: "missoes",
                column: "CasoId");

            migrationBuilder.CreateIndex(
                name: "IX_missoes_Referencia",
                table: "missoes",
                column: "Referencia",
                unique: true,
                filter: "\"Referencia\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_eventos_sinistro_Referencia",
                table: "eventos_sinistro",
                column: "Referencia",
                unique: true,
                filter: "\"Referencia\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_casos_Estado_PrazoResposta",
                table: "casos",
                columns: new[] { "Estado", "PrazoResposta" });

            migrationBuilder.CreateIndex(
                name: "IX_casos_Referencia",
                table: "casos",
                column: "Referencia",
                unique: true,
                filter: "\"Referencia\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_apolices_Estado_DataSementeira",
                table: "apolices",
                columns: new[] { "Estado", "DataSementeira" });

            migrationBuilder.CreateIndex(
                name: "IX_apolices_Referencia",
                table: "apolices",
                column: "Referencia",
                unique: true,
                filter: "\"Referencia\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_anexos_Dono_DonoId",
                table: "anexos",
                columns: new[] { "Dono", "DonoId" });

            migrationBuilder.CreateIndex(
                name: "IX_anexos_Dono_DonoId_Sha256",
                table: "anexos",
                columns: new[] { "Dono", "DonoId", "Sha256" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_chaves_idempotencia_Ambito_Chave",
                table: "chaves_idempotencia",
                columns: new[] { "Ambito", "Chave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_chaves_idempotencia_ExpiraEm",
                table: "chaves_idempotencia",
                column: "ExpiraEm");

            migrationBuilder.CreateIndex(
                name: "IX_complementos_missao_MissaoId_RevistoEm",
                table: "complementos_missao",
                columns: new[] { "MissaoId", "RevistoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_pagamentos_indemnizacao_ApoliceId",
                table: "pagamentos_indemnizacao",
                column: "ApoliceId");

            migrationBuilder.CreateIndex(
                name: "IX_pagamentos_indemnizacao_Estado_CreatedAt",
                table: "pagamentos_indemnizacao",
                columns: new[] { "Estado", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_pagamentos_indemnizacao_EventoSinistroId",
                table: "pagamentos_indemnizacao",
                column: "EventoSinistroId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pagamentos_indemnizacao_Referencia",
                table: "pagamentos_indemnizacao",
                column: "Referencia",
                unique: true,
                filter: "\"Referencia\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_relatorios_missao_MissaoId_Versao",
                table: "relatorios_missao",
                columns: new[] { "MissaoId", "Versao" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_missoes_casos_CasoId",
                table: "missoes",
                column: "CasoId",
                principalTable: "casos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        
            // ---- Preenchimento idempotente (só linhas com Referencia nula; corre de novo sem efeito) ----

            // Proposta: PROP-AAAA-NNNN pelo ano de criação, a seguir ao maior já atribuído nesse ano.
            migrationBuilder.Sql(@"
WITH mx AS (
    SELECT split_part(""Referencia"", '-', 2)::int AS ano, MAX(split_part(""Referencia"", '-', 3)::bigint) AS m
    FROM propostas WHERE ""Referencia"" ~ '^PROP-[0-9]{4}-[0-9]+$' GROUP BY 1),
nv AS (
    SELECT ""Id"", EXTRACT(YEAR FROM ""CreatedAt"")::int AS ano,
           ROW_NUMBER() OVER (PARTITION BY EXTRACT(YEAR FROM ""CreatedAt"") ORDER BY ""CreatedAt"", ""Id"") AS rn
    FROM propostas WHERE ""Referencia"" IS NULL)
UPDATE propostas t SET ""Referencia"" = 'PROP-' || nv.ano || '-' || CASE WHEN length(((COALESCE(mx.m, 0) + nv.rn))::text) >= 4 THEN ((COALESCE(mx.m, 0) + nv.rn))::text ELSE lpad(((COALESCE(mx.m, 0) + nv.rn))::text, 4, '0') END
FROM nv LEFT JOIN mx ON mx.ano = nv.ano WHERE t.""Id"" = nv.""Id"";
INSERT INTO sequencias_referencia (""Tipo"", ""Ano"", ""Valor"")
SELECT 'Proposta', split_part(""Referencia"", '-', 2)::int, MAX(split_part(""Referencia"", '-', 3)::bigint)
FROM propostas WHERE ""Referencia"" ~ '^PROP-[0-9]{4}-[0-9]+$' GROUP BY 2
ON CONFLICT (""Tipo"", ""Ano"") DO UPDATE SET ""Valor"" = GREATEST(sequencias_referencia.""Valor"", EXCLUDED.""Valor"");");

            // Apolice: AGP-AAAA-NNNNN pelo ano de criação, a seguir ao maior já atribuído nesse ano.
            migrationBuilder.Sql(@"
WITH mx AS (
    SELECT split_part(""Referencia"", '-', 2)::int AS ano, MAX(split_part(""Referencia"", '-', 3)::bigint) AS m
    FROM apolices WHERE ""Referencia"" ~ '^AGP-[0-9]{4}-[0-9]+$' GROUP BY 1),
nv AS (
    SELECT ""Id"", EXTRACT(YEAR FROM ""CreatedAt"")::int AS ano,
           ROW_NUMBER() OVER (PARTITION BY EXTRACT(YEAR FROM ""CreatedAt"") ORDER BY ""CreatedAt"", ""Id"") AS rn
    FROM apolices WHERE ""Referencia"" IS NULL)
UPDATE apolices t SET ""Referencia"" = 'AGP-' || nv.ano || '-' || CASE WHEN length(((COALESCE(mx.m, 0) + nv.rn))::text) >= 5 THEN ((COALESCE(mx.m, 0) + nv.rn))::text ELSE lpad(((COALESCE(mx.m, 0) + nv.rn))::text, 5, '0') END
FROM nv LEFT JOIN mx ON mx.ano = nv.ano WHERE t.""Id"" = nv.""Id"";
INSERT INTO sequencias_referencia (""Tipo"", ""Ano"", ""Valor"")
SELECT 'Apolice', split_part(""Referencia"", '-', 2)::int, MAX(split_part(""Referencia"", '-', 3)::bigint)
FROM apolices WHERE ""Referencia"" ~ '^AGP-[0-9]{4}-[0-9]+$' GROUP BY 2
ON CONFLICT (""Tipo"", ""Ano"") DO UPDATE SET ""Valor"" = GREATEST(sequencias_referencia.""Valor"", EXCLUDED.""Valor"");");

            // EventoSinistro: EVT-NNN, a seguir ao maior já atribuído.
            migrationBuilder.Sql(@"
WITH mx AS (
    SELECT MAX(split_part(""Referencia"", '-', 2)::bigint) AS m FROM eventos_sinistro WHERE ""Referencia"" ~ '^EVT-[0-9]+$'),
nv AS (
    SELECT ""Id"", ROW_NUMBER() OVER (ORDER BY ""CreatedAt"", ""Id"") AS rn FROM eventos_sinistro WHERE ""Referencia"" IS NULL)
UPDATE eventos_sinistro t SET ""Referencia"" = 'EVT-' || CASE WHEN length(((COALESCE(mx.m, 0) + nv.rn))::text) >= 3 THEN ((COALESCE(mx.m, 0) + nv.rn))::text ELSE lpad(((COALESCE(mx.m, 0) + nv.rn))::text, 3, '0') END
FROM nv CROSS JOIN mx WHERE t.""Id"" = nv.""Id"";
INSERT INTO sequencias_referencia (""Tipo"", ""Ano"", ""Valor"")
SELECT 'EventoSinistro', 0, MAX(split_part(""Referencia"", '-', 2)::bigint) FROM eventos_sinistro WHERE ""Referencia"" ~ '^EVT-[0-9]+$'
HAVING COUNT(*) > 0
ON CONFLICT (""Tipo"", ""Ano"") DO UPDATE SET ""Valor"" = GREATEST(sequencias_referencia.""Valor"", EXCLUDED.""Valor"");");

            // Missao: MS-NNN, a seguir ao maior já atribuído.
            migrationBuilder.Sql(@"
WITH mx AS (
    SELECT MAX(split_part(""Referencia"", '-', 2)::bigint) AS m FROM missoes WHERE ""Referencia"" ~ '^MS-[0-9]+$'),
nv AS (
    SELECT ""Id"", ROW_NUMBER() OVER (ORDER BY ""CreatedAt"", ""Id"") AS rn FROM missoes WHERE ""Referencia"" IS NULL)
UPDATE missoes t SET ""Referencia"" = 'MS-' || CASE WHEN length(((COALESCE(mx.m, 0) + nv.rn))::text) >= 3 THEN ((COALESCE(mx.m, 0) + nv.rn))::text ELSE lpad(((COALESCE(mx.m, 0) + nv.rn))::text, 3, '0') END
FROM nv CROSS JOIN mx WHERE t.""Id"" = nv.""Id"";
INSERT INTO sequencias_referencia (""Tipo"", ""Ano"", ""Valor"")
SELECT 'Missao', 0, MAX(split_part(""Referencia"", '-', 2)::bigint) FROM missoes WHERE ""Referencia"" ~ '^MS-[0-9]+$'
HAVING COUNT(*) > 0
ON CONFLICT (""Tipo"", ""Ano"") DO UPDATE SET ""Valor"" = GREATEST(sequencias_referencia.""Valor"", EXCLUDED.""Valor"");");

            // Caso: a referência é o número que já tem (PR-NNNN); o contador continua a partir da maior sequência.
            migrationBuilder.Sql(@"
UPDATE casos SET ""Referencia"" = ""Numero"" WHERE ""Referencia"" IS NULL AND ""Numero"" IS NOT NULL AND ""Numero"" <> ''
    AND NOT EXISTS (SELECT 1 FROM casos c2 WHERE c2.""Referencia"" = casos.""Numero"");
INSERT INTO sequencias_referencia (""Tipo"", ""Ano"", ""Valor"")
SELECT 'Caso', 0, MAX(""Sequencia"") FROM casos HAVING COUNT(*) > 0
ON CONFLICT (""Tipo"", ""Ano"") DO UPDATE SET ""Valor"" = GREATEST(sequencias_referencia.""Valor"", EXCLUDED.""Valor"");");

            // Cobrança do prémio: referência de pagamento de 9 dígitos (500000000 + n) para as que ainda não a têm.
            migrationBuilder.Sql(@"
WITH mx AS (
    SELECT MAX(""ReferenciaPagamento""::bigint - 500000000) AS m FROM pagamentos_premio WHERE ""ReferenciaPagamento"" ~ '^5[0-9]{8}$'),
nv AS (
    SELECT ""Id"", ROW_NUMBER() OVER (ORDER BY ""CreatedAt"", ""Id"") AS rn FROM pagamentos_premio WHERE ""ReferenciaPagamento"" IS NULL)
UPDATE pagamentos_premio t SET ""ReferenciaPagamento"" = (500000000 + COALESCE(mx.m, 0) + nv.rn)::text
FROM nv CROSS JOIN mx WHERE t.""Id"" = nv.""Id"";
INSERT INTO sequencias_referencia (""Tipo"", ""Ano"", ""Valor"")
SELECT 'ReferenciaPagamentoPremio', 0, MAX(""ReferenciaPagamento""::bigint - 500000000) FROM pagamentos_premio
WHERE ""ReferenciaPagamento"" ~ '^5[0-9]{8}$' HAVING COUNT(*) > 0
ON CONFLICT (""Tipo"", ""Ano"") DO UPDATE SET ""Valor"" = GREATEST(sequencias_referencia.""Valor"", EXCLUDED.""Valor"");");

            // Consenso do evento: o que já estava nas entradas do cálculo (número ou nome do enum).
            migrationBuilder.Sql(@"
UPDATE eventos_sinistro SET ""Consenso"" = CASE (""EntradasJson""::jsonb ->> 'consenso')
        WHEN '1' THEN 'Concordante' WHEN 'Concordante' THEN 'Concordante'
        WHEN '2' THEN 'Divergente' WHEN 'Divergente' THEN 'Divergente'
        WHEN '3' THEN 'Preliminar' WHEN 'Preliminar' THEN 'Preliminar' END
WHERE ""Consenso"" IS NULL AND ""EntradasJson"" LIKE '{%}' AND (""EntradasJson""::jsonb ? 'consenso');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_missoes_casos_CasoId",
                table: "missoes");

            migrationBuilder.DropTable(
                name: "anexos");

            migrationBuilder.DropTable(
                name: "chaves_idempotencia");

            migrationBuilder.DropTable(
                name: "complementos_missao");

            migrationBuilder.DropTable(
                name: "pagamentos_indemnizacao");

            migrationBuilder.DropTable(
                name: "relatorios_missao");

            migrationBuilder.DropTable(
                name: "sequencias_referencia");

            migrationBuilder.DropIndex(
                name: "IX_propostas_Estado_CotadaEm",
                table: "propostas");

            migrationBuilder.DropIndex(
                name: "IX_propostas_Referencia",
                table: "propostas");

            migrationBuilder.DropIndex(
                name: "IX_pagamentos_premio_ReferenciaPagamento",
                table: "pagamentos_premio");

            migrationBuilder.DropIndex(
                name: "IX_missoes_CasoId",
                table: "missoes");

            migrationBuilder.DropIndex(
                name: "IX_missoes_Referencia",
                table: "missoes");

            migrationBuilder.DropIndex(
                name: "IX_eventos_sinistro_Referencia",
                table: "eventos_sinistro");

            migrationBuilder.DropIndex(
                name: "IX_casos_Estado_PrazoResposta",
                table: "casos");

            migrationBuilder.DropIndex(
                name: "IX_casos_Referencia",
                table: "casos");

            migrationBuilder.DropIndex(
                name: "IX_apolices_Estado_DataSementeira",
                table: "apolices");

            migrationBuilder.DropIndex(
                name: "IX_apolices_Referencia",
                table: "apolices");

            migrationBuilder.DropColumn(
                name: "Referencia",
                table: "propostas");

            migrationBuilder.DropColumn(
                name: "Metodo",
                table: "pagamentos_premio");

            migrationBuilder.DropColumn(
                name: "ReferenciaPagamento",
                table: "pagamentos_premio");

            migrationBuilder.DropColumn(
                name: "CasoId",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "CheckInDistanciaM",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "CheckInEm",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "CheckInForaDoRaio",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "CheckInLatitude",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "CheckInLongitude",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "CheckInPrecisaoM",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "DataProposta",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "EstadoRelatorio",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "EstadoVisita",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "MotivoVisita",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "Objectivo",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "PreparacaoEm",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "PreparacaoJson",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "Referencia",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "RelatorioAprovadoEm",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "RelatorioAprovadoPor",
                table: "missoes");

            migrationBuilder.DropColumn(
                name: "Consenso",
                table: "eventos_sinistro");

            migrationBuilder.DropColumn(
                name: "Referencia",
                table: "eventos_sinistro");

            migrationBuilder.DropColumn(
                name: "AssuntoCodigo",
                table: "casos");

            migrationBuilder.DropColumn(
                name: "Classificacao",
                table: "casos");

            migrationBuilder.DropColumn(
                name: "PrazoResposta",
                table: "casos");

            migrationBuilder.DropColumn(
                name: "Referencia",
                table: "casos");

            migrationBuilder.DropColumn(
                name: "SubmetidoEm",
                table: "casos");

            migrationBuilder.DropColumn(
                name: "TriadoEm",
                table: "casos");

            migrationBuilder.DropColumn(
                name: "TriadoPor",
                table: "casos");

            migrationBuilder.DropColumn(
                name: "Referencia",
                table: "apolices");
        }
    }
}
