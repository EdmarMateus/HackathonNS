# CADE Labs — Backend

Fase actual: B01, fundação .NET 8 com o agregado Agricultor. Não inclui autenticação, produtos, dados climáticos ou pagamentos. Ver [estado e validação](docs/implementation/phase-status.md) e [requisitos](docs/implementation/requirements-alignment.md).

## Execução com Docker

A partir deste directório, com Docker Compose disponível:

```bash
cp -n .env.example .env
# Alterar credenciais locais se necessário; .env não entra no Git.
docker compose up --build -d
curl http://localhost:5080/api/v1/health
curl http://localhost:5080/api/v1/ready
```

Swagger local: http://localhost:5080/swagger. A base só está exposta em 127.0.0.1:5439; API em 127.0.0.1:5080. O serviço migrate aplica migrações antes da API; não há migração automática dentro de pedidos HTTP. Volume persiste entre reinícios. `docker compose down` pára sem apagar o volume. Não usar `down -v` para rotina: elimina dados.

Compose é para desenvolvimento/demonstração, não produção. A password do exemplo é pública e fictícia. O utilizador da base inicializa PostGIS; separar credenciais de migração e execução antes de produção. Swagger só está activo em Development. Não existem dados pessoais ou financeiros de produção nesta fase.

## SDK local

SDK .NET 8 (global.json aceita patches/features instalados da família 8.0; testado com 8.0.424), PostgreSQL 16 com PostGIS 3.4. Dependências NuGet e ferramenta EF fixadas; lockfiles versionados. Os tags de imagens usam versões de família, sem digest fixo; isto limita reprodutibilidade bit a bit.

```bash
dotnet tool restore
dotnet restore --locked-mode
dotnet build --no-restore -m:1 -p:UseSharedCompilation=false
dotnet test --no-build
dotnet format whitespace --verify-no-changes --no-restore
```

Para API fora de Docker, iniciar `docker compose up -d database`, configurar a connection string (exemplo local abaixo) e aplicar a migração:

```bash
export ConnectionStrings__DefaultConnection='Host=localhost;Port=5439;Database=cadelabs;Username=cadelabs;Password=local-demo-change-me'
export ASPNETCORE_ENVIRONMENT=Development
dotnet ef database update --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api
dotnet run --project src/CadeLabs.Api
```

O perfil local usa http://localhost:5081/swagger para evitar conflito com a API Docker na porta 5080. A partir de `Backend/src/`, usar `dotnet run --project CadeLabs.Api`.

Não usar a password do exemplo se tiver sido alterada no `.env`. Nenhuma credencial real deve ser colada em logs/documentação. Em ambientes com HOME só de leitura, definir `DOTNET_CLI_HOME` e `NUGET_PACKAGES` para directórios temporários graváveis.

## Validação humana B01

1. Executar Compose; conferir health 200, ready 200 e Swagger com health, ready e Agricultor.
2. Parar a base com `docker compose stop database`: health continua 200; ready devolve 503 com código e correlation ID, sem connection string.
3. Reiniciar com `docker compose start database`: ready volta a 200, preservando o volume.
4. Executar build/test e rever o estado de verificações. Validar antes de avançar a B02; commit apenas mediante pedido.

A API não chama serviços climáticos. A migração inicial declara PostGIS; AddFarmers mantém o histórico, e AddAgricultores renomeia a tabela e colunas para português sem apagar dados.

## Ready: DATABASE_NOT_CONFIGURED

`dotnet run` não carrega o `.env` do Compose automaticamente. O `export ConnectionStrings__DefaultConnection=...` deve ser feito no mesmo terminal onde a API é iniciada; um terminal novo não herda os exports anteriores. Após alterar a configuração, parar a API com Ctrl+C e iniciar novamente. A falta de configuração devolve 503 com código DATABASE_NOT_CONFIGURED; base inacessível, migração pendente ou PostGIS indisponível devolvem DEPENDENCY_UNAVAILABLE.

## Agricultor — validação da entrega

A configuração canónica passou para `ConnectionStrings:DefaultConnection` (variável `ConnectionStrings__DefaultConnection`). Actualizar exports locais antigos; Compose já usa a nova chave. Não existem passwords nos appsettings; `.env` continua ignorado.

Endpoints:

- `POST /api/v1/agricultores`: `{ "nome": "Agricultor Teste", "telefone": "+244 923123456", "email": null }` → 201 com Location.
- `GET /api/v1/agricultores/{id}` → 200 ou 404.
- `GET /api/v1/agricultores?offset=0&limit=50` → lista, limite de 1 a 100.
- `PUT /api/v1/agricultores/{id}`: `{ "nome": "Novo nome", "telefone": "932802580", "email": null }` → 200 ou 404.
- `DELETE /api/v1/agricultores/{id}` → 204 ou 404.

Nome tem entre 2 e 200 caracteres; telefone admite 7–15 algarismos e formatação simples, sem regra nacional presumida; email opcional é validado estruturalmente. Telefone/email não são únicos: não há regra de negócio que imponha essa restrição. Erros usam `application/problem+json` com correlationId; readiness preserva code. Identificadores são UUID e `criadoEm` é UTC. Swagger permite chamadas entre origens locais apenas em Development.

```bash
dotnet ef migrations add NomeDaMigracao --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api
dotnet ef database update --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api
docker compose up --build -d
```

Aplicar `AddFarmers` com database update; não voltar a gerar essa migração. Migrations exigem a connection string configurada. O contexto chama-se `AppDbContext`; a migração existente e os seus identificadores foram preservados.

Para testes PostgreSQL, criar uma base **exclusiva de testes**, com permissão para inicializar PostGIS, e definir `CADELABS_TEST_CONNECTION` para a respectiva connection string. Os testes aplicam migrações e removem apenas as linhas que criam. Sem a variável, estes dois testes ficam explicitamente skipped; os testes de fundação e validação continuam a correr. Não usar uma base de produção.

```bash
dotnet test
```

Validar pelo Swagger: criar Farmer, seguir Location, consultar lista, submeter nome/telefone inválidos e procurar UUID inexistente. Sem autenticação, estas rotas são públicas nesta entrega e destinam-se a desenvolvimento com dados fictícios. A associação Farmer/Customer/User e isolamento ficam para uma entrega explícita de identidade; não há integração implícita com o modelo futuro Customer.

Arquitectura: `CadeLabs.Domain` contém entidades e invariantes em português; `CadeLabs.Application` contém interfaces, serviços, DTOs e excepções; `Infrastructure` contém `Data/AppDbContext`, configurações EF e repositórios; `Api` contém controladores, extensões e composição. O contrato HTTP e a tabela existentes mantêm os nomes Farmer para compatibilidade. Nenhum pacote NuGet foi acrescentado. PostGIS/NetTopologySuite existentes foram preservados sem campos geoespaciais novos.

Referências técnicas consultadas: [ProblemDetails ASP.NET Core 8](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-8.0), [Npgsql EF Core 8](https://www.npgsql.org/efcore/release-notes/8.0.html).
