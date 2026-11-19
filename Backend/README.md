# CADE Labs — Backend

Fase actual: B01, fundação .NET 8. Não inclui autenticação, produtos, dados climáticos ou pagamentos. Ver [estado e validação](docs/implementation/phase-status.md) e [requisitos](docs/implementation/requirements-alignment.md).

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
export ConnectionStrings__Database='Host=localhost;Port=5439;Database=cadelabs;Username=cadelabs;Password=local-demo-change-me'
export ASPNETCORE_ENVIRONMENT=Development
dotnet ef database update --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api
dotnet run --no-launch-profile --project src/CadeLabs.Api --urls http://localhost:5080
```

Não usar a password do exemplo se tiver sido alterada no `.env`. Nenhuma credencial real deve ser colada em logs/documentação. Em ambientes com HOME só de leitura, definir `DOTNET_CLI_HOME` e `NUGET_PACKAGES` para directórios temporários graváveis.

## Validação humana B01

1. Executar Compose; conferir health 200, ready 200 e Swagger com as duas rotas.
2. Parar a base com `docker compose stop database`: health continua 200; ready devolve 503 com código e correlation ID, sem connection string.
3. Reiniciar com `docker compose start database`: ready volta a 200, preservando o volume.
4. Executar build/test e rever o estado de verificações. Validar antes de avançar a B02; commit apenas mediante pedido.

A API não chama serviços climáticos. A migração inicial só declara PostGIS e histórico EF; tabelas de negócio serão acrescentadas por fase.
