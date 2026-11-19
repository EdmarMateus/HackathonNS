# Serviços externos e adaptadores

| Integração | MVP | Contrato necessário antes de implementação |
|---|---|---|
| Dados climáticos | CSV autorizado ou sintético rotulado | Esquema, proveniência, licença, unidade e dia meteorológico |
| Pagamento do prémio | Simulador local determinístico | Chave idempotente, valor/moeda, sucesso/falha/unknown |
| Indemnização | Mesmo princípio, ordens distintas do prémio | Referência estável, consulta de estado e reconciliação |
| Notificações | Caixa interna persistida | Tipo, destinatário, evento de origem e deduplicação |
| SMS/email | Adiado | Fornecedor, consentimento, custos, credenciais e limites |
| Ficheiros | Armazenamento privado local na demo | Caminho opaco, checksum, autorização e retenção |

Simulador tem modo explícito e resultados configurados para demonstração; não usa aleatoriedade para prémios, decisões ou falhas. Nenhum conector financeiro real é autorizado. Dados sintéticos são fixtures de demonstração e nunca apresentados como observações INAMET reais.

OutboxMessage contém id, tipo, payload mínimo, aggregate_id, created_at, available_at, attempt_count, lease_until, status e last_error redigido. Reclamação atómica, heartbeat quando necessário, recuperação de lease e tentativas limitadas. Chave única do efeito no consumidor impede duplicação. Falha permanente cria pendência operacional; não desaparece da fila sem registo.

Antes de activar uma API: obter autorização e documentação exacta, validar pequeno pedido real, guardar metadados sem segredos, definir timeout total, retries apenas para falhas transitórias, quotas e comportamento de indisponibilidade. Não executar efeitos financeiros sob retry cego. Readiness local não depende de fornecedor climático ao vivo.
