# Relatório final — sessão autónoma (12/12/2026, noite)

Branch `dev`. **Nada foi commitado.** Não houve push, stash nem troca de branch. Build: 0 erros e 0 avisos. Testes: **79/79 verdes** (eram 31).

## O que ficou pronto

| Fase | Resultado |
|---|---|
| 1 | Cabeçalhos `X-Demo-Perfil`/`X-Demo-Utilizador` (middleware + `IActorContext`). CORS aceita-os. **Auditoria** de todas as acções relevantes em `registos_auditoria` + `GET /auditoria`. |
| 2 | **Parâmetros versionados:** cada produto tem versões e a apólice fica na versão contratada. Validação completa, `simular-impacto` (não grava, recalcula com a chuva real) e publicação de versão em transacção, com motivo e autor. `minimoCoberturaDadosPercentual` e `limiteAutorizacaoAutomatica` por versão. |
| 3 | **Casos** (DadosInsuficientes e IndemnizacaoAcimaDoLimite automáticos; Reclamacao e Outro manuais), linha do tempo, mensagens internas/visíveis, 6 decisões. **Indemnizações** com o estado ligado ao limite: autorizar, suspender, retomar e pagamento simulado idempotente. O valor nunca é editado. 403 para Agricultor e Inspector nas acções de funcionário. |
| 4 | `GET /painel/indicadores?provincia=` (carteira, sinistros, clima, casos, por província, fórmulas). `GET /estacoes/{id}/observacoes`. `serieDiaria` + `indemnizacao` na explicação. Demo: cenário **C** (dados em falta → suspensa → caso → dados chegam → paga) e **carteira** de 12 apólices em 5 províncias. |
| 5 | 48 testes novos, sem BD (repositórios falsos): validação, versionamento, máquina de estados, limite, casos, indicadores, mínimo de dados vindo da versão. |
| 6 | Uma migração aditiva gerada e validada numa BD descartável; validação completa com curl (ver PROGRESSO.md, Fase 6). Bug encontrado e corrigido (`GET /casos` dava 500). |
| Docs | `docs/API.md` (com JSON reais), `docs/PARAMETROS.md` (com a receita 90 → 70 mm), `docs/INDICADORES.md` (10 indicadores, cada um com uma frase para o júri), `DECISOES.md`, `PENDENCIAS.md`, `PROGRESSO.md`. |

## O que não ficou

- **A migração não foi aplicada** à BD partilhada. **Atenção:** a API aplica as migrações ao arrancar, por isso o próximo deploy da API aplica-a. Ver PENDENCIAS.md §1.
- **Missões (Fase 7)** não foram feitas: precisavam de uma segunda migração.
- **O front não foi tocado.** Há outra sessão a alterá-lo (ficheiros por commitar em `front/frontend`), com algumas rotas e formatos diferentes dos do backend. Ver PENDENCIAS.md §4.

## Endpoints novos

`GET /auditoria` · `GET /produtos?incluirInactivas` · `GET /produtos/{id}/versoes` · `POST /produtos/{id}/simular-impacto` · `POST /produtos/{id}/versoes` · `GET|POST /casos` · `GET /casos/{id}` · `POST /casos/{id}/mensagens` · `POST /casos/{id}/decisao` · `GET /indemnizacoes` · `POST /indemnizacoes/{id}/autorizar|confirmar-pagamento-simulado|suspender|retomar` · `GET /painel/indicadores` · `GET /estacoes/{id}/observacoes` · `POST /demo/cenarios/c` · `POST /demo/carteira`. A lista completa está em `docs/API.md`.

## Migração

`Backend/src/CadeLabs.Infrastructure/Persistence/Migrations/20261212014949_AdicionarParametrosCasosAuditoria.cs`:
- só adiciona: 9 colunas com valor por omissão ou anuláveis, 3 tabelas e índices, e um `UPDATE` que preenche `ProdutoRaizId`;
- o `Up` não tem nenhum Drop nem Rename;
- `has-pending-model-changes` diz "No changes";
- correu do zero num Postgres 16 descartável.

Estado: **gerada, não aplicada**.

## Como correr

```bash
cd Backend
DOTNET_ROLL_FORWARD=Major dotnet build CadeLabs.sln -nodeReuse:false
DOTNET_ROLL_FORWARD=Major dotnet test CadeLabs.sln

# API local contra uma BD descartável (nunca contra o prod sem querer):
docker run -d --rm --name cadelabs-teste -e POSTGRES_PASSWORD=teste -e POSTGRES_DB=cadelabs -p 127.0.0.1:55432:5432 postgres:16
cd src/CadeLabs.Api/bin/Debug/net8.0   # o dll da build (o dotnet run aplicaria o launchSettings)
env -u DATABASE_URL DOTNET_ROLL_FORWARD=Major ASPNETCORE_ENVIRONMENT=Staging PORT=5099 \
  ConnectionStrings__Default='Host=127.0.0.1;Port=55432;Database=cadelabs;Username=postgres;Password=teste' \
  dotnet CadeLabs.Api.dll
# API em http://localhost:5099/api/v1
# no fim: Ctrl+C e  docker stop cadelabs-teste
```

`-nodeReuse:false` evita processos MSBuild pendurados (uma build ficou presa 5 minutos por causa disso).

## Como testar (com a API a correr; `F='-H X-Demo-Perfil:FuncionarioNossa'`)

1. `POST /demo/cenarios/a`, depois `POST /demo/cenarios/a/avancar` ×3 → 230 000 AOA, `Autorizada` por "Sistema, regra automática".
2. `POST /demo/cenarios/c` → Floração `SuspensaDadosInsuficientes` (20/30 dias) e caso `DadosInsuficientes` em `GET /casos`.
3. `POST /demo/carteira` → 12 apólices; a 06 fica `AguardaAutorizacao` (2 250 000 > limite).
4. `GET /painel/indicadores`.
5. `POST /produtos/{id}/simular-impacto` com o gatilho da Fase 2 a 70 → variação negativa e `valido: true`.
6. `POST /casos/{id}/decisao` no caso acima do limite: sem perfil → 403; Suspender sem motivo → 400; Suspender → Retomar → Autorizar → 200.
7. `DELETE /demo` → remove tudo o que é `[DEMO]`.

O script completo usado na validação ficou em `/tmp/claude-1000/s/249921066752/scratchpad/validar.sh`. É temporário; copia-o se o quiseres guardar.

## Riscos

1. **Migração automática no deploy:** a migração é aditiva, mas uma API **antiga** a ler a BD já migrada falha nos estados novos de indemnização. Faz o deploy da API nova de uma só vez.
2. **Índice "uma versão activa por cultura":** falha a criação se o prod tiver duplicados activos. Corre o SELECT da PENDENCIAS.md §1 antes do deploy.
3. **Cabeçalhos de perfil não são segurança:** qualquer pessoa pode enviar `X-Demo-Perfil: FuncionarioNossa`. Está bem para uma demo, não para produção.
4. **Demo na BD partilhada:** tudo o que a demo cria está marcado `[DEMO]` e as leituras são `Simulada` (nunca substitui leituras reais). Mesmo assim, as leituras simuladas ficam nas estações reais (Lubango, Huambo…) até ao `DELETE /demo`.
5. **A sinistralidade da demo (cerca de 6,7)** é alta de propósito. Explica ao júri que não é uma carteira real.
6. **O front e o backend divergem** em 3 rotas/formatos (PENDENCIAS.md §4).

## 10 verificações para a manhã

1. `cd Backend && DOTNET_ROLL_FORWARD=Major dotnet test CadeLabs.sln` → 79 verdes.
2. Ler `docs/DECISOES.md`: alguma decisão com que não concordes?
3. Rever o `Up` da migração `20261212014949_AdicionarParametrosCasosAuditoria.cs` (sem Drop, com o UPDATE).
4. No prod: `SELECT "Cultura", count(*) FROM produtos_seguro WHERE "Activo" GROUP BY 1 HAVING count(*) > 1;` → tem de vir vazio antes do deploy.
5. Decidir quando fazer o deploy (é ele que aplica a migração) e confirmar que nenhuma API antiga fica a correr.
6. Em local: cenário C + 10 leituras INAMET → caso `Decidido` e 35 000 AOA.
7. Em local: carteira + `GET /painel/indicadores` → os números fazem sentido para o pitch?
8. Combinar com quem faz o front as 3 divergências (PENDENCIAS.md §4) e tirar os itens já publicados de `POR_PUBLICAR`.
9. Ler a `docs/INDICADORES.md` em voz alta: as frases para o júri soam bem?
10. Fazer os commits (abaixo), **sem** misturar o `front/`, que é trabalho da outra sessão.

## Commits sugeridos (corre tu; eu não fiz nenhum)

Os três grupos são independentes do `front/`. O 1.º compila sozinho; o 2.º precisa do 1.º.

```bash
cd ~/Documentos/Hackathons/HackathonNS

git add Backend/src
git commit -m "feat(backend): parâmetros versionados, casos, autorização de indemnizações, auditoria e indicadores

- X-Demo-Perfil/X-Demo-Utilizador com auditoria de acções
- produtos com versões, simulação de impacto e publicação transaccional
- casos (dados insuficientes, acima do limite, reclamação) com decisões
- indemnizações: autorizar, suspender, retomar, pagamento simulado
- painel de indicadores, séries de observações, demo C e carteira
- migração aditiva AdicionarParametrosCasosAuditoria"

git add Backend/tests
git commit -m "test(backend): validação de parâmetros, versionamento, estados de indemnização, casos e indicadores"

git add docs
git commit -m "docs: API, parâmetros, indicadores, decisões, pendências e relatório final"
```

---

# P4 · Correcções e acabamento do front (12/12/2026, tarde)

Retomada depois de o computador travar a meio. O que já estava feito foi conferido no código e no browser antes de continuar. Detalhe item a item em `PROGRESSO.md` (secção P4); decisões em `DECISOES.md`; o que falta e os comandos em `PENDENCIAS.md` §5 e §6.

## Resumo
- **P0 (1–6):** todos feitos e verificados no browser sem reload: sem fugas entre agricultores, sem estimativas a meio da fase, perfis e cenários entram na área certa, o painel "ainda não existe" nunca pisca, sem sobreposições de 1440 a 320 px nem com zoom de 200 %, e horas em Luanda.
- **Cor e tipografia:** Manrope + DM Mono (as do front anterior), paleta como tokens, cor só com significado.
- **P1 (7–17):** todos feitos (notificações só de marcos, actor certo na auditoria, mapa único de rótulos, plural, diálogo acessível de pagamento, motivo da recusa no Início, montante formatado ao escrever, tabelas sem transbordar, estação pré-seleccionada, "não decidido" nas fases suspensas).
- **P2:** 18 → opção b) (Inspector só no modo contingência); 19 → desencontros resolvidos no front; 20 → já era idempotente, agora com 3 testes.
- **Pior caso:** `?data=worst` (só em dev). 12 achados, todos corrigidos; 0 scroll horizontal, 0 enums crus e 0 erros em 6 larguras × 4 agricultores × 10 ecrãs do funcionário.
- **Movimento:** só transform/opacity, < 300 ms (pluviómetro 360 ms, uma vez), `prefers-reduced-motion` respeitado.

## Verificação
- Back: build 0 erros; **82/82** testes.
- Front: build sem erros; oxlint 0 erros (os mesmos 5 avisos antigos); vitest **21/21**.
- Browser: API local + Postgres descartável (Docker), Vite em :5173. Percurso A → B → B2 (cultura) → B2 (prazo) → C → GGPEN → Simular → contratar → pagar prémio → Comunicar problema → todas as páginas do funcionário; pagamento autorizado → diálogo → pago (simulação) num percurso à parte. Só um pedido falha, e é esperado: a sonda `GET /missoes` (404).
- Capturas em `docs/capturas/` (1280, 820 e 390 px): Início do agricultor (A e C), Simular passo 4, Visão geral, caso de dados insuficientes, Indemnizações, diálogo de pagamento, pior caso e zoom 200 %.

## P4 · commits sugeridos (corre tu; eu não fiz nenhum)

```bash
cd ~/Documentos/Hackathons/HackathonNS

git add Backend/src/CadeLabs.Api/Middlewares/DemoActorMiddleware.cs Backend/src/CadeLabs.Application/Services/EventoProcessor.cs
git commit -m "fix(backend): actor 'Sistema (demo)' na consola e eventos; notificar só a primeira leitura de cada fase"

git add Backend/tests/CadeLabs.Tests/IngestaoChuvaIdempotenteTests.cs
git commit -m "test(backend): chuva INAMET idempotente por estação e data"

git add front/frontend/package.json front/frontend/package-lock.json front/frontend/src/main.tsx front/frontend/src/estilos
git commit -m "style(front): Manrope + DM Mono, paleta do front anterior como tokens, acabamento e movimento"

git add front/frontend/src
git commit -m "fix(front): P4 — cache por agricultor, sem estimativas a meio da fase, perfis, sonda de capacidades, horas em Luanda, rótulos, diálogo de pagamento, paginação e fixture de pior caso"

git add docs
git commit -m "docs: P4 — progresso, decisões, pendências, relatório e capturas"
```


---

# P5 · Unidades de área, culturas por parcela e cobertura nacional (12/12/2026)

## O que mudou
- **A · Áreas:** value object `Area` (ha, m², km²; 4 casas; recusa ≤ 0, < 1 m² e > 100 000 ha). Fazendas e parcelas aceitam `{valor, unidade}` e devolvem `areaHa` + `areaOriginal`. `areaHectares` continua a funcionar. Front: valor + unidade + "0,05 km² = 5 ha".
- **C · 21 províncias e fonte de chuva:** catálogo versionado, com o mapeamento para as 18 antigas. Fonte = estação mais próxima no raio (30 km) ou célula CHIRPS de 0,05°; só recusa sem fonte nenhuma. A fonte e a distância aparecem na cotação, na apólice, nos avisos, no risco de base e na auditoria. Há um importador CSV e uma estação [DEMO] por província (na capital). A chuva entra por `fonteTipo`+`fonteId` e é idempotente.
- **B · Culturas por parcela:** `ParcelaCultura` (até 3 por campanha, soma ≤ 100%), com seguro por cultura (capital = área × % × capital/ha). Há 6 produtos [DEMO] novos e a migração cria 100% para as parcelas existentes. Front: lista de culturas com barra de %. O simulador escolhe a cultura no passo 2 e o resumo mostra a área original, a fonte e a região.
- **D · Regiões e índices:** R1–R7 com época chuvosa "a confirmar"; recusa fora de época (± 15 dias) com as datas. Produtos por (cultura, região), nacional por omissão. `IIndicador`: AcumuladaMm (sem mudanças), CDD (com testes) e SPI (stub). Cada fase escolhe o índice e os passos dizem qual e porquê. Front: cartão de "dias secos seguidos" nas fases CDD.
- **E · GGPEN:** só evidência. Sobe a prioridade do caso (`MotivoPrioridade`) e nunca mexe no valor (testado).
- **Correcções encontradas a validar:** a limpeza da demo falhava por FK em `parcela_culturas` (cenário B dava 500); as fases CDD gravadas eram explicadas em mm; o Contratar mostrava os dias como mm.

## Verificação
- Back: build 0 erros; **142/142** testes (eram 82 na P3; +60 entre a P4 e a P5).
- Front: `tsc -b` e `npm run build` sem erros; oxlint 0 erros (os mesmos 5 avisos antigos); vitest **24/24**.
- API local + Postgres 16 descartável (Docker), com a migração aplicada sobre dados antigos. Com curl: os cenários A, B, B2 (as duas variantes) e C, a carteira, o GGPEN, o importador (linhas boas e más, 403 para o agricultor) e a ingestão idempotente na grelha.
- Browser (Chrome headless pelo DevTools Protocol, Vite em :5173 contra a API local):
  1. fazenda de 0,05 km² → "0,05 km² = 5 ha";
  2. parcela de 3 ha: 110% recusado na hora, depois Milho 60% / Feijão 40%;
  3. simular Feijão: 1,2 ha × 180 000 = 216 000 AOA, estação INAMET Lubango a 7 km, R6, fase CDD em dias; contratar e pagar → apólice activa;
  4. lavra no Cuando a 40 000 m², longe de qualquer estação → **grelha CHIRPS** (célula a 4 km), R7;
  5. sementeira a 20/06/2027 → recusa fora de época, com as datas;
  6. 7 dias de chuva → "Quanto choveu" (fase 1 em mm, fase 2 em dias secos) e "Clima e dados" da NOSSA (21 províncias, filtro por tipo, badges "Estação de exemplo [DEMO]" e "Simulada");
  7. decisão do cenário A em "Eventos e decisões" (índice "chuva acumulada", resultados iguais aos de antes).

## Por confirmar
Estações reais, janelas das regiões, calendários por cultura, parâmetros dos produtos [DEMO], coordenadas das capitais e raio. Detalhe em PENDENCIAS.md §7.2.

## Antes do deploy
A migração **não foi aplicada** à BD partilhada. A API aplica-a sozinha ao arrancar, e o seeder cria 16 estações [DEMO] e até 6 produtos [DEMO]. Correr as verificações SQL de PENDENCIAS.md §7.1 antes e depois.

## Commits sugeridos (corre tu; eu não fiz nenhum)

O working tree tem também o trabalho da P3/P4, que ainda não está em commit. Se ainda não fizeste os commits da P4 (secção acima), faz esses primeiro. Há ficheiros do front com alterações das duas fases (`Fazendas.tsx`, `Simular.tsx`, `Contratar.tsx`, `Clima.tsx`, `nossa/Eventos.tsx`, `api/tipos.ts`, `api/mock/index.ts`, `estilos/componentes.css`). Para os separar, usa `git add -p`, ou junta P4 e P5 num só commit do front.

```bash
cd ~/Documentos/Hackathons/HackathonNS

# 1. Domínio
git add Backend/src/CadeLabs.Domain
git commit -m "feat(domain): área com unidade, culturas por parcela, 21 províncias, regiões R1–R7, índices e fonte de chuva"

# 2. Aplicação e API
git add Backend/src/CadeLabs.Application Backend/src/CadeLabs.Api
git commit -m "feat(api): áreas ha/m²/km², ParcelaCultura, fonte estação/CHIRPS, época por região, CDD/SPI, importador de estações, GGPEN só evidência"

# 3. Infraestrutura e migração
git add Backend/src/CadeLabs.Infrastructure
git commit -m "feat(db): migração AdicionarCoberturaNacional (aditiva + 2 excepções documentadas), seeder [DEMO] de estações e produtos, limpeza de parcela_culturas na demo"

# 4. Testes
git add Backend/tests
git commit -m "test(backend): áreas, culturas por parcela, fonte de chuva, CDD, regiões, GGPEN e cotação P5"

# 5. Front
git add front/frontend/src
git commit -m "feat(front): área com unidade, culturas com barra de %, simular por cultura, fonte de chuva, 21 províncias, Clima e dados com filtros, fases CDD em dias"

# 6. Docs
git add docs
git commit -m "docs: P5 — API, parâmetros, decisões, pendências, relatório e modelo de estações"
```
