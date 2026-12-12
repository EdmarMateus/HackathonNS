# Progresso do front (12/12/2026)

Este ficheiro é separado de `docs/PROGRESSO.md`, que é do back e tem alterações por commitar. Assim cada lado faz o seu commit.

Cada fase terminou com `npm run build`, `npx oxlint` (0 erros) e `npx vitest run` (18/18) a passar.

## F0: Base
- **Feito:**
  - react-router 7, vitest e happy-dom; fontes por @fontsource;
  - tokens em `src/estilos`;
  - `src/api` com `http.ts` (servidor lento > 3 s mostra a faixa "A acordar o servidor…"; repete com esperas de 1, 2, 4, 8 e 16 s; cabeçalhos X-Demo; cancelamento);
  - `client.ts` (real), `mock/` (completo) e `index.ts` (troca por pedido);
  - sessão e modo contingência em localStorage, protegidos com try/catch.
- **Como verificar:** `npm run dev` abre em http://localhost:5173 sem configuração. Com `?mock=1` aparece a faixa amarela.

## F1: Domínio
- **Feito:**
  - `dominio/calculadores.ts` (prémio, severidade, fase, total, regra dos 80%) e `formato.ts` (AOA, mm, datas pt-AO), com casos de ouro;
  - `formulas.ts` e `indicadores.ts` (12 indicadores, cada um com definição, fórmula e frase);
  - `parametros.ts` (validação em linha).
- **Como verificar:** `npx vitest run src/dominio`.

## F2: Agricultor
- **Feito:**
  - Entrada e primeiro acesso (seletor de perfil "só na demonstração");
  - Início com uma tarefa por ecrã;
  - Fazendas e parcelas (GPS, validação da área);
  - Simular em 5 passos com deslizador de mm e rascunho guardado;
  - Rever e contratar (caixas por marcar, risco de base) e Pagar;
  - Apólices (lista e detalhe), Clima (gráfico com tabela) e Quanto vou receber (calculado → autorizado → pago, conta fase a fase, linha do tempo);
  - Comunicar problema (PR-xxxx), Avisos (polling de 4 s com toast) e Ajuda (glossário).
  - Disposição responsiva: navegação em baixo no telemóvel; menu lateral, coluna principal e painel de contexto a partir de 1024 px.

## F3: Funcionário NOSSA
- **Feito:**
  - Visão geral (indicadores com "i", e cada total abre a sua lista);
  - Consola demo (Ctrl+Shift+D): A, B, B2, C, carteira, avançar, chuva manual, GGPEN, limpar, contingência e acordar servidor;
  - Eventos e decisões (feed com polling e cálculo por apólice) e Clima e qualidade dos dados;
  - Casos (filtros, detalhe, decisões possíveis, motivo obrigatório, mensagens);
  - Indemnizações (autorizar, suspender com motivo, confirmar pagamento simulado);
  - Propostas e apólices (`?estado=`), Agricultores, Produtos e parâmetros (simular impacto com debounce, actual vs proposto, aviso, motivo, publicar, histórico), Província e Auditoria.

## F4: Inspector
- **Feito:** missões, detalhe com os dados da apólice só para leitura, e relatório técnico. O relatório separa a observação directa do relato do agricultor, regista as limitações e a conclusão, e não tem campo de decisão. O rascunho fica no aparelho e o estado de sincronização é simulado.
- **Limitação:** só funciona no mock. O back ainda não tem `/missoes` (ver `PENDENCIAS_FRONT.md`).

## F5: Verificação
- **Feito:**
  - Fumo com Chrome headless (playwright-core no scratchpad, fora do projecto): todas as rotas dos 3 perfis a 1280, 768 e 375 px, sem erros de consola;
  - Bug corrigido: Ctrl+Shift+D abria duas consolas modais (menu lateral e telemóvel). Agora abre só a visível;
  - Bug corrigido: grelha de campos dos parâmetros transbordava;
  - Bug corrigido: o perfil enviado em `X-Demo-Perfil` não batia com o enum do back (`nossa` → `FuncionarioNossa`).
- **Verificado no mock:**
  - A: 230 000, autorizada pela regra;
  - limite 200 000: caso, autorizar, pagar, e um segundo pagamento é recusado;
  - B: 0 com explicação;
  - B2: recusa com motivo;
  - C: suspensa, com caso e missão.
- **Verificado no servidor dev (Render), escrevendo só dados [DEMO]:** A = 230 000 e B = 0 pela API; a UI mostra correctamente o estado "Ainda sem decisão".
- **Verificado com o back novo** (local, base Postgres temporária, código do back intacto):
  - parâmetros v2 com o limite em 200 000 → cenário A → caso PR-0001 → autorizar → pagar;
  - auditoria;
  - cenário C (caso "Dados insuficientes");
  - agricultor: problema PR-0004 e aviso recebido.
  - Sem pedidos falhados.
