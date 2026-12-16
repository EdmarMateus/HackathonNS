# Fecho do backend (sem dados e fontes) — 2026-12-16

Branch: `feature/cobertura-zonas`. Não é `dev` nem `main`, por isso não criei `feature/fecho-backend`. A migração do N1 (`20261216121107_FluxoReal`) já estava no código.
Nada foi adicionado, commitado nem enviado; o commit sugerido está no fim.

**Estado final:**
- `dotnet test` (.NET 8 de /usr/lib/dotnet, sem `DOTNET_ROLL_FORWARD`): **625 aprovados, 0 falhados, 8 ignorados (633)**, à primeira execução completa.
- Antes do fecho eram 591 aprovados e 8 ignorados. Os 8 ignorados são os mesmos: medições de desempenho e a aceitação com o pacote real, que precisa de `NOSSA_DATASETS`.

## Estado das tarefas

| Tarefa | Estado | Onde |
|---|---|---|
| T1 Utilizadores (lista e `{id}`) | Feita | `UtilizadoresController`, `ContaService.ListarUtilizadoresAsync`; testes `FechoUtilizadoresCarteiraTests` |
| T2 Cliente gere a sua lavra | Feita | `PodeGerirPropriaCarteira`, `FazendaService`, `ParcelaService`, `PodeEmitirApolice`; testes `FechoUtilizadoresCarteiraTests` |
| T3 Missões do Inspector | Feita | `Missao`, `MissaoService`, `MissoesController`, migração `MissoesInspector`; testes `FechoMissoesTests` |
| T4 Parâmetros por CSV | Feita | `CsvParametros`, `ParametroActuarialService`, `ParametrosController`; testes `FechoParametrosTests` |
| T5 Prémio por níveis | Feita | `PremioNiveisSeed`, `PremioProduto.AvisoImposto`; testes `FechoPremioNiveisTests` |
| T6 Cobertura e elegibilidade | Feita | `CoberturaService`, `RegraNegocioException` (422), `COBERTURA_ACEITA_SO_GRELHA`; testes `FechoCoberturaTests` (em `CoberturaZonasTests.cs`) |
| T7 Contrato do front | Feita | `GET /catalogos`, `proximasAccoes` (`AccoesDisponiveis`), `GET /ecras/apolice/{id}`, `GET /ecras/painel-gestor`, `tools/gerar-openapi.sh` → `docs/openapi.json` (191 caminhos), `tools/demo.http`, `docs/front/guia-integracao.md`; testes `FechoContratoFrontTests` |
| T8 Documentação | Feita | `docs/roteiro-demo.md`, `docs/datasets-nossa.md`, `README.md`, secção nova no fim de `docs/API.md`, matriz em `docs/seguranca.md`, `docs/PENDENCIAS.md`, `docs/cobertura.md` |

Nenhuma tarefa ficou BLOQUEADA.

## Decisões tomadas sem perguntar

- **D1**: o Cliente já fica ligado a um agricultor em `POST /auth/registar` (`agricultorId` no token). Por isso **não** criei `POST /agricultores/eu`.
- **D2**: fazendas e parcelas passam de `PodeVerCarteira` para `PodeGerirPropriaCarteira` (Cliente, Gestor, Operador).
  - O Cliente só vê e altera as suas; as alheias dão 404.
  - No `POST /fazendas` do Cliente vale o `agricultorId` do token e o do corpo é ignorado.
- **D3**: `POST /propostas/{id}/emitir` passa a `PodeEmitirApolice`, que inclui o Cliente (só nas suas propostas). **A confirmar com a NOSSA**; para reverter basta tirar o Cliente da política em `Politicas.cs`.
- **D4** (missões):
  - `PodeVerMissoes` passa a incluir o Operador;
  - criar e cancelar: `PodeGerirMissoes` (Gestor, Operador);
  - iniciar e relatório: `PodeExecutarMissoes` (só o Inspector, e só o atribuído).
- **D5**: `CriadaPorId` da missão fica nulo quando o `sub` do token não é um GUID (cabeçalhos de demonstração).
- **D6** (parâmetros):
  - as leituras continuam em `PodeVerCarteira`;
  - `Calibrado` e `Oficial` só por `PUT /parametros/{codigo}` (`PodeConfigurar` = `PodeHomologar` = Gestor);
  - as colunas `fonte` e `vigencia` do CSV são opcionais;
  - as fórmulas são guardadas com apóstrofo à frente, com o aviso `FORMULA_NEUTRALIZADA`.
- **D7**: `GET /parametros/pendentes/resumo` é um endpoint à parte, para não mudar a forma de `GET /parametros/pendentes`.
- **D8** (níveis):
  - as probabilidades ilustrativas passam de 30/15/5 % para 8/3/1 %, só se ainda estiverem Ilustrativas com o valor antigo, com uma versão nova e auditoria;
  - para o milho, a perda esperada por níveis é 4,5 %. Com o carregamento de 1,28 dá 5,76 % do capital, contra 5,54 % pela taxa (4,2 % × 1,28 × 1,03): cerca de +4 %;
  - os produtos de excesso continuam com a taxa;
  - o catálogo do seed fica a 30/15/5 e é o semeador que publica a versão nova.
- **D9**: `COBERTURA_ACEITA_SO_GRELHA` entra Provisorio com o valor 0. Os outros `COBERTURA_*` e a definição de `Calibrada` não mudam.
- **D10**: sem cobertura, a cotação responde 200 com `elegivel: false` (antes era só um aviso) e a proposta 422 (antes 400). A verificação de cobertura corre antes da de elegibilidade.
- **D11**: `ZONA_LIMITROFE` passa a querer dizer "zona sem polígono próprio" (Cuando, Cubango, Icolo e Bengo, Moxico Leste). É só um aviso.
- **D12**: o endpoint de calibração por fonte e região ainda não existe (TODO(P11b)). Em `EstacaoParcial`, `recursosEmFalta` aponta para `PUT /fontes/{id}/margens`.
- **D13**: nos catálogos, os valores sem descrição própria repetem o rótulo.
- **D14**: os ecrãs agregados reutilizam os services de cada recurso, com a mesma autorização, o mesmo mascaramento e as mesmas `proximasAccoes`.
  - Uma secção que o perfil não pode ver vem `null`: o Cliente não recebe eventos nem indemnizações no ecrã da apólice.
  - O painel do Gestor serve também o Operador (`PodeVerCarteira`).
- **D15**: os endpoints `/cobertura/*` passam de "qualquer autenticado" para `PodeVerCarteira` (Gestor, Operador).
- **D16**: `criarMissao` aparece nas `proximasAccoes` de uma apólice activa só para quem pode criar missões (Gestor, Operador).

## Testes alterados (conscientemente)

| Ficheiro | Teste | Porquê |
|---|---|---|
| `ParametrosJustificadosTests.cs` | `Oficial_SemReferencia_ERejeitado` | a parte do CSV espera agora `PARAMETRO_ESTADO_SO_POR_HOMOLOGACAO` (D6) |
| | `Importar_DuasVezes_EIdempotente`, `Importar_Simulado_MostraAntesEDepois_SemGravar`, `Importar_ValidaCodigoUnidadeEIntervalo_ENaoGravaNada` | o CSV passa a usar `Provisorio` com justificação; a simulação verifica os campos novos |
| | `Pendentes_ListaIlustrativosEProvisorios_ComPergunta` | o parâmetro passa a Oficial por `AlterarAsync`, não pelo CSV |
| `CoberturaZonasTests.cs` | `Proposta_BloqueadaSemCobertura…` | 400 → 422; a cotação vem não elegível, com `ESTACAO_FORA_DO_RAIO` em `motivosRecusa` (D10) |
| | `Mapa_21Zonas…` | usa o Operador em vez do Cliente (D15) |
| `SegurancaTests.cs` | verificação da matriz | o Inspector aparece agora em duas políticas de missões (`PodeVerMissoes`, `PodeExecutarMissoes`) |
| `ParcelaCulturasTests.cs` | construtor do `ParcelaService` | recebe `IActorContext` |
| `Falsos.cs` | `ParcelaRepositorioFalso` | implementa `ListByAgricultorAsync` |

## Migrações geradas (não aplicadas)

| Migração | Conteúdo | Aditiva |
|---|---|---|
| `20261216140532_CoberturaZonas` (já existia na branch antes do fecho) | tabela de zonas geográficas | sim |
| `20261216194800_MissoesInspector` (nova) | `CreateTable missoes` e 3 índices; FKs `Restrict` para parcelas, eventos de sinistro e utilizadores | sim: sem drops nem renomeações |

A API aplica-as sozinha no arranque (`Database:ApplyMigrationsOnStartup`). Para as aplicar à mão numa base **local**:
```bash
cd Backend
DOTNET_ROLL_FORWARD=Major dotnet ef database update --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api
```
(`DOTNET_ROLL_FORWARD=Major` só para a ferramenta `dotnet ef` 10, nunca nos testes.) **Não** correr contra a base da Render.

Para gerar o script SQL e revê-lo antes:
```bash
DOTNET_ROLL_FORWARD=Major dotnet ef migrations script 20261216121107_FluxoReal 20261216194800_MissoesInspector --idempotent \
  --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api -o /tmp/fecho.sql
```

## A confirmar com a NOSSA

1. Se o Cliente pode emitir a apólice ele próprio (D3).
2. As probabilidades e as percentagens de pagamento dos níveis, e o carregamento: hoje são ilustrativos (D8).
3. O imposto sobre o prémio (`IMPOSTO_POR_DEFINIR`).
4. Se se vende com só grelha de satélite (`COBERTURA_ACEITA_SO_GRELHA`) e os mínimos de cobertura: 10 anos de série, 80 % de completude, raio de 50 km.
5. Quem pode criar missões, e se o relatório do Inspector deve poder suspender um pagamento (hoje não pode).
6. As perguntas sobre os dados em `docs/datasets-nossa.md`: unidade, hora do dia, códigos de falta, estações virtuais, licença.

## Fora do âmbito (não tocado)

Ingestão e fontes (CHIRPS, INAMET, GGPEN), desempenho da importação, limpeza de zeros e duplicados, backtest e calibração.
