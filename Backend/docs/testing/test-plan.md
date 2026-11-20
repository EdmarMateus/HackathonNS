# Plano de testes

Estado: plano de negócio futuro; a fundação Agricultor tem testes de integração existentes. A reorganização de camadas e a renomeação dos tipos ainda exigem reexecutar a suite; registar os resultados em [resultados-testes.md](resultados-testes.md). xUnit para unidade; integração com PostgreSQL/PostGIS real e migrações vazias; E2E do backend por HTTP. Fornecedores simulados determinísticos por defeito; teste de rede real opt-in com dados autorizados.

## Oráculos e fixtures

Dados sintéticos claramente rotulados. Fixar relógio, fuso, versão, regra e dataset. Usar valores decimais exactos; percentagens e dinheiro devem coincidir exactamente com política de arredondamento previamente aprovada. Não escolher tolerância após observar falhas. Hash de reprodução é calculado sobre representação canónica, ordenação e versões fixas, sem campos voláteis.

| ID | Caso | Resultado esperado |
|---|---|---|
| T01 | 10 dias de 2 mm; 30 dias de 2 mm | P10=20 mm, P30=60 mm; exemplo fictício paga 50.000 AOA |
| T02 | Um dia ausente entre 30 | blocked, known_days=29; sem Event/PaymentOrder aprovados |
| T03 | Mesmo dia duplicado igual / diferente | Igual não soma duas vezes; diferente cria conflito e bloqueia lote |
| T04 | Negativo, NaN, infinito, unidade desconhecida | Rejeição com linha/código; não cria zero normalizado |
| T05 | Fontes contraditórias | Não somar/médias; aplicar selecção contratual ou abrir excepção |
| T06 | P30=19,9999 / 20 / 20,0001 | 100% / 100% / 75% |
| T07 | P30=39,9999 / 40 / 40,0001 | 75% / 75% / 50% |
| T08 | P30=59,9999 / 60 / 60,0001 | 50% / 50% / 25% |
| T09 | P30=79,9999 / 80 / 80,0001 | 25% / 25% / 0% |
| T10 | Janela entre meses, 31 Dezembro e ano novo | Exactamente 30 dias contratuais, sem omissão ou dupla contagem |
| T11 | Fevereiro bissexto e não bissexto | 29 Fevereiro só em ano válido; 30 dias continuam exigidos |
| T12 | Janela fora de vigência | Bloqueio; não emitir indemnização |
| T13 | Apólice expirada, janela passada coberta | Aplicar prazo de avaliação contratado; expiração isolada não decide |
| T14 | Dados preliminares/atrasados | Seguir snapshot; sem regra aprovada, bloqueio |
| T15 | Mesma avaliação/evento repetidos | Mesma chave retorna original; nova avaliação não duplica ocorrência |
| T16 | Duas aprovações concorrentes, capital 100.000, pedidos de 75.000 | No máximo uma reserva aprovada; saldo não negativo nem truncagem silenciosa |
| T17 | Janelas sobrepostas activadas simultaneamente | Regra de acumulação aplicada sob lock; sem regra, bloqueio |
| T18 | Timeout após pagamento aceite pelo simulador | unknown; reconciliação confirma sucesso sem segundo pagamento |
| T19 | Retry e entrega outbox repetida | Uma ordem/efeito por chave; notificação não dispara nova liquidação |
| T20 | Falha de notificação após pagamento | Pagamento permanece sucedido; apenas notificação é repetida |
| T21 | Mesmos inputs, versões e relógio | Mesmo indicador, resultado, valor e evidência canónica |
| T22 | Correcção de dataset após pagamento | Nova avaliação ligada; histórico intacto; sem liquidação automática adicional |
| T23 | Fonte alternativa não prevista/homologada | blocked, mesmo que dados pareçam completos |
| T24 | Client A lê IDs de B, exporta evidência ou pede avaliação | 404; anónimo 401; role sem capacidade 403 |
| T25 | Auto-cadastro com role=Manager | Rejeitar campo; nunca atribuir privilégio |
| T26 | Mudança de produto após emissão | PolicySnapshot e avaliação contratual antigos intactos |
| T27 | Mesma chave idempotente e payload diferente | 409; não cria segundo recurso |
| T28 | Worker termina antes/depois do commit ou envio | Lease recuperável; outbox não perdido; efeito deduplicado |
| T29 | Duas actualizações com mesma revision | Uma aceita; outra 409; auditoria consistente |
| T30 | CSV truncado, grande, datas sem offset ou célula fora da cobertura | Rejeição/relatório explícito; sem publicação parcial silenciosa |
| T31 | Falha externa, tabela indisponível ou retry esgotado | failed/pendência técnica; nunca not_triggered fictício |
| T32 | Tentativa de alterar auditoria/contrato pela API | Sem operação permitida; nenhuma alteração retroactiva |

## Três demonstrações mínimas

A: apólice fictícia válida, 30 dias de 2 mm → P30=60 → 50.000 AOA, reserva/pagamento simulado e evidência. B: 30 dias de 3 mm → P30=90 → sem activação, nenhuma ordem. C: 29 dias válidos → decisão bloqueada, excepção e nenhuma ordem. Usar apólices distintas para não confundir os limites de acumulação.

## Gate de implementação

Executar unidade, integração, autorização, concorrência e fluxo HTTP relevantes antes de cada entrega. Registar comandos reais, ambiente, resultado, fixtures, versões e limitações; não preencher resultados antecipadamente. Build não substitui testes. Dados sintéticos provam comportamento do software, não adequação actuarial, exactidão de fornecedor ou conformidade legal. Antes de demo verificar ausência de segredos e identificação explícita de simulação/dados fictícios.
