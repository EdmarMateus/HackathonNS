# Integração front ↔ backend (AgroProtecção · Paramétrica Angola)

Documento vivo. Estado: **I0 a I8 concluídas** (17/12/2026). Falta só o que está em "Passos manuais do Dalton" e em "Pendências".

- Branch: `feature/integracao-backend`.
- **Nunca** `git add`, `commit` nem `push` pelo agente. Os commits sugeridos estão em `front/COMMITS-SUGERIDOS.md`.
- Fonte de verdade do contrato: `docs/openapi.json`. Contrato e regras: `docs/front/paineis.md`, `docs/API.md`, `docs/seguranca.md`.
- Front: `front/frontend`. App viva: `src/main.tsx` → `src/Aplicacao.tsx` → `src/perfis/{Entrada,Layouts}.tsx` + `src/ecras/**`.

## Ambientes
| Front (Vercel) | Ramo | API (Render) | `ASPNETCORE_ENVIRONMENT` |
|---|---|---|---|
| https://cadelabs-dev.vercel.app | `dev` | https://cadelabs-api-dev.onrender.com | Staging |
| https://cadelabs.vercel.app | `main` | https://cadelabs-api-prod.onrender.com | Production |

- O front lê o URL só de `VITE_API_URL` (`src/api/config.ts`). Sem a variável usa a mesma origem.
- Em local: `API_PROXY_ALVO=http://127.0.0.1:<porta>` põe o `vite dev` a encaminhar `/api` e `/health` (sem CORS). Ver `.env.example`.
- `VITE_DEMO=1` (opcional, desligado por omissão) mostra o ecrã `/nossa/demo` ao Gestor. **Nunca** no projecto `main`.
- O front nunca envia `X-Demo-*`: só `Authorization: Bearer` (removido do `http.ts` na I1).

## Regras transversais (cumpridas em todos os ecrãs)
- Português de Angola. Dinheiro com `aoa()` (`Intl.NumberFormat('pt-AO', AOA)`). Datas com `data()` e `dataHora()` no fuso `Africa/Luanda`. Plural com `plural()`.
- Pagamentos sempre simulados:
  - `FaixaSimulado` no A07, no A09, no N07 e no N11;
  - "pago" ou "recebido" só com `Pago`, `Recebida` ou `PagaSimulada` (`estadoPagamentoTexto`);
  - o prémio confirmado diz "(simulado)".
- Parâmetros `Ilustrativo` levam a etiqueta "valores ilustrativos" (`EtiquetaIlustrativa`). O CHIRPS nunca aparece como fonte que decide: a zona mostra a fonte Principal; o hub e o A04 dizem que o CHIRPS é só apoio.
- Telefone sempre mascarado. O completo só no I02 ("Ver contacto do agricultor" → `/missoes/{id}/contacto`).
- O NIF só é pedido no registo e nunca é mostrado.
- Paginação: os serviços usam `pagina()` → `obterPagina`, que envia sempre `pagina` e `tamanho` (máx. 100).
- Idempotency-Key, sempre uma chave por acção e reutilizada nos reenvios:
  - campo (proposta de visita, preparação, check-in, evidência, relatório);
  - pagamentos (simular prémio, confirmar prémio, autorizar, rejeitar);
  - casos (submeter, anexos);
  - resposta à visita.
- `SEPARACAO_DE_FUNCOES`: o N11 mostra uma mensagem clara e esconde o botão "Autorizar", também quando `podeAutorizar` vem falso.
- Adiados: CSV, preferências e âmbito regional aparecem como "em breve"; os relatórios exportáveis como `SemEndpoint`.

## Checklist de fases
Verificação comum, sempre depois de os ficheiros estarem no disco: `cd front/frontend && npm run build && npm run lint && npx vitest run`. O backend usa `DOTNET_ROOT=/usr/lib/dotnet dotnet test Backend/tests/CadeLabs.Tests`.

- [x] **I0** Base: cliente HTTP, tokens, erros, idempotência, paginação, tipos gerados, inventário. (Verificação: `npm run build` e `vitest`.)
- [x] **I0b** Backend aditivo (sem migration):
  - CORS nos `appsettings` (base e Development) com os dois fronts;
  - 7 endpoints de leitura: `GET /parcelas/{id}/zona`, `/apolices/{id}/eventos`, `/apolices/{id}/pagamentos`, `/visitas`, `/backtest`, `/calibracao`, `/ficheiros-dados`.
  - Verificação:
    - `dotnet test --filter AreaFrontTests` → 11/11;
    - suite completa → 726 aprovados, 0 falhas, 9 ignorados;
    - `tools/gerar-openapi.sh` → 257 caminhos (eram 255; nenhum caminho nem método desapareceu, verificado por script);
    - `npm run gerar:tipos` → 380 schemas;
    - `docs/front/paineis.md` § C.
- [x] **I1** Login real e registo do Cliente com NIF:
  - `/auth/eu` dá as permissões; `retomarSessao()` no arranque; refresh proactivo e reactivo;
  - guardas de rota no `Layout` por perfil (sem sessão → entrada; outra área → a sua);
  - logout com `/auth/sair`;
  - sem "Trocar perfil", sem rodapé de protótipo, sem consola demo nem `X-Demo-*` no bundle (verificado com `grep` em `dist/`).
- [x] **I2** Agricultor A01 a A12 (`src/ecras/agricultor/{Lavra,Seguro,Apoio}.tsx`):
  - início, fazendas e parcelas, zona (A03 novo), chuva com dias em falta como traço;
  - simular, propostas, pagamento do prémio, apólices e detalhe;
  - eventos e pagamentos (A09 novo), reportar problema com fotos (2 MB, máx. 6), pedidos e visitas (A11 novo, com resposta), avisos e conta.
- [x] **I3** Funcionário (`src/ecras/nossa/{Painel,Operacao}.tsx`):
  - visão geral (resumo, evolução, fila, pesquisa por referência), distribuição nas 21 províncias, agricultores, produtos;
  - propostas e apólices (emitir), cobranças (confirmar simulado), pagamentos (autorizar e rejeitar com `SEPARACAO_DE_FUNCOES`);
  - eventos (aprovar e rejeitar em revisão), casos e triagem e decisão, missões (criar e cancelar);
  - relatórios e equipa (auditoria, utilizadores, segurança).
- [x] **I4** Hub N08 com 6 separadores (`Dados.tsx`):
  - fontes, cobertura, qualidade e conflitos;
  - ficheiros: prévia, aceitar ou rejeitar o lote, lista;
  - backtest e calibração: lançar e listar.
- [x] **I5** N05 (`Regras.tsx`):
  - parâmetros com estado, origem, justificação e versões (alterar só com `PodeConfigurar`);
  - versões de produto com simulação de impacto obrigatória antes de publicar.
- [x] **I6** Inspector offline-first:
  - fila `src/campo/fila.ts`: guardada em IndexedDB e reenviada item a item com a mesma chave; um 429 pára a volta e um 4xx marca a operação como recusada;
  - ecrãs I01, I02 e I08 (`Campo.tsx`);
  - 4 testes em `fila.test.ts`.
- [x] **I7** Demo em `/nossa/demo`: só com `VITE_DEMO=1` e só para o Gestor. Cenários A, B, B2 e C, avançar, fluxos, carteira e limpar.
- [x] **I8** Consistência:
  - removidos `api/client.ts`, `contrato.ts`, `adaptadores.ts`, `api/mock/`, `estado/modo.ts` e as pastas antigas `perfis/agricultor|nossa|inspector`;
  - o teste de contrato passa a validar método e caminho de cada chamada de `servicos.ts`;
  - corrigidos 2 erros apanhados pelo smoke (NIF no registo e `dataLimite` da missão como data).
  - Verificação final:
    - `npm run build` → OK;
    - `npm run lint` → 0 erros;
    - `vitest` → 36/36;
    - backend: ver "Validação final".

## Validação final (17/12/2026)
- Front:
  - typecheck OK;
  - lint com 0 erros e 11 avisos `only-export-components` (9 no `kit.tsx`, 1 no `Lavra.tsx`, 1 no `Campo.tsx` antigo);
  - 36/36 testes;
  - build OK.
- Backend, suite completa: 1.ª corrida com 726 aprovados, 9 ignorados e 0 falhas; 2.ª corrida, no fim, com o mesmo resultado.
- Smoke com Postgres 16 descartável (`cadelabs-integ-tmp`), API local em Development e front com `vite dev` e `API_PROXY_ALVO`. Script `fetch` pelo proxy (não há Playwright instalado). Resultado: **72/72**.
  - Gestor: 29 leituras; 21 províncias; cria Operador e Inspector; CORS dos dois fronts aceite e o de uma origem estranha recusado.
  - Agricultor:
    - registo, login, fazenda, parcela, zona, cotação, caso (rascunho, depois submetido);
    - 403 no painel e nos ficheiros;
    - renovar a sessão; sair revoga o refresh.
  - Operador: leituras, triagem e criação de missão; 403 em utilizadores.
  - Inspector:
    - abre a missão;
    - propõe a visita duas vezes com a mesma chave → 200/200;
    - contacto completo só no endpoint próprio;
    - 403 na carteira.
  - O Agricultor vê a visita sem `instrucoes`. O telefone sai mascarado na lista de staff.
- **Não exercitado no smoke** (registado):
  - compra completa e fluxos demo: uma base nova só tem dados de satélite em Huambo e na Huíla → `ZONA_SO_GRELHA`, resposta honesta, e o front mostra o motivo;
  - autorização de pagamento: sem pagamentos `AAutorizar` nessa base. Fica coberta pelos testes do backend (separação de funções) e pelo tratamento `separacaoDeFuncoes` no N11.
- Limpeza:
  - API e `vite` parados pelo PID;
  - contentor removido;
  - segredos da sessão apagados;
  - os processos `CadeLabs.Api` que já corriam na máquina (PIDs 696415 e 698452) não foram tocados.

## Decisões autónomas
1. **Backend aditivo, sem migration.** Os 7 endpoints usam tabelas que já existem, com consultas `AsNoTracking`. Os ficheiros são projectados sem `Conteudo`.
2. **Visitas paginadas em memória** sobre `IConsultasPaineis.MissoesAsync(…, 500)`: são poucas por agricultor. O staff tem de indicar `agricultorId`.
3. **CORS:** os dois fronts entram no `appsettings.json` base e também no `Development` (o array do Development sobrepõe-se ao base pelos índices). `agro-yeto` fica por compatibilidade.
4. **Identidade fora do `localStorage`.** Access token em memória, refresh em `sessionStorage`; o perfil vem sempre de `/auth/eu`.
5. **Permissões da UI = nomes das políticas** da matriz (`PodeAutorizarPagamentos`, `PodeHomologar`, `PodeConfigurar`, `PodeEmitirApolice`, `PodeDecidir`, `PodeGerirUtilizadores`, `PodeCarregarDados`). O servidor continua a ser a única barreira.
6. **Ecrãs novos em `src/ecras/`**, apoiados num kit (`ecras/kit.tsx`). Os antigos de `perfis/*/` foram apagados por dependerem do mock.
7. **Mock e modo contingência removidos.** Com login real e sem `X-Demo-*`, deixaram de ter função; a demo passa a usar `/demo/*` reais. `VITE_USE_MOCK` dá lugar a `VITE_DEMO`.
8. **Fila offline:**
   - uma Idempotency-Key gravada com cada operação e reutilizada em todos os reenvios;
   - envio item a item por ordem de criação;
   - 429 pára a volta; 4xx (excepto 408 e 429) fica "recusada" até o inspector repor ou descartar;
   - limites (2 MB, 6 por missão, JPG/PNG/WebP) validados antes de entrar na fila.
9. **Pagamento do prémio em produção:** se `…/simular` devolver 404, 405 ou 501, a UI diz que não está disponível em produção.
10. **Código morto antigo** (`App.tsx`, `screens/`, `services/`, `components/`, `features/`, `lib/`, `styles/`, `data/`, `types/`, `index.css`, `api/tipos.ts`, `dominio/*` excepto `formato.ts`, componentes antigos): não foi apagado por não ser do mock. É autónomo e compila; fica como pendência.

## Passos manuais do Dalton
1. **CORS nos dois serviços Render** (o env do Render sobrepõe-se ao `appsettings`):
   - `cadelabs-api-dev`: `Cors__AllowedOrigins__0=https://cadelabs-dev.vercel.app`, `Cors__AllowedOrigins__1=https://cadelabs.vercel.app`;
   - `cadelabs-api-prod`: os mesmos dois valores;
   - se existirem índices antigos (`__2…`), mantê-los ou apagá-los de forma coerente.
2. **Vercel, `VITE_API_URL` por ambiente:**
   - ramo `dev`: `https://cadelabs-api-dev.onrender.com`;
   - ramo `main`: `https://cadelabs-api-prod.onrender.com`.
   - `VITE_DEMO`: só, opcionalmente, no `dev`. Nunca no `main`.
3. **Gestor inicial** nos dois serviços Render: `Autenticacao__GestorInicial__Email` e `Autenticacao__GestorInicial__PalavraPasse` (a palavra-passe tem de cumprir a política). Só é criado se ainda não houver Gestor. Depois, apagar a variável da palavra-passe.
4. **Ordem do deploy:**
   1. PR de `feature/integracao-backend` → `dev`;
   2. esperar pelo deploy do Render dev e confirmar `GET https://cadelabs-api-dev.onrender.com/health/ready` = 200;
   3. testar em https://cadelabs-dev.vercel.app (login do Gestor, criar Operador e Inspector, registar um agricultor);
   4. PR `dev` → `main`, e confirmar `/health/ready` em prod.

## Pendências
- Backend:
  - paginação no servidor em `casos` e `missoes` (o front lê a lista inteira);
  - `Idempotency-Key` declarado no OpenAPI;
  - endpoint de exportação de relatórios (CSV/PDF);
  - lista de inspectores para o Operador (hoje só o Gestor lista utilizadores; o Operador escreve o identificador).
- Front:
  - apagar o código morto antigo (decisão 10) num commit próprio;
  - mapa visual no N03 (hoje é uma tabela das 21 províncias);
  - selector de parcela na criação de missão;
  - os 11 avisos `only-export-components` (separar os utilitários do `kit.tsx` e do `Lavra.tsx` em ficheiros `.ts`).
- Dados: numa base nova não se consegue vender (só grelha ou satélite). Para uma demo completa, carregar uma série terrestre pelo N08 → Ficheiros, ou correr os cenários `/demo` numa base com estações.
