# Contrato da API — /api/v1

Convenções: JSON camelCase · datas ISO-8601 · valores em AOA como número · enums como string ·
JWT `Authorization: Bearer` · erros ProblemDetails com `codigo` e `idCorrelacao` (400 VALIDACAO, 401, 403,
404, 409 CONFLITO, 422 REGRA_NEGOCIO, 503) · CORS aberto à origem do front (Vercel) e localhost ·
POSTs financeiros aceitam cabeçalho `Idempotency-Key`.
Perfis: C = Cliente · G = Gestor · O = Operador · * = autenticado.

| Método e rota | Perfil | Função (RF) |
|---|---|---|
| POST /autenticacao/entrar | público | {email, senha} → {token, expiraEm, perfil, agricultorId?} (01) |
| POST /autenticacao/registar-agricultor | público | cria Agricultor + Utilizador Cliente (03) |
| GET /autenticacao/eu | * | perfil e agricultor da sessão |
| GET /catalogo | * | culturas, sistemas de produção, províncias, tipos de risco |
| GET·PUT /agricultores/eu | C | dados do próprio |
| CRUD /agricultores | G | já existe |
| POST·GET /parcelas · GET·PUT·DELETE /parcelas/{id} | C (só as suas), G | valida coordenadas na região do produto e área > 0 (05) |
| POST /campanhas | C | CADASTRO DA CULTURA na parcela: cultura, sistema, plantio, datas (06–07) |
| GET /campanhas?parcelaId · GET·PUT /campanhas/{id} | C, G | PUT só antes de haver apólice |
| GET /produtos · GET /produtos/{id} | * | produtos aprovados e regras em linguagem simples |
| POST /produtos · PUT /produtos/{id}/regras | G | cria versão rascunho; valida faixas sem lacunas (09) |
| POST /produtos/{id}/aprovar · /retirar | G | versionamento (10) |
| POST /simulacoes | C | {campanhaId, capitalAoa} → prémio, níveis, histórico (14–15) |
| GET /simulacoes/{id} | C | |
| POST /simulacoes/{id}/aceitar | C | {versaoCondicoes, aceita:true} (16) |
| POST /simulacoes/{id}/pagar-premio | C | pagamento simulado; emite a apólice; idempotente (17–18) |
| GET /apolices · GET /apolices/{id} | C (as suas), G | (19) |
| GET /apolices/{id}/documento | C, G | HTML imprimível com as condições aceites |
| GET /apolices/{id}/indicador | C | acumulado, dias, limiares, estado do dado, aviso preliminar (32) |
| GET /fornecedores | G | catálogo: licença, custo, estado (21) |
| POST /observacoes/importar | G | CSV: data, estacao, latitude, longitude, mm; repetir não duplica (22) |
| POST /observacoes/sincronizar | G | {fornecedor, parcelaId, inicio, fim} (23) |
| GET /observacoes · /observacoes/qualidade · /observacoes/comparacao | G, O | (24–26) |
| POST /avaliacoes | G | {apoliceId, dataReferencia?}: avalia e cria Sinistro se aplicável (33–36) |
| POST /avaliacoes/fechar-janelas | G | avalia todas as apólices com janela fechada (31) |
| GET /sinistros · GET /sinistros/{id} · GET /sinistros/{id}/evidencia | C (os seus), G, O | regra aplicada e evidência (36) |
| GET /analise/fila · POST /analise/{sinistroId}/decisao | O | {accao: Aprovar/Rejeitar, motivo} (37) |
| GET /pagamentos | C, G | (39) |
| POST /pagamentos/webhook | público + assinatura | idempotente (17, 39) |
| GET /notificacoes · POST /notificacoes/{id}/lida | C | (41) |
| GET /painel/resumo · GET /painel/alertas | G (alertas também O) | (45–46) |
| GET /auditoria?recurso&id | G | (47) |
| GET /relatorios/risco-de-base | G | backtest com perdas FICTÍCIAS marcadas (49) |
| POST /demo/cenarios · POST /demo/reiniciar | G + só Development ou flag Demo | SemActivacao, Seca, Excesso, DadosEmFalta, FontesDivergentes, EventoDuplicado (50) |

## Exemplos

POST /campanhas
{ "parcelaId": "…", "produtoId": "…", "nome": "Campanha 2026/27", "cultura": "Milho",
  "sistemaProducao": "Sequeiro", "dataPlantio": "2026-12-10", "dataInicio": "2027-01-10", "dataFim": "2027-02-08" }

POST /simulacoes → 201
{ "simulacaoId": "…", "capitalAoa": 100000, "premioPuroAoa": 12000, "premioAoa": 18480,
  "expiraEm": "…", "campanhasHistoricas": 30, "frequenciaActivacao": 0.2, "perdaMaximaAoa": 100000,
  "niveis": [ { "nome": "25%", "limiteMm": 80, "sentido": "AteLimite", "indemnizacaoAoa": 25000 } ],
  "explicacao": [ "Pagamos se a chuva acumulada em 30 dias for igual ou inferior a 80 mm…",
                  "Pode perder a colheita e não receber, se a chuva medida não baixar do limite." ] }

POST /avaliacoes → 200
{ "estado": "Aprovado", "acumuladoMm": 60, "nivel": "50%", "indemnizacaoAoa": 50000,
  "motivo": "Nível 50% atingido.", "sinistroId": "…", "pagamentoId": "…" }