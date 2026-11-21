## ADENDA 21/11 — substitui as Fases 1 a 4
Estado: CRUD /agricultores, 12 entidades sem EF/migrações, 25 testes verdes. Prazo: 5 horas. Fonte da verdade
funcional: docs/api/contrato-frontend.md (implementa essas rotas, com esses nomes de campos) e o PDF do PM.

Regra do PM (obrigatória): índice = precipitação ACUMULADA em mm numa janela fechada; limiares inclusivos
(seca P <= limite, excesso P >= limite); 100% dos dias com valor válido, senão Bloqueado; ausência nunca vale zero;
previsões não liquidam. Domain/Rules já contém CalculadoraAcumulado, MotorDeActivacao e CalculadoraPremio — usa-os,
não reimplementes. Prémio = média das indemnizações históricas da mesma janela + componentes declarados.

Blocos (para no fim de cada um, mostra checks reais):
B1 (40 min) Segurança e base: segredos fora do repo; substituir Rules e testes; aplicar o delta de entidades;
   Configurations EF; UMA migração InicialDominio; aplicar à BD Render; seed (3 utilizadores por perfil, 1 produto
   de seca e 1 de excesso com a tabela do PM, 1 agricultor fictício com parcela). Sem PostGIS.
B2 (40 min) JWT + perfis; registar-agricultor; catálogo; Parcelas; Campanhas (cadastro da cultura) com validação de região.
B3 (50 min) Produtos (+regras, aprovar); IFornecedorDados com FornecedorSimulado (dados fictícios identificados),
   FornecedorNasaPower (VERIFICA endpoint e valor de preenchimento -999 na doc oficial) e fallback para CSV de
   demonstração; SimulacaoService (histórico da mesma janela, 30 anos, explicação em linguagem simples).
B4 (40 min) aceitar; pagar-premio (idempotente) → Apólice com snapshot e número único; documento HTML; indicador.
B5 (60 min) AvaliacaoService + SinistroService: fechar janela, qualidade, evento, evidência reproduzível, índice único
   anti-duplicado (409 limpo), pagamento simulado, notificação, auditoria; fila e decisão do Operador (Operador não aprova
   o próprio caso); DemoController com os 6 cenários e relógio de simulação (dataReferencia).
B6 (30 min) Painel resumo e alertas, auditoria, CORS para https://agro-yeto-prod-eight.vercel.app, deploy da API no Render
   (Dockerfile), README de execução.
P1 se sobrar tempo: importação CSV, comparação de fontes, backtest de risco de base (perdas FICTÍCIAS marcadas).
Cortar: PDF, MFA, polígonos, várias fases, reconciliação, reclamações, outbox.

Não negociável: auditoria em toda a mudança de estado; idempotência; evidência que reproduza o cálculo; autorização
por perfil no servidor; dados fictícios identificados como tal; enums serializados como string; sem segredos no código.