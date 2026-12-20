# Front: seguro paramétrico de chuva (NOSSA)

React 19 + Vite + TypeScript + react-router 7. Há três áreas, conforme o perfil da conta com que se entra: Agricultor, NOSSA (Gestor e Operador) e Inspector.

## Correr

Precisa de Node.js 22.12 ou superior da série 22, ou Node.js 24. A instalação completa, com API, base de dados e primeira conta, está no [README da raiz](../../README.md#instalação-rápida).

```bash
npm ci
cp .env.example .env.local
npm run dev        # http://localhost:5173
```

- **Com a API local:** em `.env.local`, preencha `API_PROXY_ALVO=http://localhost:5003` e deixe `VITE_API_URL` vazio.
- **Sem configurar nada:** o Vite usa a API de desenvolvimento partilhada, no Render. Não precisa de base local, mas o que gravar fica visível para a equipa. O servidor gratuito pode estar a dormir e demorar cerca de um minuto a responder.

Se a API estiver indisponível, os ecrãs mostram o erro de carregamento. Não há modo com dados de exemplo.

## Verificar

```bash
npm run build && npm run lint && npm test
```

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `src/api` | `http.ts` (espera longa, repetição), `servicos.ts` (chamadas por área), `openapi-tipos.ts` (gerado de `docs/openapi.json` com `npm run gerar:tipos`) |
| `src/dominio` | cálculos e formatos puros, com testes |
| `src/componentes` | peças comuns: mapa, gráficos, diálogos, estados |
| `src/ecras/{agricultor,nossa,inspector,demo}` | ecrãs |
| `src/perfis` | entrada, menus e página pública |
| `src/campo` | trabalho do inspector sem rede: cópia local e fila de envio |
| `src/estado` | sessão e estado do servidor |

Mais informação:
- `../../docs/DESIGN_FRONT.md`: direcção de design;
- `../../docs/APRESENTACAO.md`: guião para o júri;
- `../../docs/PENDENCIAS_FRONT.md`: o que falta.
