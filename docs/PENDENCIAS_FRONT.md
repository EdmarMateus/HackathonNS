# Pendências do front

Este ficheiro é separado de `docs/PENDENCIAS.md`, que é do back.

## 1. Deploy do back novo no Render (depende do back)
O front já fala com os endpoints novos: `/casos`, `/indemnizacoes` (autorizar, confirmar-pagamento-simulado), `/produtos/{id}/versoes`, `simular-impacto`, `/auditoria`, `demo/cenarios/C` e `demo/carteira`.

- **Como liga:** na primeira utilização, uma sonda (`GET /casos`) liga estas funções. Enquanto o servidor não as tiver, os ecrãs mostram "ainda não existe no servidor", com um botão para o modo contingência.
- **Tradução:** `src/api/adaptadores.ts` traduz os DTOs:
  - `numero` → protocolo;
  - `AguardaAutorizacao` → "calculado, por autorizar";
  - `autorizadoEm`/`pagoEm`;
  - `minimoCoberturaDadosPercentual`.
- **Testado:** contra o back local (ver `PROGRESSO_FRONT.md`). Falta repetir no Render depois do deploy, com a migração (ver `docs/PENDENCIAS.md` §1).

## 2. Missões de inspecção (o back não tem)
O front usa só o mock. Contrato proposto:
- `GET /api/v1/missoes` → `Missao[]`
- `GET /api/v1/missoes/{id}` → `Missao`
- `POST /api/v1/missoes/{id}/relatorio` com `{ dataVisita, observacaoDirecta, relatoAgricultor, limitacoes, conclusaoTecnica }`

Os tipos estão em `src/api/tipos.ts`. O relatório não tem nenhum campo de decisão.

## 3. Suspender e retomar a indemnização
O back só os aceita como decisão de um caso (`POST /casos/{id}/decisao`).

- **O que o front faz:** usa o caso aberto da apólice. Se não houver, cria um ("Pagamento da indemnização NS-…") e decide lá.
- **Sugestão:** criar `POST /indemnizacoes/{id}/suspender` e `/retomar` com `{ motivo }`, para não abrir um caso só para isso.

## 4. Pequenas diferenças de contrato
- **Prémio no impacto:** `simular-impacto` não devolve o prémio por apólice. O ecrã mostra "mantém", que está correcto: as apólices ficam com a versão contratada.
- **Ligação indemnização → caso:** `IndemnizacaoListaResponse` não tem `casoId`. A ligação "ver caso" só aparece no mock. Sugestão: acrescentar `casoId`.
- **Fórmulas:** não há `GET /formulas`. O front usa `src/dominio/formulas.ts`.
- **Indicadores:** o front calcula-os a partir das listas. O back tem `GET /painel/indicadores`, que pode substituir o cálculo quando estiver no Render.

## 5. Protótipo antigo ainda no repositório
`src/screens`, `src/components`, `src/styles`, `src/features`, `src/services`, `src/lib`, `src/data`, `src/types`, `src/assets`, `src/App.tsx`, `src/index.css` e `src/README.md` já não são importados: `main.tsx` usa `Aplicacao.tsx`. Não os apaguei porque a remoção foi bloqueada nesta sessão.

Para os remover:
```bash
cd front/frontend && git rm -r src/screens src/components src/styles src/features src/services src/lib src/data src/types src/assets src/App.tsx src/index.css src/README.md
npm run build   # confirmar que continua verde
```

## 6. Melhorias que não couberam
- O bundle tem cerca de 520 kB (150 kB gzip). Dá para dividir por perfil com `lazy()`.
- Os testes de componentes cobrem o domínio e o mock, mas não os ecrãs. O fumo E2E foi feito à mão com playwright-core.
