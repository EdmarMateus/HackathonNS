# Commits sugeridos (por ordem)

Branch: `feature/integracao-backend`. Correr a partir da raiz do repositório. Antes do primeiro commit: `git status` para confirmar.
Nota: só o último commit garante que o front compila (`Aplicacao.tsx` importa todos os ecrãs). Os commits do backend compilam um a um, pela ordem indicada.

## Backend (por camada)

```bash
# 1. Configuração: CORS dos dois fronts Vercel
git add Backend/src/CadeLabs.Api/appsettings.json Backend/src/CadeLabs.Api/appsettings.Development.json
git commit -m "chore(api): CORS para cadelabs-dev.vercel.app e cadelabs.vercel.app"

# 2. Aplicação: contratos e serviços da área do agricultor e das listas de dados
git add Backend/src/CadeLabs.Application/Interfaces/IConsultasAreaFront.cs \
        Backend/src/CadeLabs.Application/DTOs/Response/AreaFrontResponses.cs \
        Backend/src/CadeLabs.Application/Services/AreaFrontService.cs \
        Backend/src/CadeLabs.Application/Services/ClimaApoliceService.cs \
        Backend/src/CadeLabs.Application/Trabalhos/TrabalhoService.cs \
        Backend/src/CadeLabs.Application/DependencyInjection.cs
git commit -m "feat(application): zona da parcela, eventos e pagamentos da apólice, visitas e listas de trabalhos e ficheiros"

# 3. Infra: consultas de leitura (AsNoTracking, paginação no servidor, sem conteúdo dos ficheiros)
git add Backend/src/CadeLabs.Infrastructure/Persistence/Repositories/ConsultasAreaFront.cs \
        Backend/src/CadeLabs.Infrastructure/DependencyInjection.cs
git commit -m "feat(infra): consultas da área do agricultor e das listas de dados"

# 4. API: endpoints de leitura aditivos
git add Backend/src/CadeLabs.Api/Controllers/AreaFrontControllers.cs
git commit -m "feat(api): GET parcelas/{id}/zona, apolices/{id}/eventos|pagamentos, visitas, backtest, calibracao e ficheiros-dados"

# 5. Testes
git add Backend/tests/CadeLabs.Tests/AreaFrontTests.cs
git commit -m "test: área do agricultor, listas de dados e preflight CORS"

# 6. Documentação do contrato
git add docs/openapi.json docs/front/paineis.md
git commit -m "docs: openapi com os 7 endpoints novos e secção C em paineis.md"
```

## Front (por fase)

```bash
# I0. Camada HTTP, tipos gerados e formatação
git add front/frontend/src/api/config.ts front/frontend/src/api/erros.ts front/frontend/src/api/tokens.ts \
        front/frontend/src/api/idempotencia.ts front/frontend/src/api/caminhos.ts front/frontend/src/api/paginacao.ts \
        front/frontend/src/api/http.ts front/frontend/src/api/http.test.ts front/frontend/src/api/openapi-tipos.ts \
        front/frontend/scripts/gerar-tipos-openapi.mjs front/frontend/package.json front/frontend/vite.config.ts \
        front/frontend/.env.example front/frontend/src/vite-env.d.ts front/frontend/src/dominio/formato.ts \
        front/frontend/src/dominio/calculadores.test.ts front/frontend/src/services/api/http.ts
git commit -m "feat(front): cliente HTTP com refresh, erros, Idempotency-Key, paginação e tipos do openapi"

# I1. Login real, sessão, guardas de rota e serviços tipados
git add front/frontend/src/api/servicos.ts front/frontend/src/api/index.ts front/frontend/src/estado/sessao.ts \
        front/frontend/src/hooks/usePedido.ts front/frontend/src/componentes/Estados.tsx \
        front/frontend/src/componentes/Global.tsx front/frontend/src/perfis/Entrada.tsx \
        front/frontend/src/perfis/Layouts.tsx front/frontend/src/ecras/kit.tsx front/frontend/src/ecras/demo/flag.ts
git commit -m "feat(front): login e registo reais, guardas por perfil e logout; sem X-Demo nem trocar perfil"

# I2. Agricultor
git add front/frontend/src/ecras/agricultor/
git commit -m "feat(front): ecrãs do agricultor ligados à API (A01-A12)"

# I3. Funcionário
git add front/frontend/src/ecras/nossa/Painel.tsx front/frontend/src/ecras/nossa/Operacao.tsx
git commit -m "feat(front): painel, carteira, cobranças, pagamentos, eventos, casos, missões e equipa"

# I4. Hub de dados climáticos
git add front/frontend/src/ecras/nossa/Dados.tsx
git commit -m "feat(front): hub N08 com fontes, cobertura, qualidade, ficheiros, backtest e calibração"

# I5. Regras e parâmetros
git add front/frontend/src/ecras/nossa/Regras.tsx
git commit -m "feat(front): N05 parâmetros versionados e nova versão de produto com simulação de impacto"

# I6. Inspector offline-first
git add front/frontend/src/campo/ front/frontend/src/ecras/inspector/
git commit -m "feat(front): inspector com fila offline em IndexedDB e reenvio com a mesma Idempotency-Key"

# I7. Demonstração fora de produção
git add front/frontend/src/ecras/demo/Demo.tsx
git commit -m "feat(front): ecrã de demonstração atrás de VITE_DEMO, só para o Gestor"

# I8. Rotas novas, remoção do cliente antigo, do mock e dos ecrãs substituídos
git add front/frontend/src/Aplicacao.tsx front/frontend/src/api/contrato-endpoints.test.ts
git add -A front/frontend/src/api/client.ts front/frontend/src/api/contrato.ts \
        front/frontend/src/api/adaptadores.ts front/frontend/src/api/mock front/frontend/src/estado/modo.ts \
        front/frontend/src/perfis/agricultor front/frontend/src/perfis/nossa front/frontend/src/perfis/inspector
git commit -m "refactor(front): rotas para os ecrãs integrados; remove client antigo, mock e ecrãs de protótipo"

# Documentação da integração
git add front/INTEGRACAO.md front/COMMITS-SUGERIDOS.md
git commit -m "docs(front): estado da integração, decisões e passos manuais"
```

Depois: `git push -u origin feature/integracao-backend` e PR para `dev` (ver "Passos manuais" em `front/INTEGRACAO.md`).
