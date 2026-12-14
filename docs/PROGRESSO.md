# Progresso (execução autónoma de 12/12/2026)

## Fase 0 — Estado
- **Feito:** branch `dev`, árvore limpa, igual a `origin/dev`. Endpoints do P2 presentes (eventos INAMET/GGPEN, notificações, explicação, painel/resumo, demo a/b/b2/avancar/DELETE) e `IClock` em Africa/Luanda (`LuandaClock`). Build verde, 31/31 testes.
- **Por fazer:** nada.
- **Como verificar:** `cd Backend && DOTNET_ROLL_FORWARD=Major dotnet test CadeLabs.sln`.

## Fase 1 — Transversais
- **Feito:** CORS confirmado (`AllowAnyHeader` + `AllowAnyMethod` para as origens de `Cors:AllowedOrigins`). `DemoActorMiddleware` lê `X-Demo-Perfil`/`X-Demo-Utilizador` para `IActorContext` (por omissão: Sistema). Entidade `RegistoAuditoria` (tabela `registos_auditoria`), `AuditoriaService`, `GET /api/v1/auditoria?entidade&actor&limit`. Auditados até agora: criação/recusa de apólice, pagamento do prémio, cenários demo, DELETE /demo (os restantes entram nas fases 2–4).
- **Por fazer:** migração (Fase 6).
- **Como verificar:** `curl -H 'X-Demo-Perfil: FuncionarioNossa' -H 'X-Demo-Utilizador: Ana%20Lu%C3%ADsa' -X POST .../demo/cenarios/b2` e depois `GET /api/v1/auditoria?actor=ana`.

## Fase 2 — Parâmetros versionados
- **Feito:** `ProdutoSeguro` ganhou `Versao`, `ProdutoRaizId`, `MotivoAlteracao`, `CriadoPor`, `MinimoCoberturaDadosPercentual` (0,80) e `LimiteAutorizacaoAutomatica` (1 000 000), todos com default ou nullable. Índice único filtrado (uma versão activa por cultura) e índice único (raiz, versão). O motor e a explicação lêem o mínimo de dados da versão contratada pela apólice. `ParametrosProdutoValidator` com todas as regras e mensagens simples. Endpoints: `GET /produtos`, `GET /produtos/{id}/versoes`, `POST /produtos/{id}/simular-impacto` (nunca grava), `POST /produtos/{id}/versoes` (201, transacção, auditado).
- **Por fazer:** migração (Fase 6); testes (Fase 5).
- **Como verificar:** ver `docs/PARAMETROS.md` (receita "gatilho da Fase 2 de 90 para 70 mm").

## Fase 3 — Casos, decisões e autorização
- **Feito:** entidades `Caso` (PR-0001 sequencial) e `CasoEvento`; `Indemnizacao` ganhou `AutorizadoPor/Em` e `PagoEm` e os estados `AguardaAutorizacao`, `Autorizada`, `Suspensa`. Regras puras em `Domain/Regras` (`RegrasIndemnizacao`, `RegrasCaso`). O motor abre casos automaticamente (fase suspensa → DadosInsuficientes; valor > limite → AguardaAutorizacao + caso de prioridade alta; ≤ limite → Autorizada automaticamente). Endpoints `/casos` (POST, GET, GET {id}, mensagens, decisao) e `/indemnizacoes` (GET, autorizar, confirmar-pagamento-simulado). Todas as acções gravam auditoria e notificam o agricultor com uma mensagem simples. DELETE /demo apaga também os casos [DEMO].
- **Por fazer:** testes (Fase 5), migração (Fase 6).
- **Como verificar:** criar o cenário C (Fase 4) → `GET /casos?tipo=DadosInsuficientes`; carteira → `GET /indemnizacoes?estado=AguardaAutorizacao` → `POST /casos/{id}/decisao {"tipo":"AutorizarPagamento"}`.

## Fase 4 — Indicadores e séries
- **Feito:** `GET /painel/indicadores?provincia=` (calculador puro `IndicadoresCalculator` + `IndicadoresRepository`), com as fórmulas na resposta. `GET /estacoes/{id}/observacoes?de&ate`. `serieDiaria` em cada fase e `indemnizacao` no topo de `/apolices/{id}/explicacao`. Demo: `POST /demo/cenarios/c` (floração com 20/30 dias → suspensa + caso) e `POST /demo/carteira` (12 apólices em 5 províncias). O DELETE /demo já cobre ambos (todos são agricultores "[DEMO]").
- **Por fazer:** testes (Fase 5), migração e validação com curl (Fase 6).
- **Como verificar:** `POST /demo/carteira` e depois `GET /painel/indicadores`.

## Fase 5 — Testes
- **Feito:** 78 testes verdes (eram 31), todos sem BD, com repositórios falsos (`tests/CadeLabs.Tests/Falsos.cs`): validação de parâmetros (`ParametrosProdutoValidatorTests`), versionamento e simulação de impacto (`VersionamentoProdutoTests`: a apólice antiga mantém a versão, a v1 não é editada, a transacção tem 2 gravações, a simulação não grava), máquina de estados e regra do limite (`RegrasIndemnizacaoTests`, `IndemnizacaoServiceTests`: 403 para Agricultor/Inspector, pagamento só de Autorizada e idempotente, o valor nunca muda), decisões possíveis (`RegrasCasoTests`), indicadores (`IndicadoresCalculatorTests`: pessoas ≠ fazendas, sinistralidade 15 000 ÷ 40 000 = 0,375), mínimo de dados vindo da versão (`QualidadeDadosVersaoTests`).
- **Por fazer:** nada.
- **Como verificar:** `cd Backend && DOTNET_ROLL_FORWARD=Major dotnet test CadeLabs.sln`.

## Fase 6 — Migração e validação
- **Feito:**
  - Migração aditiva `20261212014949_AdicionarParametrosCasosAuditoria`: sem Drop nem Rename no `Up`, com o `UPDATE` de preenchimento. Gerada, não aplicada à BD partilhada (ver PENDENCIAS.md).
  - Validação ponta a ponta com curl contra uma BD Postgres 16 descartável:
    - CORS preflight com os cabeçalhos `X-Demo-*`;
    - cotação real (27 686,40 AOA);
    - cenário A + avançar ×3 (230 000 AOA, autorizada pela regra automática, `serieDiaria` com 30 pontos);
    - cenário C (floração suspensa com 20/30 dias, depois 10 leituras INAMET → fechada, 35 000 AOA, caso Decidido);
    - carteira ×2 (idempotente);
    - indicadores;
    - simular-impacto (gatilho 90 → 70: −310 000 AOA na carteira);
    - nova versão (201); tentar criar uma versão a partir da v1 → 400;
    - caso acima do limite: 403 para o Agricultor, 400 sem motivo, Suspender → Retomar → Autorizar → Pagar (idempotente);
    - o agricultor não vê notas internas;
    - auditoria filtrada por actor;
    - DELETE /demo remove tudo o que é [DEMO].
  - Todas as respostas entre 10 e 300 ms; os cenários de demo demoram até 2,5 s. Nenhum erro no log.
  - Bug encontrado e corrigido: `GET /casos` dava 500 (consulta EF não traduzível).
- **Também:** `POST /indemnizacoes/{id}/suspender` e `/retomar` (79 testes verdes; validados com curl: 403, 400 e 200).
- **Por fazer:** aplicar a migração ao prod (decisão tua).
- **Como verificar:** ver os passos em RELATORIO_FINAL.md, secção "Como testar".

## Documentação (final)
- **Feito:** `API.md`, `PARAMETROS.md`, `INDICADORES.md`, `PENDENCIAS.md` e `RELATORIO_FINAL.md` (com as 10 verificações e os commits sugeridos).
- **Estado final:** build com 0 erros e 0 avisos; 79/79 testes; API local e contentor Postgres parados; nenhum commit feito.

---

# P4 · Correcções e acabamento do front (12/12/2026, tarde)

A sessão foi interrompida a meio (o computador travou) e retomada. Antes de continuar, cada item já feito foi conferido no código e no browser. Nenhum commit.

## §2 P0 (estragam a demonstração): feito
| # | Estado | Como ficou | Verificado |
|---|---|---|---|
| 1 | ✅ | `usePedido` separa *identidade* (agricultor, apólice, filtros, modo) de *versão*: dados de outro agricultor nunca ficam à vista enquanto recarrega. Notificações guardadas com o dono (`agricultorId|modo`); o polling recomeça logo ao mudar de agricultor, de modo ou de dados. | Percurso A → B → B2 (cultura) → B2 (prazo) → C sem reload: nenhum ecrã mostra o nome nem a recusa de outro agricultor; o aviso GGPEN aparece no Início de C. |
| 2 | ✅ | O pluviómetro e a explicação só mostram valor com a fase **fechada** (valor do servidor) ou no simulador (rotulado "simulação"). Fase aberta: "Fase em curso · faltam X dias". Sem leituras: "Ainda sem leituras (não é zero)", sem valor. Severidade e conta só com fase fechada. | B ao dia 10: nem "Se a fase fechasse hoje" nem 245 000 AOA. |
| 3 | ✅ | O seletor de perfil entra directamente na área do perfil (agricultor: o último escolhido ou o [DEMO] mais recente). Todos os cenários (incluindo B2) entram no agricultor do cenário. A guarda redirecciona para a área da sessão, não para a entrada. | Seletor → `/nossa`; A, B, B2, C → `/agricultor`. |
| 4 | ✅ | `capacidadesStore` com 3 estados (`aSondar`/`sim`/`nao`); `ExigeFuncao` mostra "a carregar" enquanto sonda e o painel "ainda não existe" só depois de 404/405/501. Gramática: "As missões … ainda não existem". | Amostragem a cada 50 ms em Casos, Parâmetros, Auditoria, Indemnizações, Eventos…: o painel nunca apareceu. |
| 5 | ✅ (fecho na retoma, ver §4 achado 10) | Container queries nos cartões (pluviómetro, cenário, cálculo); `min-width: 0` nos filhos; coluna "O seu contexto" só ≥ 1200 px (entre 1024 e 1199 vai para uma faixa). | Simular passo 4 a 1040/820/768/390/320 px sem sobreposição (pluviómetro × deslizador × conta); zoom 200 % sem scroll horizontal. |
| 6 | ✅ | `formato.ts`: `Intl.DateTimeFormat('pt-AO', { timeZone: 'Africa/Luanda' })`; instantes sem "Z" tratados como UTC; datas só-dia formatadas sem `Date` (não mudam de dia). | Auditoria às 13:09 com a hora de Luanda 13:11; 31/12 23:30 UTC aparece como 01/01/2027 00:30. |

## §2 P1: feito
| # | Como ficou |
|---|---|
| 7 | Back: só notifica a **primeira** leitura de cada fase (`EventoProcessor`). Front: leituras diárias antigas agrupadas por semana em "Avisos"; toast só para marcos; máximo 2 toasts, 5 s, com botão fechar, no topo direito (no telemóvel acima da navegação). |
| 8 | Back (`DemoActorMiddleware`) e front (`http.ts`): pedidos a `/demo/*` e `POST /eventos/*` ficam sempre com actor "Sistema (demo)". Verificado: "Confirmou o pagamento simulado" → Ana Sebastião (NOSSA); "Carregou um cenário" → Sistema (demo); "Calculou" → Sistema, regra automática. |
| 9 | `dominio/rotulos.ts` (mapa único) + `limparTexto`; usado em toasts, consola, auditoria, casos. Teste `rotulos.test.ts`; o percurso procura enums crus, "undefined" e "NaN" em todos os ecrãs: nenhum. |
| 10 | Texto "o servidor ainda não tem 'autorizar'" removido (o ecrã antigo `IndemnizacoesServidor` foi apagado). Plural com `Intl.PluralRules` (`plural()`). Separador "· semeado a …" e "Valor seguro" em linhas próprias. |
| 11 | `componentes/Dialogo.tsx`: `<dialog>` modal, foco inicial em Cancelar, Esc fecha, foco volta ao botão; mostra PAGAMENTO SIMULADO, beneficiário, apólice, valor e consequência. Verificado: sem `confirm()` nativo. |
| 12 | A última decisão sai da lista de mensagens (aparece só no bloco "Decisão"). |
| 13 | Início da apólice recusada mostra "Motivo: …" (ou um texto seguro se o servidor não mandar motivo). |
| 14 | `CampoMontante`: "500 000" enquanto escreve, cursor preservado, guarda só dígitos, validação > 0. |
| 15 | Indemnizações em 4 colunas (passos calculado/autorizado/pago numa lista); auditoria em 4 colunas; tabelas com scroll e sombra indicativa; KPI com `clamp()` e números tabulares. |
| 16 | Consola: estação pré-seleccionada a da apólice do agricultor activo; "Avançar 10 dias" com explicação depois do B2. |
| 17 | Fase suspensa: "não decidido (dados insuficientes)", sem 18,33 % nem conta. |

## §2 P2 (backend)
- **18:** opção b): o Inspector só aparece no modo contingência, com o rótulo "Protótipo de ecrãs (dados de exemplo)". Mais barato e honesto do que uma migração nova contra a BD partilhada.
- **19:** desencontros da `PENDENCIAS.md §4` resolvidos no front (corpo plano em versões, rota `confirmar-pagamento-simulado`, sonda em vez de `POR_PUBLICAR`, fórmulas locais em vez de `GET /formulas`).
- **20:** já era idempotente (leitura com upsert por estação+dia, evento por fonte+estação+dia, notificação deduplicada por título). Agora coberto por `IngestaoChuvaIdempotenteTests` (3 testes).

## §3 Cor e tipografia: feito
Fontes do front anterior (Manrope + DM Mono, commit `b337662`), paleta como tokens em `tokens.css`, regras em `acabamento.css`: cabeçalho verde floresta com acento milho, superfícies alternadas, chips com fundo suave + ícone + texto, KPI com faixa por tipo, zonas de chuva no pluviómetro, banner PAGAMENTO SIMULADO escuro.

## §4 Pior caso (break-ui)
- Fixture `[DEMO] worst-case` em `api/mock/index.ts` (`semearPiorCaso`), ligado por `?data=worst` **só em desenvolvimento** (força o mock, guarda à parte, faixa violeta a avisar).
- Contém: nome longo (`Aleksandra Wiśniewska-Kowalczyk…`), "Jo", nome com acentos e apóstrofo; email sem pontos de quebra; NIF de 31 caracteres; fazenda com 80; 0 / 1 / 1 000 apólices, casos e auditoria; 0, 1 e 999 999 999 AOA; 0,01 mm e 1 234,5 mm; recusa sem motivo, caso sem mensagens, missão sem relatório, apólice sem estação; datas a 31/10, 30/11 23:10 UTC e 31/12 23:30 UTC.
- **Achados (antes de corrigir):**
  1. Visão geral a 390 px: tabela "Qualidade dos dados por estação" alargava a página 89 px. Também no detalhe do caso (30 px a 820, 66 px a 390).
  2. Eventos a 390 px: "12/12/2026 a 10/01/2027" sem quebra (12 px).
  3. Quanto vou receber com 999 999 999 AOA: alargava 91 px a 1040.
  4. Indicadores a 320 px com montantes de 10 dígitos: 32 px.
  5. Indemnizações a 390 px: 310 px de scroll da página; causa: rótulos `.sr-only` (absolutos) dentro da tabela escapavam ao recorte do contentor de scroll.
  6. Menu lateral do funcionário cortava "Produtos e parâmetros".
  7. Cabeçalhos de colunas numéricas em mono (pareciam código).
  8. Listas de 1 000 linhas sem paginação.
  9. Apólice recusada sem motivo: a lista não dizia nada.
  10. **Simular passo 4 (item 5) ainda sobreposto** a 768–1280 px com a coluna de contexto: o texto do pluviómetro invadia o deslizador e "A conta" (o pluviómetro escolhia o layout pela largura do cartão inteiro). O primeiro teste não o apanhava porque só media a caixa do pluviómetro; o teste novo mede cada elemento de texto.
  11. Consola no servidor: "Avançar 10 dias" activo no cenário C, mas o back responde 400 ("Só os cenários A e B avançam.").
  12. Mock: "Margem: 21 000 × 28,000000000000004%" (resto de vírgula flutuante).
- **Correcções:** tabelas fora de `.tabela-rolar` passam a ter scroll num cartão < 560 px; `.tabela-rolar { position: relative }`; valores das fases e indicadores partem em espaços (só num cartão ≤ 360 px o número pode partir: decisão de design); menu lateral parte em duas linhas; `th.num` na fonte do corpo; pluviómetro numa coluna quando a grelha está em 2 colunas (1440 → 320 px sem sobreposição); "Avançar" desactivado no C com explicação; percentagens arredondadas no mock; paginação "Mostrar mais" (50 por vez; 20 nas apólices do agricultor; 10 + "e mais N" na ficha do agricultor); texto seguro para recusa sem motivo.
- **Resultado:** 1280/1040/820/768/390/320 px e zoom 200 %, os 4 agricultores e 10 ecrãs do funcionário: 0 scroll horizontal, 0 enums crus, 0 erros de página.

## §5 Movimento: feito
Só `transform`/`opacity`, curva `cubic-bezier(0.23, 1, 0.32, 1)`, < 300 ms (pluviómetro 360 ms, uma vez). Diálogo de 0,95 a 1. Toasts com transição + `@starting-style`. Hover só com `(hover: hover) and (pointer: fine)`. `prefers-reduced-motion`: só fade curto.

## §6 Verificação
- `dotnet build`: 0 erros; `dotnet test`: **82/82** (eram 79).
- Front: `npm run build` sem erros; `npx oxlint` 0 erros e os mesmos 5 avisos `only-export-components` que já existiam; `npx vitest run` 21/21.
- Percurso no browser (Chrome headless, API local + Postgres descartável em Docker, Vite em :5173), sem reload: A (+3 avanços) → B (+1) → B2 cultura → B2 prazo → C (+3) → GGPEN → Simular até pagar o prémio → Comunicar problema (PR-xxxx) → Funcionário (todas as páginas, simular impacto, caso de dados insuficientes, indemnizações, auditoria). Pagamento com o diálogo testado num percurso à parte (o cenário B apaga o A no back, porque partilham estação e datas).
- Capturas em `docs/capturas/` (1280, 820, 390 px).
