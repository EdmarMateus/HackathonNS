# Modelo relacional proposto

## Convenções

PK pública `id UUID` excepto junções. FKs com mesmo tipo. Instantes `timestamptz` em UTC, dias contratuais `date` com fuso/regra no snapshot. Dinheiro `numeric(18,2)` com moeda AOA explícita; precipitação normalizada `numeric(14,4)` mm, precisão a confirmar com fornecedor. Cálculo mantém precisão e só arredonda dinheiro na etapa contratual. Não converter falta de valor em zero.

Entidades mutáveis possuem created_at, updated_at e revision com concorrência optimista explícita. Condições publicadas, observações, snapshots, avaliações concluídas e auditoria não são editados: correcções criam versão ligada à anterior. UUID nunca concede autorização. Customer.user_id define titular; consultas privadas seguem essa relação no servidor.

## Entidades e relações

Todas as linhas abaixo têm PK id salvo UserRole e EvaluationObservation.

| Entidade | Responsabilidade e campos principais / FKs | Cardinalidade e restrições |
|---|---|---|
| User | email_normalized, password_hash via Identity, active | email único; 1 → 0..1 Customer; 1 → N UserRole |
| UserRole | user_id → User, role | PK(user_id, role); Client/Manager/Operator; privilégio não vem de cadastro público |
| Customer | user_id → User, name, contact | user_id único obrigatório; dados mínimos; 1 → N Parcel |
| Parcel | customer_id → Customer, name, location, declared_area_ha | geography(Point,4326); área > 0; longitude [-180,180], latitude [-90,90] |
| Crop | code, name | code único; catálogo |
| Campaign | parcel_id → Parcel, crop_id → Crop, start_date, end_date | início ≤ fim; 1 → N Quote; cultura/campanha não altera snapshots |
| Product | code, name, active | code único; 1 → N ProductVersion |
| ProductVersion | product_id → Product, version, status, effective_dates, tariff_json, eligibility_json | UNIQUE(product_id,version); draft/published/retired; publicada imutável |
| PhaseRule | product_version_id → ProductVersion, phase_code, coverage_code, window_definition, bands_json, stacking_rule | UNIQUE(version,phase_code,coverage_code); bandas e limites validados antes de publicar |
| SourceContract | product_version_id → ProductVersion, source_key, product_variant, license_ref, priority, admissibility_json, fallback_conditions | Fonte/variante identificada, principal única por cobertura segundo configuração; alternativas explícitas |
| DatasetVersion | source_key, version, product_variant, license_ref, origin_ref, supersedes_id → DatasetVersion | UNIQUE(source_key,product_variant,version); datas e revisões rastreáveis |
| ClimateImport | dataset_version_id → DatasetVersion, submitted_by → User, checksum, artifact_ref, status, report_json | UNIQUE(dataset_version_id,checksum); queued/validating/published/rejected/failed |
| ClimateObservation | dataset_version_id → DatasetVersion, import_id → ClimateImport, cell_key, location, period_start/end, received_at, original_value/unit, normalized_mm, quality, finality, origin_ref | UNIQUE(dataset_version_id,cell_key,period_start,period_end); intervalo positivo; mm ≥ 0 quando válido; não guardar linha inválida como observação válida |
| QualityIssue | import_id → ClimateImport, observation_id → ClimateObservation nullable, row_number, code, details | Importação tem 0..N problemas; erro de parsing conserva referência à linha sem exigir observação persistida |
| Quote | customer_id → Customer, campaign_id → Campaign, product_version_id → ProductVersion, inputs_json, premium, capital, currency, expires_at | prémio/capital não negativos; versão e inputs imutáveis; titular da campanha deve coincidir |
| Proposal | quote_id → Quote, customer_id → Customer, accepted_at, terms_hash, beneficiary_customer_id → Customer, status | UNIQUE(quote_id) no MVP; beneficiário distinto só com regra/autorização acordada |
| PremiumTransaction | proposal_id → Proposal, idempotency_key, amount, currency, simulated, status, provider_ref | 1 proposta → N tentativas; uma confirmação por proposta; chave única por operação/proprietário |
| Policy | proposal_id → Proposal, customer_id → Customer, number, start_date, end_date, status, capital, reserved_amount, paid_amount, currency | UNIQUE(proposal_id), UNIQUE(number); reserved + paid ≤ capital; montantes ≥ 0 |
| PolicySnapshot | policy_id → Policy, contract_json, schema_version, checksum, created_at | UNIQUE(policy_id); 1:1 obrigatório na emissão; inclui beneficiário, parcela e coordenadas aceites |
| IndexSnapshot | policy_id → Policy, indicator, window_start/end, value_mm nullable, known_days, expected_days, quality, algorithm_version, selection_json, input_hash | Imutável; valor contratual indisponível se incompleto; 1 → N Evaluation possível |
| Evaluation | policy_id → Policy, index_snapshot_id → IndexSnapshot nullable, previous_id → Evaluation nullable, request_key, status, outcome nullable, reason, engine_version, rule_hash, evidence_hash | request_key único por caso de uso; snapshot pode faltar em falha técnica; resultado completed exige evidência apropriada |
| EvaluationObservation | evaluation_id → Evaluation, observation_id → ClimateObservation, contract_day, selection_reason | PK(evaluation_id,observation_id); UNIQUE(evaluation_id,contract_day) para P30 diário; liga exactamente os inputs seleccionados |
| Event | policy_id → Policy, first_evaluation_id → Evaluation, coverage_code, phase_code, contractual_occurrence_key, severity | UNIQUE(policy_id,contractual_occurrence_key); não usar só hash do pedido para deduplicar evento |
| Entitlement | event_id → Event, approved_evaluation_id → Evaluation, amount, status, approved_by → User nullable, approval_mode | UNIQUE(event_id) no MVP; montante > 0; automático exige regra homologada |
| PaymentOrder | entitlement_id → Entitlement, idempotency_key, amount, currency, simulated, status, provider_ref | UNIQUE(entitlement_id), UNIQUE(idempotency_key); uma obrigação mantém identidade durante retries |
| Reconciliation | payment_order_id → PaymentOrder, observed_status, provider_ref, checked_at, checked_by → User nullable, evidence_json | 1 ordem → N verificações append-only; divergência abre excepção |
| Notification | customer_id → Customer, origin_event_key, channel, payload_json, status, attempts | UNIQUE(origin_event_key,customer_id,channel); sem dependência inversa para pagamentos |
| ExceptionCase | policy_id → Policy nullable, evaluation_id → Evaluation nullable, import_id → ClimateImport nullable, code, status, assigned_to → User nullable | Pelo menos uma referência contextual; open/in_review/resolved; resolução não altera contrato |
| ExceptionDecision | exception_case_id → ExceptionCase, actor_id → User, action, reason, evidence_ref, created_at | 1 caso → N decisões append-only |
| Complaint | customer_id → Customer, policy_id → Policy nullable, exception_case_id → ExceptionCase nullable, subject, status | Recursos associados devem ser do mesmo titular; fluxo avançado adiado |
| AuditEntry | actor_id → User nullable, actor_type, action, resource_type/id, correlation_id, occurred_at, redacted_details | Append-only na aplicação; referência lógica preserva histórico sem cascade |
| OutboxMessage | type, aggregate_id, payload_json, dedup_key, status, available_at, lease_until, attempts | dedup_key único; efeitos inseridos na transacção de domínio |
| IdempotencyRecord | owner_key, route_scope, key, request_hash, response_ref, expires_at | UNIQUE(owner_key,route_scope,key); mesma chave com payload diferente → conflito |

## Índices e integridade transversal

Índices em todas as FKs consultadas; Customer(user_id), Parcel(customer_id), Policy(customer_id,status), Evaluation(policy_id,created_at), ClimateObservation(dataset_version_id,cell_key,period_start), ExceptionCase(status,assigned_to), AuditEntry(resource_type,resource_id,occurred_at), OutboxMessage(status,available_at,lease_until). Índice GiST em Parcel.location e ClimateObservation.location apenas quando necessário à pesquisa geográfica; validar planos antes de multiplicar índices.

Checks locais: períodos ordenados, percentagens [0,100], montantes válidos, moeda suportada, coordenadas finitas. Regras entre tabelas (mesmo titular, versão publicada, cobertura da janela, fonte permitida) ficam no caso de uso transaccional e em testes de integração. Chaves únicas são a última defesa contra corridas; erro de unicidade vira resultado idempotente ou 409 conforme conteúdo.

Reservar capital usa bloqueio da linha Policy ou update condicional atómico, na mesma transacção de Entitlement/PaymentOrder/outbox. Janelas sobrepostas são verificadas sob o mesmo bloqueio segundo a regra contratual, para não depender só de verificação anterior ao insert. Nunca calcular saldo a partir de estado lido sem lock.

Sem hard delete público de apólices, observações usadas ou evidências. FKs financeiras/evidências com RESTRICT; sem cascades que apaguem histórico. Rectificação de dados pessoais é separada de alteração de contrato; retenção e anonimização dependem da política a aprovar. Artefactos grandes ficam privados fora da BD, referenciados por checksum; hash detecta alteração mas não prova autenticidade da fonte.
