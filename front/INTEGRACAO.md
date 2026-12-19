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
11. **Entrada pública em três rotas:**
    - `/` é a página pública (`perfis/Publica.tsx`);
    - `/entrar` e `/criar-conta` são o ecrã dividido (`perfis/Entrada.tsx`);
    - o hero do protótipo foi recuperado do commit 7e7b041 e não redesenhado;
    - sem sessão, as áreas mandam para `/entrar`;
    - com sessão, as três rotas mandam para a área do perfil;
    - "Terminar sessão" leva a `/entrar`.
12. **Formulários de entrada:**
    - o botão nunca fica desactivado;
    - valida ao sair de cada campo e ao submeter, com o erro junto ao campo e o foco no primeiro erro;
    - `ProblemDetails.errors` é mapeado para os campos (`validacao.ts`, com testes);
    - o conflito de registo (email ou NIF já usados) aparece como aviso geral, com a mensagem neutra do servidor.
13. **Navegação abaixo de 1024 px igual nos três perfis:**
    - o menu de baixo tem 2 a 4 atalhos e um botão "Menu";
    - o botão abre um `<dialog>` com o menu completo agrupado, a identidade e "Terminar sessão";
    - antes, a 390 px o agricultor só chegava aos 5 primeiros itens e não tinha "Terminar sessão".
14. **Retoma de sessão tolerante:**
    - se `/auth/renovar` responder 429, 5xx ou falhar a rede, a app tenta de novo após 2 s, 5 s e 12 s antes de mostrar a entrada;
    - o refresh token só é apagado com 401;
    - antes, um reload durante o limite de 20 pedidos públicos por minuto, ou um arranque a frio da Render, deitava o utilizador fora da sessão.
15. **Acabamento visual num só ficheiro** (`estilos/app.css`, importado por último, só com tokens):
    - um estilo de campo e de botão para toda a app;
    - hover, foco e disabled visíveis, e contraste AA medido;
    - tabelas a rolar dentro do cartão a 390 px, sem partir palavras.
    - `acabamento.css` continua sem ser importado (já estava morto).
16. **Revisão visual automatizada** (`@playwright/test` como devDependency):
    - `scripts/qa-capturas.mjs` percorre todos os ecrãs por perfil a 390, 768 e 1440 px e mede transbordo, alvos com menos de 44 px, contraste abaixo de 4.5:1, erros visíveis e `main` vazio;
    - `scripts/qa-registo.mjs` faz o registo ponta a ponta;
    - as capturas vão para `front/qa/`, que está no `.gitignore`;
    - as contas vêm de um JSON da sessão (`QA_CONTAS`), nunca do repositório.

## Revisão visual (17/12/2026)
Corrida contra uma API local descartável (Postgres 16 em contentor, segredos só da sessão, tudo apagado no fim) com dados dos cenários demo A, B e C, a carteira e uma conta Cliente ligada ao agricultor do cenário A.

**Ecrãs e capturas:**
- 44 ecrãs × 3 larguras = 132 capturas;
- público: 4 ecrãs (`/`, `/entrar`, `/criar-conta`, `/criar-conta` com erros);
- agricultor: 13 (A01–A12 e o detalhe da apólice);
- Gestor: 21 (N01–N14, as 6 abas de N08, as abas de N05 e de N14, e o detalhe do caso);
- Operador: 3;
- inspector: 3 (I01, a missão e a sincronização).

**Resultado da medição:** 0 transbordos, 0 alvos com menos de 44 px, 0 contrastes abaixo de AA e 0 `main` vazios. Em `/` o medidor dá falsos positivos sobre a fotografia do hero, e a leitura das capturas confirma texto branco sobre um fundo escuro.

**Auditoria posterior (17/12/2026):** o workspace contém 132 imagens e `relatorio.json`, mas o JSON preservado ainda assinalava baixo contraste na marca e nos números dos passos de `/`; portanto, o resumo acima não é evidência válida de “0 contrastes”. A marca e os números foram corrigidos. Executei novamente as 12 rotas públicas nas larguras 390/768/1440 com Chrome: sem transbordo, alvo pequeno, alerta inesperado, `main` vazio ou alerta de contraste. Li visualmente `/` a 390 px e `/entrar` a 1440 px; ambas sem corte, painel vazio ou texto ilegível. A execução de 132 capturas por perfil e o registo E2E não foram reproduzidos nesta auditoria: não há API/Postgres de teste ativos neste ambiente. Os resultados E2E anteriores constam do registo da corrida, sem artefacto de logs do browser disponível para nova conferência.

**Registo ponta a ponta** (`qa-registo.mjs`) a 390 e 1440 px: 14/14 verificações.
- Submeter vazio mostra 4 erros, com o foco no nome.
- Uma palavra-passe curta dá erro ao sair do campo; uma válida mostra "Comprimento suficiente".
- A conta é criada, a sessão iniciada e o utilizador chega ao início do agricultor.
- "Terminar sessão" (a 390 px pelo Menu) leva a `/entrar`, e `/agricultor` sem sessão também.

**Corrigido nas capturas:**
- O ecrã de entrada estava partido em duas colunas, com metade vazia e o logótipo ilegível.
- Havia cartões com 260 px em branco (`flex-basis` num cabeçalho em coluna) e cartões aninhados a sair do ecrã a 390 px.
- O separador seleccionado tinha contraste de 1.16:1, e os botões desactivados, o código do ecrã e algumas etiquetas ficavam abaixo de AA.
- O menu da NOSSA tinha alvos de 38 px, e as ligações "Ver avisos" e "MS-001" eram pequenas demais.
- Os rótulos do menu de baixo sobrepunham-se, e as iniciais do avatar saíam "[M".
- O input de ficheiro saía do cartão, e o ícone da faixa de pagamento aparecia espremido.
- Nas tabelas, códigos e nomes partiam-se a meio ("PR-/000/4").
- Os passos da missão estavam desalinhados.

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
- Visual:
  - a saudação do início usa o primeiro token do nome que vem do backend; com os dados demo aparece "Boa tarde, [DEMO]" (nas contas reais está correcto);
  - os formulários internos (simular, registar fazenda, nova missão…) ainda desactivam o botão até o formulário estar válido, sem explicar porquê; só a entrada e o registo seguem a regra nova;
  - as listas de eventos e de pagamentos PAY ficam vazias com os cenários demo, porque a decisão do cenário A segue o caminho antigo (estado vazio honesto).
- Dados: numa base nova não se consegue vender (só grelha ou satélite). Para uma demo completa, carregar uma série terrestre pelo N08 → Ficheiros, ou correr os cenários `/demo` numa base com estações.

## Motor do Anexo A (19/12/2026)

- A05 foi refeito em `ecras/agricultor/Simular.tsx`: parcela → mapa (ponto ou contorno) → simulação. A cotação já não pede data de sementeira nem produto.
- N15 `ecras/nossa/Risco.tsx` (`/nossa/risco`): PE, σ, frequência, taxa e estado por localização; acumulação por província e célula.
- A demo ficou só com os fluxos, a carteira e limpar. Os cenários A, B, B2 e C e o "avançar" deixaram de existir no backend.
- Mapa: Leaflet. Os mosaicos vêm da Esri (satélite) e do OpenStreetMap; trocam-se com `VITE_MAPA_SATELITE` e `VITE_MAPA_RUAS`.

### Eventos e indemnizações (A.5 a A.7)

- A08 (apólice): `componentes/IndiceCampanha.tsx` mostra o índice com as faixas dos níveis, a frase do estado e os dias em tabela. Junta a conta de pagamento e o histórico de notificações.
- N09 (eventos): fila do Operador, todos os eventos, duplicados e risco de base. A decisão depende de `PodeDecidir`; antes estava ligada a `PodeHomologar`, que o Operador não tem.
- N08 → Qualidade: leituras em quarentena, com decisão do Operador.
- N11 (pagamentos): prazo e conta de destino.
- A migração `EventosAnexoA` só foi aplicada na base local.
