# Estado por fase

## Plano CadeLabs anexado — Fase 0

| Fase | Estado | Evidência | Checks | Validação humana | Commit | Pendências |
|---|---|---|---|---|---|---|
| Fase 0 — Reestruturação | awaiting_human_validation | Controllers, services e enums seguem sufixos acordados; entidade Agricultor sem lógica de negócio; DTOs em Requests/Responses | `dotnet build` sem avisos/erros; `dotnet test` 27 passaram, 0 falharam/ignorados em PostgreSQL temporário; `dotnet format` e `git diff --check` passaram | aguardando validação desta refactorização | — | — |

`AddFarmers` permanece no histórico commitado. Para resolver a divergência com o plano, foi criada `AddAgricultores`, que renomeia tabela, colunas e índice sem apagar dados nem reescrever commits. A nova migração foi aplicada pela suite a PostgreSQL temporário criado vazio; a base Compose de desenvolvimento não foi migrada nesta validação.

Os testes verificam o endpoint `GET /api/v1/agricultores` com serviço substituto e o percurso HTTP/persistência com PostgreSQL temporário. A API foi descrita no OpenAPI gerado; não foi reiniciada a instância Docker em execução.

| Fase | Estado | Evidência | Validação humana | Commit |
|---|---|---|---|---|
| Preparação | awaiting_human_validation | Arquitectura, modelo, API, testes, backlog; PDF recebido e matriz RF01–RF56 | pending | — |
| B01 — fundação | awaiting_human_validation | Solução .NET 8, EF/PostGIS, migration, health/readiness, Swagger e testes | pending | — |
| B02–B03 — identidade e agricultura | not_started | Dependem de B01 validada | pending | — |
| B04–B05 — produto até emissão | not_started | Inclui revisão de contratos, aprovação segregada e PDF | pending | — |
| B06–B07 — dados e indicadores | not_started | Inclui fonte externa verificável e comparação | pending | — |
| B08–B09 — direitos e pagamentos | not_started | Inclui liquidação automática limpa e excepções segregadas | pending | — |
| B10–B11 — gestão e entrega | not_started | Inclui exportação, risco de base e 12 entregáveis | pending | — |

## Evidências B01

- SDK local 8.0.424; restore NuGet concluído e lockfiles gerados; ferramenta EF 8.0.22 restaurada.
- Build após alinhamento EF: zero erros e zero warnings.
- xUnit HTTP: 2 passaram, 0 falharam. Cobrem base indisponível/liveness, correlação, redacção de credenciais, OpenAPI em Development e Swagger ausente em Production.
- PostgreSQL/PostGIS real iniciado em Compose; migração inicial aplicada à base nova e repetida sem erro.
- API local na porta 5081: health 200, ready 200, OpenAPI 200.
- Base parada: health 200, ready 503 com correlation ID correspondente. Após reinício, o primeiro probe encontrou uma ligação interrompida e devolveu 503; o seguinte recuperou para 200 sem reiniciar a API.
- `docker compose config --quiet` passou. Build completo e publish das imagens passaram; serviço migrate terminou com exit 0, API iniciou após a migração.
- API em Docker na porta 5080: health 200, ready 200 e OpenAPI 200. Base healthy. API local temporária 5081 parada; Compose deixado activo para validação humana.
- Restore com `--locked-mode` passou. Formatação `dotnet format whitespace --verify-no-changes --no-restore` passou. Links locais, blocos Markdown e matriz com exactamente 56 RF verificados.
- Nenhum ficheiro fora de Backend foi alterado. `.env` e binários são ignorados pelo Git.

## Limites

Sem autenticação ou tabelas de negócio; nenhum RF de negócio marcado concluído. A documentação anterior continua proposta e deve ser revista por bloco segundo requirements-alignment.md. A autorização do utilizador para código não comprova autorização da organização. Nada foi publicado ou enviado para remoto. Não há commit.

## Correcção durante validação humana: ready local

O arranque via SDK sem ConnectionStrings__Database provocava excepção na resolução do DbContext antes do handler ready. A rota agora verifica configuração e resolve o contexto dentro do tratamento protegido; configuração ausente devolve 503 DATABASE_NOT_CONFIGURED. O README esclarece que dotnet run não carrega o .env do Compose. Regressão adicionada: suíte passou com 3 testes, 0 falhas. Perfil local usa 5081 para evitar colisão com Docker 5080. B01 continua awaiting_human_validation, sem commit. Imagens Docker existentes precisam de rebuild para incluir esta correcção; testes desta revisão executados via SDK.

## Entrega específica: fundação Farmer — 20/11/2026

| Entrega | Estado | Evidência | Checks | Validação humana | Commit |
|---|---|---|---|---|---|
| Farmer | awaiting_human_validation | POST/GET/lista, EF PostgreSQL, AddFarmers, ProblemDetails, DI e paginação | Restore locked passou; build 0 erros/0 avisos; 10 testes passaram, 0 falhas, 0 skipped, incluindo PostgreSQL real | pending | — |

Pedido específico autoriza a entrega Farmer sobre a fundação existente; não declara B01 validada nem implementa B02/B03 completos. Alterações locais anteriores foram preservadas. Configuração agora usa ConnectionStrings__DefaultConnection. [Relatório, ficheiros, comandos e limites](farmer-foundation.md). Sem commit e sem push.

## Reorganização Domain/Application

Estrutura agora separa Domain, Application, Infrastructure e API; os tipos do domínio Agricultor estão em português e as dependências seguem essa direcção. Build da solução passou com 0 avisos e 0 erros. A suite não foi reexecutada após esta reorganização; repetir antes de aceitar os resultados históricos acima. Sem commit.

Farmer: Compose build/publish e arranque passaram; health/ready/Swagger 200 e fluxo HTTP Docker 201/200/404/400 conferido. Registo fictício de verificação removido. Formatação e diff check passaram. A API Docker fica disponível para validação humana; não há commit.

## Implementação dos endpoints do contrato frontend — 21/11/2026

| Entrega | Estado | Evidência | Checks | Validação humana | Commit |
|---|---|---|---|---|---|
| Endpoints de autenticação, agricultura, produto, simulação, apólice, observações, avaliação, sinistro, pagamentos e gestão | awaiting_human_validation | Controllers e serviços implementados; filtro OpenAPI verifica os caminhos documentados no contrato; README e contrato actualizados com configuração e limites | Build da solução: 0 warnings/0 errors; xUnit: 25 passaram, 0 falharam, 2 PostgreSQL skipped por `CADELABS_TEST_CONNECTION` ausente; diff check limpo; Docker Compose isolado iniciou, migração terminou e Swagger/ready responderam 200 após probe inicial transitório 503; smoke HTTP de registo/login/eu/parcela: 201/200/200/201 | pending | — |

Limites que ainda exigem validação antes de uso real: pagamento é simulado; não há gateway, envio de notificações ou backtest real; cenários demo são em memória; CSV fica marcado como fictício e não entra em avaliações; avaliação só considera observações NASA POWER finais e completas. Provisionamento de Gestor/Operador e os fluxos NASA até à emissão/liquidação não foram validados ponta a ponta nesta execução. A especificação detalhada dos formatos efectivos está em `../api/contrato-frontend.md`. Nenhum deploy, push ou commit foi feito. A validação de rotas/propriedade de negócio continua a exigir revisão humana.

## Modo demo API sem PostgreSQL — 21/11/2026

Sem `ConnectionStrings__DefaultConnection`, a API usa EF Core InMemory, declara `/api/v1/ready` pronto com `persistent=false`, expõe Swagger em Production, permite registo/login com chave JWT efémera e deixa os endpoints `/api/v1/demo/*` acessíveis sem autenticação. Dados e tokens perdem-se ao reiniciar. Com connection string configurada, mantém-se PostgreSQL e Swagger não é exposto em Production.

Verificação: `dotnet build --no-restore -m:1 -p:UseSharedCompilation=false` passou sem warnings/erros; `dotnet test --no-build -m:1` passou com 25, 0 falhas e 2 testes PostgreSQL skipped por falta de `CADELABS_TEST_CONNECTION`. A validação HTTP de registo/login/rota protegida ocorre no teste `ProductionWithoutDatabaseStartsVolatileDemoAndAllowsEndpointFlow`. Ainda requer deploy e validação humana no Render.
