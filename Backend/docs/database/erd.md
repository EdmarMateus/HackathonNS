# ER conceptual

As relações abaixo representam FKs principais; campos, nullabilidade e restrições completas estão no [modelo](data-model.md). UserRole e EvaluationObservation são junções; as restantes entidades têm UUID. SourceContract.source_key e DatasetVersion.source_key são identificadores externos estáveis, não uma FK que confunda contrato com dataset.

```mermaid
erDiagram
    User ||--o{ UserRole : has
    User ||--o| Customer : identifies
    Customer ||--o{ Parcel : owns
    Parcel ||--o{ Campaign : hosts
    Crop ||--o{ Campaign : cultivated
    Product ||--o{ ProductVersion : versions
    ProductVersion ||--o{ PhaseRule : defines
    ProductVersion ||--o{ SourceContract : permits
    ProductVersion ||--o{ Quote : prices
    Campaign ||--o{ Quote : covers
    Customer ||--o{ Quote : requests
    Quote ||--o| Proposal : accepted
    Customer ||--o{ Proposal : subscribes
    Proposal ||--o{ PremiumTransaction : paid_by
    Proposal ||--o| Policy : issues
    Customer ||--o{ Policy : holds
    Policy ||--|| PolicySnapshot : freezes
    DatasetVersion ||--o{ ClimateImport : imported
    ClimateImport ||--o{ ClimateObservation : publishes
    DatasetVersion ||--o{ ClimateObservation : contains
    ClimateImport ||--o{ QualityIssue : reports
    ClimateObservation o|--o{ QualityIssue : concerns
    Policy ||--o{ IndexSnapshot : measures
    Policy ||--o{ Evaluation : evaluated
    IndexSnapshot o|--o{ Evaluation : supports
    Evaluation ||--o{ EvaluationObservation : selects
    ClimateObservation ||--o{ EvaluationObservation : proves
    Policy ||--o{ Event : experiences
    Evaluation ||--o{ Event : first_detects
    Event ||--o| Entitlement : grants
    Evaluation ||--o{ Entitlement : approves
    Entitlement ||--o| PaymentOrder : settles
    PaymentOrder ||--o{ Reconciliation : checked
    Customer ||--o{ Notification : receives
    Policy o|--o{ ExceptionCase : concerns
    Evaluation o|--o{ ExceptionCase : blocks
    ClimateImport o|--o{ ExceptionCase : flags
    ExceptionCase ||--o{ ExceptionDecision : records
    Customer ||--o{ Complaint : lodges
    Policy o|--o{ Complaint : concerns
    ExceptionCase o|--o{ Complaint : handles
    User o|--o{ AuditEntry : acts
    User ||--o{ ClimateImport : submits
    User ||--o{ ExceptionDecision : decides
    DatasetVersion o|--o{ DatasetVersion : supersedes
    Evaluation o|--o{ Evaluation : reprocesses
```

OutboxMessage e IdempotencyRecord têm referências lógicas a operações/agregados: não forçar FKs polimórficas. AuditEntry preserva resource_type/id sem exclusão em cascata. Todas as entidades são propostas, não migrações criadas.
