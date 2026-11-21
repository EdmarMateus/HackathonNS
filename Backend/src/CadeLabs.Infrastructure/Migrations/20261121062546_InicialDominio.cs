using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CadeLabs.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InicialDominio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "agricultores",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    telefone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agricultores", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "produtos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    codigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    nome = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    descricao = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    tipo_risco = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    estado = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    regras_json = table.Column<string>(type: "jsonb", nullable: false),
                    versao_regras = table.Column<int>(type: "integer", nullable: false),
                    componentes_premio_json = table.Column<string>(type: "jsonb", nullable: false),
                    fornecedor_principal = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    fornecedor_confirmacao = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    regiao_json = table.Column<string>(type: "jsonb", nullable: false),
                    capital_minimo_aoa = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    capital_maximo_aoa = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    texto_condicoes = table.Column<string>(type: "character varying(12000)", maxLength: 12000, nullable: false),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_produtos", x => x.id);
                    table.CheckConstraint("ck_produtos_capital", "capital_minimo_aoa >= 0 AND capital_maximo_aoa >= capital_minimo_aoa");
                    table.CheckConstraint("ck_produtos_versao_regras", "versao_regras > 0");
                });

            migrationBuilder.CreateTable(
                name: "notificacoes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    agricultor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    canal = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    assunto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    conteudo = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    estado = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    criada_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    enviada_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lida_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notificacoes", x => x.id);
                    table.ForeignKey(
                        name: "FK_notificacoes_agricultores_agricultor_id",
                        column: x => x.agricultor_id,
                        principalTable: "agricultores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "parcelas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    agricultor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    area_hectares = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    latitude = table.Column<decimal>(type: "numeric(10,7)", precision: 10, scale: 7, nullable: false),
                    longitude = table.Column<decimal>(type: "numeric(10,7)", precision: 10, scale: 7, nullable: false),
                    criada_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parcelas", x => x.id);
                    table.CheckConstraint("ck_parcelas_area_positiva", "area_hectares > 0");
                    table.CheckConstraint("ck_parcelas_latitude", "latitude >= -90 AND latitude <= 90");
                    table.CheckConstraint("ck_parcelas_longitude", "longitude >= -180 AND longitude < 180");
                    table.ForeignKey(
                        name: "FK_parcelas_agricultores_agricultor_id",
                        column: x => x.agricultor_id,
                        principalTable: "agricultores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "utilizadores",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    agricultor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    nome = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    hash_senha = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    perfil = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_utilizadores", x => x.id);
                    table.ForeignKey(
                        name: "FK_utilizadores_agricultores_agricultor_id",
                        column: x => x.agricultor_id,
                        principalTable: "agricultores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "campanhas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    parcela_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produto_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nome = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    cultura = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    sistema_producao = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    data_plantio = table.Column<DateOnly>(type: "date", nullable: false),
                    data_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    data_fim = table.Column<DateOnly>(type: "date", nullable: false),
                    estado = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    criada_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_campanhas", x => x.id);
                    table.CheckConstraint("ck_campanhas_periodo", "data_inicio <= data_fim");
                    table.ForeignKey(
                        name: "FK_campanhas_parcelas_parcela_id",
                        column: x => x.parcela_id,
                        principalTable: "parcelas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_campanhas_produtos_produto_id",
                        column: x => x.produto_id,
                        principalTable: "produtos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "observacoes_climaticas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    parcela_id = table.Column<Guid>(type: "uuid", nullable: true),
                    fonte = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    versao_dataset = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    indicador = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    latitude = table.Column<decimal>(type: "numeric(10,7)", precision: 10, scale: 7, nullable: false),
                    longitude = table.Column<decimal>(type: "numeric(10,7)", precision: 10, scale: 7, nullable: false),
                    inicio_periodo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    fim_periodo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    valor = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: true),
                    unidade = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    estado_finalizacao = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    valor_original = table.Column<decimal>(type: "numeric(18,8)", precision: 18, scale: 8, nullable: true),
                    unidade_original = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    checksum = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    qualidade = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    referencia_origem = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    recebida_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_observacoes_climaticas", x => x.id);
                    table.CheckConstraint("ck_observacoes_periodo", "inicio_periodo < fim_periodo");
                    table.ForeignKey(
                        name: "FK_observacoes_climaticas_parcelas_parcela_id",
                        column: x => x.parcela_id,
                        principalTable: "parcelas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "registos_auditoria",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    utilizador_id = table.Column<Guid>(type: "uuid", nullable: true),
                    accao = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    tipo_recurso = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    recurso_id = table.Column<Guid>(type: "uuid", nullable: false),
                    id_correlacao = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    detalhes_json = table.Column<string>(type: "jsonb", nullable: true),
                    ocorrido_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registos_auditoria", x => x.id);
                    table.ForeignKey(
                        name: "FK_registos_auditoria_utilizadores_utilizador_id",
                        column: x => x.utilizador_id,
                        principalTable: "utilizadores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "simulacoes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    agricultor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parcela_id = table.Column<Guid>(type: "uuid", nullable: false),
                    campanha_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produto_id = table.Column<Guid>(type: "uuid", nullable: false),
                    capital_aoa = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    taxa_premio_percentual = table.Column<decimal>(type: "numeric(9,4)", precision: 9, scale: 4, nullable: false),
                    premio_aoa = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    nivel_severidade = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    detalhe_json = table.Column<string>(type: "jsonb", nullable: false),
                    versao_regras = table.Column<int>(type: "integer", nullable: false),
                    aceite_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    versao_condicoes = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    premio_pago_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    referencia_pagamento_premio = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    criada_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expira_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_simulacoes", x => x.id);
                    table.ForeignKey(
                        name: "FK_simulacoes_agricultores_agricultor_id",
                        column: x => x.agricultor_id,
                        principalTable: "agricultores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_simulacoes_campanhas_campanha_id",
                        column: x => x.campanha_id,
                        principalTable: "campanhas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_simulacoes_parcelas_parcela_id",
                        column: x => x.parcela_id,
                        principalTable: "parcelas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_simulacoes_produtos_produto_id",
                        column: x => x.produto_id,
                        principalTable: "produtos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "apolices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    simulacao_id = table.Column<Guid>(type: "uuid", nullable: false),
                    agricultor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parcela_id = table.Column<Guid>(type: "uuid", nullable: false),
                    campanha_id = table.Column<Guid>(type: "uuid", nullable: false),
                    produto_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    estado = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    data_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    data_fim = table.Column<DateOnly>(type: "date", nullable: false),
                    janela_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    janela_fim = table.Column<DateOnly>(type: "date", nullable: false),
                    capital_aoa = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    premio_aoa = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    regras_snapshot_json = table.Column<string>(type: "jsonb", nullable: false),
                    hash_documento = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    emitida_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_apolices", x => x.id);
                    table.CheckConstraint("ck_apolices_periodo", "data_inicio <= data_fim AND janela_inicio <= janela_fim");
                    table.ForeignKey(
                        name: "FK_apolices_agricultores_agricultor_id",
                        column: x => x.agricultor_id,
                        principalTable: "agricultores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_apolices_campanhas_campanha_id",
                        column: x => x.campanha_id,
                        principalTable: "campanhas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_apolices_parcelas_parcela_id",
                        column: x => x.parcela_id,
                        principalTable: "parcelas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_apolices_produtos_produto_id",
                        column: x => x.produto_id,
                        principalTable: "produtos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_apolices_simulacoes_simulacao_id",
                        column: x => x.simulacao_id,
                        principalTable: "simulacoes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sinistros",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    apolice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo_risco = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    estado = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    nivel_severidade = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    inicio_periodo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    fim_periodo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    chave_idempotencia = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    acumulado_mm = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: true),
                    motivo = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    evidencia_json = table.Column<string>(type: "jsonb", nullable: false),
                    versao_regras = table.Column<int>(type: "integer", nullable: false),
                    valor_indemnizacao_aoa = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    registado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinistros", x => x.id);
                    table.CheckConstraint("ck_sinistros_periodo", "inicio_periodo < fim_periodo");
                    table.ForeignKey(
                        name: "FK_sinistros_apolices_apolice_id",
                        column: x => x.apolice_id,
                        principalTable: "apolices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "decisoes_operador",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sinistro_id = table.Column<Guid>(type: "uuid", nullable: false),
                    utilizador_id = table.Column<Guid>(type: "uuid", nullable: false),
                    accao = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    motivo = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    registada_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_decisoes_operador", x => x.id);
                    table.ForeignKey(
                        name: "FK_decisoes_operador_sinistros_sinistro_id",
                        column: x => x.sinistro_id,
                        principalTable: "sinistros",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_decisoes_operador_utilizadores_utilizador_id",
                        column: x => x.utilizador_id,
                        principalTable: "utilizadores",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pagamentos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    apolice_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sinistro_id = table.Column<Guid>(type: "uuid", nullable: true),
                    tipo = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    estado = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    chave_idempotencia = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    valor_aoa = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    referencia_fornecedor = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    criado_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    pago_em = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pagamentos", x => x.id);
                    table.CheckConstraint("ck_pagamentos_valor_positivo", "valor_aoa > 0");
                    table.ForeignKey(
                        name: "FK_pagamentos_apolices_apolice_id",
                        column: x => x.apolice_id,
                        principalTable: "apolices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pagamentos_sinistros_sinistro_id",
                        column: x => x.sinistro_id,
                        principalTable: "sinistros",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_agricultores_criado_em_id",
                table: "agricultores",
                columns: new[] { "criado_em", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_apolices_agricultor_id",
                table: "apolices",
                column: "agricultor_id");

            migrationBuilder.CreateIndex(
                name: "IX_apolices_campanha_id",
                table: "apolices",
                column: "campanha_id");

            migrationBuilder.CreateIndex(
                name: "IX_apolices_parcela_id",
                table: "apolices",
                column: "parcela_id");

            migrationBuilder.CreateIndex(
                name: "IX_apolices_produto_id",
                table: "apolices",
                column: "produto_id");

            migrationBuilder.CreateIndex(
                name: "ux_apolices_numero",
                table: "apolices",
                column: "numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_apolices_simulacao_id",
                table: "apolices",
                column: "simulacao_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_campanhas_parcela_inicio",
                table: "campanhas",
                columns: new[] { "parcela_id", "data_inicio" });

            migrationBuilder.CreateIndex(
                name: "IX_campanhas_produto_id",
                table: "campanhas",
                column: "produto_id");

            migrationBuilder.CreateIndex(
                name: "IX_decisoes_operador_utilizador_id",
                table: "decisoes_operador",
                column: "utilizador_id");

            migrationBuilder.CreateIndex(
                name: "ix_decisoes_sinistro_data",
                table: "decisoes_operador",
                columns: new[] { "sinistro_id", "registada_em" });

            migrationBuilder.CreateIndex(
                name: "ix_notificacoes_agricultor_criada",
                table: "notificacoes",
                columns: new[] { "agricultor_id", "criada_em" });

            migrationBuilder.CreateIndex(
                name: "ix_observacoes_parcela_periodo",
                table: "observacoes_climaticas",
                columns: new[] { "parcela_id", "inicio_periodo", "fim_periodo" });

            migrationBuilder.CreateIndex(
                name: "ux_observacoes_fonte_parcela_inicio",
                table: "observacoes_climaticas",
                columns: new[] { "fonte", "parcela_id", "inicio_periodo" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_pagamentos_apolice_criado",
                table: "pagamentos",
                columns: new[] { "apolice_id", "criado_em" });

            migrationBuilder.CreateIndex(
                name: "IX_pagamentos_sinistro_id",
                table: "pagamentos",
                column: "sinistro_id");

            migrationBuilder.CreateIndex(
                name: "ux_pagamentos_chave_idempotencia",
                table: "pagamentos",
                column: "chave_idempotencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_parcelas_agricultor_id",
                table: "parcelas",
                column: "agricultor_id");

            migrationBuilder.CreateIndex(
                name: "ux_produtos_codigo",
                table: "produtos",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_auditoria_recurso_ocorrido",
                table: "registos_auditoria",
                columns: new[] { "tipo_recurso", "recurso_id", "ocorrido_em" });

            migrationBuilder.CreateIndex(
                name: "IX_registos_auditoria_utilizador_id",
                table: "registos_auditoria",
                column: "utilizador_id");

            migrationBuilder.CreateIndex(
                name: "ix_simulacoes_agricultor_criada",
                table: "simulacoes",
                columns: new[] { "agricultor_id", "criada_em" });

            migrationBuilder.CreateIndex(
                name: "IX_simulacoes_campanha_id",
                table: "simulacoes",
                column: "campanha_id");

            migrationBuilder.CreateIndex(
                name: "IX_simulacoes_parcela_id",
                table: "simulacoes",
                column: "parcela_id");

            migrationBuilder.CreateIndex(
                name: "IX_simulacoes_produto_id",
                table: "simulacoes",
                column: "produto_id");

            migrationBuilder.CreateIndex(
                name: "ux_sinistros_apolice_risco_janela",
                table: "sinistros",
                columns: new[] { "apolice_id", "tipo_risco", "inicio_periodo", "fim_periodo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_sinistros_chave_idempotencia",
                table: "sinistros",
                column: "chave_idempotencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_utilizadores_agricultor_id",
                table: "utilizadores",
                column: "agricultor_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_utilizadores_email",
                table: "utilizadores",
                column: "email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "decisoes_operador");

            migrationBuilder.DropTable(
                name: "notificacoes");

            migrationBuilder.DropTable(
                name: "observacoes_climaticas");

            migrationBuilder.DropTable(
                name: "pagamentos");

            migrationBuilder.DropTable(
                name: "registos_auditoria");

            migrationBuilder.DropTable(
                name: "sinistros");

            migrationBuilder.DropTable(
                name: "utilizadores");

            migrationBuilder.DropTable(
                name: "apolices");

            migrationBuilder.DropTable(
                name: "simulacoes");

            migrationBuilder.DropTable(
                name: "campanhas");

            migrationBuilder.DropTable(
                name: "parcelas");

            migrationBuilder.DropTable(
                name: "produtos");

            migrationBuilder.DropTable(
                name: "agricultores");
        }
    }
}
