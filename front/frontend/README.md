# Front: seguro paramétrico de chuva (NOSSA)

React 19 + Vite + TypeScript + react-router 7. São três perfis, escolhidos na entrada ("só na demonstração"): Agricultor, Funcionário NOSSA e Inspector.

## Correr

```bash
npm ci
npm run dev        # http://localhost:5173; usa a API dev do Render, não precisa de BD local
```

O servidor gratuito do Render pode estar a dormir. A app mostra "A acordar o servidor, pode demorar até 1 minuto" e repete sozinha. Na consola demo (Ctrl+Shift+D) há o botão **Acordar servidor**. Se a API/BD remota estiver indisponível, os ecrãs apresentam o erro de carregamento e continuam navegáveis; dados e acções que dependem do servidor ficam indisponíveis até a ligação voltar.

## Back local

```bash
cd ../../Backend/src/CadeLabs.Api
ConnectionStrings__Default='Host=localhost;Database=cadelabs;Username=postgres;Password=…' \
Database__ApplyMigrationsOnStartup=true dotnet run   # http://localhost:5003
```

Depois, no front, crie `.env.local` com `API_PROXY_ALVO=http://localhost:5003` (veja `.env.example`). Sem essa variável, o proxy do Vite usa a API dev publicada; assim não precisas de iniciar backend nem BD locais.

## Modo contingência (sem servidor)

Liga-se de três maneiras:
- `VITE_USE_MOCK=1` no `.env.local`;
- o endereço `http://localhost:5173/?mock=1` (e `?mock=0` desliga);
- o interruptor **Modo contingência** na consola demo.

Todos os cenários (A, B, B2, C e carteira) correm em memória e ficam guardados no navegador. A faixa "Dados de exemplo, sem ligação ao servidor" está sempre visível.

## Verificar

```bash
npm run build && npm run lint && npm test
```

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `src/api` | `http.ts` (espera longa, repetição, cabeçalhos X-Demo), `client.ts` (servidor), `adaptadores.ts` (DTOs do back → ecrã), `mock/` (contingência), `tipos.ts` |
| `src/dominio` | calculadoras puras (prémio, severidade, regra dos 80%), formatos pt-AO, fórmulas e indicadores, com testes de casos de ouro |
| `src/componentes` | pluviómetro, gráfico com tabela, estados, badges, consola demo |
| `src/perfis/{agricultor,nossa,inspector}` | ecrãs |
| `src/estado` | sessão, modo e estado do servidor (localStorage com try/catch) |

Mais informação:
- `../../docs/DESIGN_FRONT.md`: direcção de design;
- `../../docs/APRESENTACAO.md`: guião para o júri;
- `../../docs/PENDENCIAS_FRONT.md`: o que falta.
