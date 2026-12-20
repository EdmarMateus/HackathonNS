# Arquitectura

Como a plataforma está construída, como os dados circulam e porque se fizeram as escolhas principais. Para os ecrãs e a API, ver [`INTERFACES.md`](INTERFACES.md). Para instalar, ver o [`README.md`](../README.md).

## 1. Resumo

| Parte | Tecnologia | Onde corre |
|---|---|---|
| Frontend | React 19, TypeScript, Vite, react-router 7, Leaflet | Vercel |
| API | ASP.NET Core (.NET 8), um só processo | Render, em Docker |
| Base de dados | PostgreSQL, com Entity Framework Core 8 | Render |
| Preparação de dados | Scripts Python em `tools/` | Fora da aplicação, antes de publicar |

A API é um **monólito em camadas**: uma só aplicação para publicar, com as regras de negócio separadas da base de dados e do HTTP.

```mermaid
flowchart TB
  subgraph Utilizadores
    U1[Agricultor]
    U2[Gestor e Operador]
    U3[Inspector]
  end
  U1 & U2 & U3 --> FE[Frontend React]
  FE -->|HTTPS, JSON, JWT| API[API .NET 8]
  API --> DB[(PostgreSQL)]
  API --- FICH[Ficheiros preparados: aptidão, NDVI, SPI-3, CHIRPS, relevo]
  API -->|consulta periódica| OM[Open-Meteo: ERA5]
  PY[Scripts Python] -->|geram| FICH
  INAMET[Séries do INAMET] -->|importadas no arranque| API
```

## 2. Backend: quatro camadas

```mermaid
flowchart LR
  Api[CadeLabs.Api] --> Application[CadeLabs.Application]
  Api --> Infrastructure[CadeLabs.Infrastructure]
  Infrastructure --> Application
  Infrastructure --> Domain[CadeLabs.Domain]
  Application --> Domain
```

| Camada | Responsabilidade | Conteúdo principal |
|---|---|---|
| **Domain** | O negócio, sem depender de mais nada | `Entities`, `Enums`, `Regras` (tabela do índice, apólice imutável), `Catalogos`, `Interfaces` dos repositórios |
| **Application** | Casos de uso e cálculos | `Services`, `Calculators`, `Subscricao`, `Parametros`, `Seguranca`, `DTOs` |
| **Infrastructure** | Detalhes técnicos | `Persistence` (EF Core, migrações, dados iniciais), `Geo` (camadas em ficheiro), `Fontes` (ERA5) |
| **Api** | Entrada HTTP | `Controllers`, `Middlewares`, `Seguranca` (JWT e políticas), `Infra` (arranque, trabalhos, idempotência), `Swagger` |

**Regra de dependência:** as setas apontam para dentro. `Domain` e `Application` não conhecem o Entity Framework nem o HTTP. Os repositórios são interfaces no `Domain`, implementadas na `Infrastructure`.

### Calculadoras puras

Os cálculos que mexem em dinheiro estão em `Application/Calculators`, sem relógio, base de dados ou rede. A mesma entrada dá sempre o mesmo resultado, o que permite testar e refazer um cálculo antigo.

| Calculadora | Anexo A | O que calcula |
|---|---|---|
| `RiscoCalculator` | A.2 | Perda esperada e variação, com os anos passados |
| `PremioCalculator` | A.3 | Prémio, encargos, impostos e taxa máxima |
| `SerieIndice` | A.5 e A.7 | Índice de chuva da campanha e falhas de dados |
| `SinistroCalculator` | A.6 | Indemnização e aprovação automática |
| `SinalGgpnCalculator` | A.5 | Se o GGPN confirma o evento |
| `TerrenoCalculator` | A.4 | Solo apto e NDVI da parcela |

As regras de aceitação do seguro (A.4) estão em `Subscricao/CondicoesSubscricao`.

### Percurso de um pedido

1. Os middlewares atribuem o identificador do pedido, põem os cabeçalhos de segurança e tratam os erros.
2. A autenticação valida o JWT e a política do endpoint verifica o perfil.
3. O controller recebe o DTO e chama um serviço. Não tem regras de negócio.
4. O serviço verifica o acesso ao recurso, lê pelos repositórios, usa as calculadoras e regista a auditoria.
5. `IUnitOfWork` grava tudo de uma vez. Se algo falhar, nada fica a meio.

## 3. Frontend

| Pasta | Papel |
|---|---|
| `api/` | Único ponto de contacto com a API. Os tipos são gerados de `docs/openapi.json` |
| `dominio/` | Formatos e contas de apoio, com testes |
| `componentes/` | Peças comuns: mapa, gráficos, diálogos |
| `ecras/` | Um conjunto por área: agricultor, nossa, inspector, demo |
| `perfis/` | Entrada, menus e página pública |
| `estado/` | Sessão e estado da ligação |
| `campo/` | Fila do Inspector sem rede |

- **O servidor decide.** O frontend mostra; preço, elegibilidade e indemnização vêm da API. A excepção é o exemplo em "Preço e cobertura", que é só ilustrativo.
- **Contrato verificado:** um teste confirma que cada chamada existe em `openapi.json`.
- **Ecrãs carregados quando são precisos**, para abrir mais depressa em redes lentas.
- **Trabalho sem rede:** as escritas do Inspector ficam em IndexedDB, cada uma com a sua `Idempotency-Key`. Reenviar não duplica.

## 4. Dados

### Modelo principal

```mermaid
erDiagram
  AGRICULTOR ||--o{ FAZENDA : tem
  FAZENDA ||--o{ PARCELA : tem
  PARCELA ||--o{ PARCELA_CULTURA : cultiva
  PARCELA ||--o{ PROPOSTA : segura
  PROPOSTA ||--o| APOLICE : origina
  APOLICE ||--o{ ENDOSSO : altera
  APOLICE ||--o{ EVENTO_SINISTRO : gera
  EVENTO_SINISTRO ||--o| PAGAMENTO_INDEMNIZACAO : paga
  PARAMETRO_ACTUARIAL ||--o{ PARAMETRO_VERSAO : guarda
```

| Grupo | Tabelas principais |
|---|---|
| Carteira | Agricultores, fazendas, parcelas, propostas, apólices, endossos |
| Decisão | Eventos, decisões do Operador, pagamentos, pedidos duplicados |
| Regras | Produtos, parâmetros e as suas versões, que cálculo usou que versão |
| Clima | Estações, observações, fontes, conflitos, risco por localização |
| Campo | Missões, relatórios, complementos, anexos |
| Apoio | Casos, notificações, auditoria, utilizadores, sessões, trabalhos |

### De onde vem cada dado

| Dado | Como entra | Onde fica |
|---|---|---|
| Séries do INAMET | Ficheiros em `data/INAMET`, no arranque; leituras novas pela API | PostgreSQL |
| Camadas do GGPN, CHIRPS e relevo | Preparados por `tools/`, lidos de `Backend/dados` | Ficheiros, carregados em memória |
| ERA5 | Consulta periódica à Open-Meteo, se estiver ligada | PostgreSQL |
| Fotografias | Enviadas pelo Inspector e pelo agricultor | PostgreSQL |

Um valor em falta é guardado como **em falta**, nunca como zero.

## 5. Fluxos principais

### Contratar

```mermaid
sequenceDiagram
  actor A as Agricultor
  participant API
  participant M as Motor do Anexo A
  actor I as Inspector
  A->>API: Simular com a parcela
  API->>M: Terreno, chuva de referência, risco e prémio
  M-->>API: Preço e condições, ou motivos de recusa
  A->>API: Pedir e aceitar a proposta
  API->>I: Vistoria
  I->>API: Relatório
  A->>API: Pagar o prémio (simulado)
  API->>M: Verificar de novo as condições
  API-->>A: Apólice emitida
```

A referência de chuva é a estação do INAMET a menos de 20 km, na mesma província e com altitude parecida. Sem estação nessas condições, usa-se a célula do CHIRPS.

### Indemnizar

```mermaid
flowchart TD
  W[Worker ou pedido da equipa] --> S[Ler a chuva do período]
  S --> I{Já se pode determinar?}
  I -->|não| E[Estado provisório]
  I -->|sim| N[Índice = chuva ÷ normal × 100]
  N --> T[Nível pela tabela gravada na apólice]
  T --> V[Valor = capital × % do nível − já pago]
  V --> C{Todas as condições cumpridas?}
  C -->|sim| P[Aprovado automaticamente]
  C -->|não| O[Operador decide, com motivo]
  O -->|aprova| G[Gestor autoriza]
  P --> G2[Ordem de pagamento em nome do Sistema]
  G --> F[Pagamento simulado e aviso ao agricultor]
  G2 --> F
```

O INAMET decide. O GGPN confirma ou levanta dúvida, e nesse caso o evento vai para o Operador; nunca muda o valor.

## 6. Garantias que a arquitectura dá

| Garantia | Como |
|---|---|
| Mudar uma regra não muda seguros antigos | A apólice guarda preço, capital e tabela. O limite de aprovação e o prazo de pagamento lêem-se na versão da data de emissão |
| Uma apólice emitida não se altera | A gravação recusa mudanças fora do ciclo de vida; o resto é endosso |
| Nenhum evento é pago duas vezes | Chave única por apólice, campanha, tipo e nível |
| Qualquer decisão se explica e se repete | O evento guarda entradas, passos, motivos e a impressão digital dos dados |
| Nenhum número do preço está escondido no código | Vive em parâmetros com versão, origem, motivo e autor. Um que falte trava o cálculo |
| Quem decide não autoriza o pagamento | Separação de funções, verificada por pagamento |
| O agricultor só vê o que é seu | Verificação por recurso; o alheio responde 404 |

## 7. Trabalho em segundo plano

Corre dentro do processo da API:

| Serviço | O que faz |
|---|---|
| Arranque | Migrações, se ligadas, dados iniciais, chave e contas. A API responde em `/health` enquanto isto corre |
| Importação do INAMET | Carrega as séries depois de a base estar pronta |
| Eventos automáticos | Avalia as apólices activas, por omissão de hora a hora |
| Fontes externas | Consulta o ERA5, se ligado |
| Fila de trabalhos | Backtest, calibração e avaliação de qualidade, com repetição em caso de falha. A fila está na base, por isso sobrevive a um reinício |

## 8. Segurança

- JWT de 15 minutos com renovação rotativa; palavras-passe em PBKDF2.
- Permissões por política: cada perfil tem uma lista do que pode fazer.
- Limites de pedidos, bloqueio crescente e auditoria de segurança à parte.
- Segredos só em variáveis de ambiente.

Os detalhes estão em [`seguranca.md`](seguranca.md).

## 9. Publicação

```mermaid
flowchart LR
  DEV[branch dev] --> AD[API dev: Staging]
  MAIN[branch main] --> AP[API prod: Production]
  AD --> BD[(Base de dados partilhada)]
  AP --> BD
  DEV --> VD[Vercel dev]
  MAIN --> VP[Vercel prod]
```

Cada gravação em `dev` ou `main` publica sozinha. A imagem Docker da API prepara as camadas do GGPN e leva os dados consigo. Em Staging as migrações correm no arranque; em Production, só se forem ligadas.

## 10. Testes

- **Backend:** xUnit, com as calculadoras testadas directamente e a API testada de ponta a ponta com base em memória. Há testes opcionais com PostgreSQL real.
- **Frontend:** Vitest para contas, formatos, fila do Inspector e contrato da API.

## 11. Escolhas e porquê

| Escolha | Porquê | O que se perde |
|---|---|---|
| Monólito em camadas | Equipa pequena, uma só publicação, gravação atómica entre seguro e auditoria | Não se escala cada parte à parte |
| Camadas geográficas em ficheiro | São fixas e de leitura; evitam o PostGIS | Actualizar uma camada exige publicar de novo |
| Regras em parâmetros na base | A NOSSA muda preços sem programadores | Mais validação ao gravar |
| Trabalhos dentro da API | Sem mais serviços nem custos | Partilham memória e processador com os pedidos |
| Tipos do frontend gerados da API | Erros de contrato aparecem ao compilar | É preciso gerar de novo quando a API muda |

## 12. Limites conhecidos, a resolver antes de produção

1. **Dev e produção partilham a mesma base de dados** (`render.yaml`). As migrações correm sozinhas no arranque de dev, por isso atingem logo produção. É a primeira coisa a separar.
2. **A base aceita ligações de qualquer endereço**, protegida só por utilizador e palavra-passe.
3. **Uma só instância da API:** os contadores de tentativas estão em memória. Com várias instâncias, precisam de um armazenamento comum.
4. **Fotografias na base de dados:** servem para o piloto; com volume, convém um armazenamento de ficheiros.
5. **Pagamentos simulados** e fontes do INAMET e do GGPN sem ligação em tempo real.
6. **Código antigo no frontend:** `App.tsx`, `screens/`, `features/`, `components/`, `services/` e pastas associadas são da primeira versão. A aplicação actual arranca em `main.tsx` → `Aplicacao.tsx` e não as usa.
