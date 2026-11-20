# Registo histórico da fundação de Agricultor

Estado: awaiting_human_validation. Pedido específico de 20/11/2026 autoriza esta entrega sem implementar os restantes blocos do backlog. B02/identidade continua por implementar.

## Ficheiros e dependências

Ficheiros actuais após a reorganização das camadas:

- Domain/Entities/Agricultor.cs e Domain/Exceptions/ViolacaoDeInvarianteException.cs.
- Application/Interfaces, Application/Services/AgricultorService.cs, Application/Dtos e Application/Exceptions.
- Infrastructure/Data/Configurations/AgricultorConfiguration.cs e Infrastructure/Repositories/AgricultorRepository.cs.
- API/Controllers/AgricultoresController.cs, API/Extensions e Program.cs.
- tests/CadeLabs.Tests/Integration/AgricultorTests.cs.
- Migração AddFarmers e respectivo designer.

Modificados: Program.cs, AppDbContext.cs, snapshot EF, compose.yaml, FoundationTests.cs, README.md, phase-status.md, contratos.md, openapi-foundation.json e test-plan.md. As alterações locais anteriores em README, estado, Program, launchSettings e testes foram preservadas. Não há alterações fora de Backend.

O registo abaixo descreve a entrega antes da reorganização. A estrutura actual separa Domain, Application, Infrastructure e API conforme `docs/architecture/arquitectura.md`; os testes foram compilados mas ainda não reexecutados após a renomeação.

Nenhum pacote NuGet novo. SDK e net8.0 mantidos. EF 8.0.22, provider Npgsql/NetTopologySuite 8.0.11 e Swagger 6.9.0 existentes. PostGIS preservado; não foram acrescentadas geometrias.

## Contrato e base

ConnectionStrings:DefaultConnection via IConfiguration; sem credenciais em appsettings. Compose recebe .env não versionado, preserva volume e healthcheck. Migrations executadas pelo serviço migrate antes da API.

agricultores: UUID, nome varchar(200), telefone varchar(32), email varchar(254) opcional, criado_em timestamptz UTC; PK e índice composto (criado_em,id) suportam paginação determinística. Não impor unicidade de contactos partilháveis sem regra aprovada. Não existem valores monetários neste domínio.

CRUD em `/api/v1/agricultores`: POST (201 + Location), GET por id/listagem, PUT (200) e DELETE (204); id inexistente → 404. `nome`, `telefone` e `email` são os campos do contrato. `limit` 1–100. Dados inválidos → 400 ProblemDetails; erro inesperado → 500 genérico; readiness → 503 com code e correlationId. Sem autenticação nesta entrega.

## Comandos

A partir de Backend, definir ConnectionStrings__DefaultConnection para a base local e executar:

```bash
dotnet tool restore
dotnet restore --locked-mode
dotnet build --no-restore -m:1 -p:UseSharedCompilation=false
dotnet ef database update --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api
dotnet test --no-build
docker compose up --build -d
```

Para futuras migrações: dotnet ef migrations add Nome --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api. AddFarmers já está incluída; não regenerar.

Testes PostgreSQL exigem CADELABS_TEST_CONNECTION apontada a uma base exclusiva. Sem variável, dois testes são skipped explicitamente. Não se usa EF InMemory. Fixtures contêm contactos fictícios e são removidas após os testes. Testes verificam API, validação e persistência entre scopes; não comprovam privacidade, ainda sem autenticação.

## Verificação e limites

Resultados reais em 20/11/2026:

- SDK 8.0.424, sem alteração de global.json/target framework.
- dotnet restore --locked-mode: passou.
- dotnet build --no-restore -m:1 -p:UseSharedCompilation=false: passou, 0 erros e 0 avisos.
- AddFarmers gerada pela ferramenta EF 8.0.22; database update aplicado na base exclusiva cadelabs_farmer_tests sobre base nova.
- dotnet test --no-build com CADELABS_TEST_CONNECTION: 10 passaram, 0 falharam, 0 skipped. Inclui 3 testes de fundação, 5 casos de contactos inválidos, fluxo HTTP completo e persistência entre scopes com PostgreSQL/PostGIS real.
- O primeiro teste HTTP detectou arredondamento do timestamp no PostgreSQL; corrigido para precisão de microssegundos antes da persistência. A suíte final exige igualdade do DTO criado e recuperado.
- docker compose config --quiet: passou; PostgreSQL iniciou com volume e healthcheck.
- docker compose up --build -d: build/publish passaram, serviço migrate terminou com exit 0 e API arrancou após migração.
- HTTP Docker em localhost:5080: health 200, ready 200, Swagger UI 200, POST Farmer 201, GET por id 200 com DTO idêntico, lista 200, UUID inexistente 404, contacto inválido 400 ProblemDetails. Registo fictício removido após verificação. Volume de desenvolvimento preservado; base exclusiva de testes mantida.
- Snapshot OpenAPI guardado a partir da API real; POST declara 201 e teste de regressão verifica esse contrato.
- dotnet format whitespace --verify-no-changes --no-restore e git diff --check: passaram.

Build não substitui teste, e o teste em WebApplicationFactory não substitui o arranque do processo/Compose.

Próxima entrega recomendada: identidade e associação Farmer ao titular, definindo a relação com Customer antes de parcelas/campanhas. Não foi implementado seguro, clima ou pagamento. Esta API pública só deve receber dados fictícios no ambiente de desenvolvimento.

Commit sugerido após validação: feat: add farmer backend vertical slice.
