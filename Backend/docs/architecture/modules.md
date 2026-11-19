# Módulos e responsabilidades

| Módulo | Dados que possui | Casos de uso e fronteiras |
|---|---|---|
| Identity & Access | User, UserRole, sessões | Autenticar e verificar permissões; não decide indemnizações |
| Customers & Agriculture | Customer, Parcel, Crop, Campaign | Titular, beneficiário e exploração; ponto WGS84 e área declarada |
| Insurance Products | Product, ProductVersion, PhaseRule, SourceContract | Publicar versões validadas e imutáveis; só Manager configura |
| Climate Data | ClimateObservation, QualityIssue, ClimateImport | Importar, normalizar e versionar; não aprova pagamentos |
| Indicators & Rules | IndexSnapshot, Evaluation | Seleccionar dados permitidos, calcular e explicar decisão determinística |
| Quotes & Subscriptions | Quote, Proposal, PremiumTransaction | Elegibilidade, tarifa demonstrativa identificada, aceitação e prémio simulado |
| Policies | Policy, PolicySnapshot | Emitir uma vez e preservar condições; controlar vigência e capital |
| Events & Claims | Event, Entitlement | Ocorrência, severidade, deduplicação e elegibilidade da indemnização |
| Payments | PaymentOrder, Reconciliation | Reserva, envio simulado, reconciliação e estados desconhecidos |
| Notifications | Notification | Caixa interna inicial, tentativas independentes do pagamento |
| Exceptions & Audit | ExceptionCase, Complaint, AuditEntry | Análise humana, reclamações e histórico append-only |

Entidades auxiliares DatasetVersion, EvaluationObservation, ExceptionDecision, OutboxMessage e IdempotencyRecord existem apenas para proveniência, evidências, decisões e processamento durável. Não introduzir event sourcing: auditoria é separada do estado operacional.

Client não publica produtos, importa dados ou aprova casos. Manager não recebe implicitamente poder de alterar uma apólice emitida. Operator decide apenas dentro das condições aceites; conflitos sem resolução documental continuam bloqueados. A atribuição detalhada de poderes e eventual dupla aprovação precisa de confirmação.
