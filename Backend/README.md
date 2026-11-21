# CADE Labs — Backend

Fase actual: entrega de endpoints da API v1 em implementação. Inclui autenticação JWT, agricultura, produtos, observações, subscrição, sinistros e painéis; verificar [estado e validação](docs/implementation/phase-status.md) para limites e critérios ainda pendentes.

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

Compose é para desenvolvimento/demonstração, não produção. A password do exemplo é pública e fictícia. Não colocar dados pessoais ou financeiros reais nesta instalação.

### Demo no Render sem PostgreSQL

Se `ConnectionStrings__DefaultConnection` não estiver definido, a API inicia automaticamente em modo demo com EF Core InMemory. `/api/v1/ready` responde `200` com `storage: in-memory-demo` e `persistent: false`; Swagger fica disponível em `/swagger`. Os endpoints podem ser chamados sem provisionar PostgreSQL. Regista um agricultor em `POST /api/v1/autenticacao/registar-agricultor`, entra em `POST /api/v1/autenticacao/entrar` e usa o token para as rotas protegidas. Os cenários sintéticos em `/api/v1/demo/*` ficam públicos neste modo.

Este modo é apenas para demonstração: os dados desaparecem quando o processo reinicia ou o Render suspende o serviço; tokens deixam de ser válidos num reinício. Não usar para dados reais nem pagamentos. Se definires uma connection string, a aplicação usa PostgreSQL, exige migrações e volta a ocultar Swagger em Production.

## SDK local

SDK .NET 8 (global.json aceita patches/features instalados da família 8.0; testado com 8.0.424), PostgreSQL 16, sem PostGIS. Dependências NuGet e ferramenta EF fixadas; lockfiles versionados. Os tags de imagens usam versões de família, sem digest fixo; isto limita reprodutibilidade bit a bit.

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

O schema está na migração `InicialDominio`. Compose aplica-a antes de iniciar a API. A API não aplica migrações em pedidos HTTP.

## API para o frontend

Contrato: [docs/api/contrato-frontend.md](docs/api/contrato-frontend.md). O API usa `Authorization: Bearer <token>`; clientes criam conta em `POST /api/v1/autenticacao/registar-agricultor`. Só Gestor e Operador são criados pelo bootstrap de ambiente abaixo. `/api/v1/demo/*` só funciona em Development ou quando `Demo__Enabled=true`; os resultados são fixtures sintéticas e nunca liquidam pagamentos reais.

Exemplo do primeiro acesso do cliente:

```bash
curl -X POST http://localhost:5080/api/v1/autenticacao/registar-agricultor \
  -H 'Content-Type: application/json' \
  -d '{"nome":"Ana Teste","telefone":"923123456","email":"ana@example.test","senha":"mudar-esta-senha-123"}'

curl -X POST http://localhost:5080/api/v1/autenticacao/entrar \
  -H 'Content-Type: application/json' \
  -d '{"email":"ana@example.test","senha":"mudar-esta-senha-123"}'
```

Copiar `token` da resposta de login e enviar `Authorization: Bearer <token>` nas chamadas privadas. Um produto tem de ser criado/aprovado por Gestor antes de o Cliente abrir uma campanha. A região do produto deve informar `latitudeMin`, `latitudeMax`, `longitudeMin` e `longitudeMax` em graus decimais.

### Inicializar utilizadores de gestão

Depois de aplicar as migrações, configurar temporariamente `Bootstrap__SeedEnabled=true`, `Bootstrap__Gestor__Email`, `Bootstrap__Gestor__Password`, `Bootstrap__Operador__Email` e `Bootstrap__Operador__Password`. No primeiro arranque em que a base está pronta, cria uma conta Gestor e uma Operador se ainda não existirem contas desses perfis. Desligar `Bootstrap__SeedEnabled` e remover as passwords do ambiente depois. Não reutilizar os valores demonstrativos de `.env.example`.

Produção exige `Authentication__Jwt__Key` (segredo aleatório com pelo menos 32 bytes). O webhook de pagamentos exige `Payments__WebhookSecret` e assinatura HMAC-SHA256 no header `X-Webhook-Signature`. Pagamentos aqui são simulados.

Para persistência real no Render, criar a API como Web Service Docker com `Dockerfile Path=Backend/Dockerfile`, `Docker Context=Backend`, `ASPNETCORE_HTTP_PORTS=10000`, `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__DefaultConnection` e os segredos acima. A migration `InicialDominio` precisa ser aplicada uma vez antes de a API ficar pronta; `/api/v1/ready` retorna 503 enquanto estiver pendente. Manter PostgreSQL e serviço na mesma região e usar a ligação interna.

### Fonte diária

O preço histórico consulta NASA POWER `PRECTOTCORR` Daily API (UTC). A API só usa janelas históricas com todos os dias válidos para o prémio; -999 e dias ausentes são valores desconhecidos. A sincronização guarda os valores de dias recentes como preliminares e avaliações ignoram-nos. O CSV importado é rotulado como demonstração e não entra em avaliação de sinistros.

## Ready: DATABASE_NOT_CONFIGURED

`dotnet run` não carrega o `.env` do Compose automaticamente. O `export ConnectionStrings__DefaultConnection=...` deve ser feito no mesmo terminal onde a API é iniciada; um terminal novo não herda os exports anteriores. Após alterar a configuração, parar a API com Ctrl+C e iniciar novamente. A falta de configuração devolve 503 com código DATABASE_NOT_CONFIGURED; base inacessível ou migração pendente devolvem DEPENDENCY_UNAVAILABLE.

## Agricultores — autorização e contrato

A configuração canónica passou para `ConnectionStrings:DefaultConnection` (variável `ConnectionStrings__DefaultConnection`). Actualizar exports locais antigos; Compose já usa a nova chave. Não existem passwords nos appsettings; `.env` continua ignorado.

Endpoints:

- `POST /api/v1/agricultores`: `{ "nome": "Agricultor Teste", "telefone": "+244 923123456", "email": null }` → 201 com Location.
- `GET /api/v1/agricultores/{id}` → 200 ou 404.
- `GET /api/v1/agricultores?offset=0&limit=50` → lista, limite de 1 a 100.
- `PUT /api/v1/agricultores/{id}`: `{ "nome": "Novo nome", "telefone": "932802580", "email": null }` → 200 ou 404.
- `DELETE /api/v1/agricultores/{id}` → 204 ou 404.

`/agricultores` exige perfil Gestor; `/agricultores/eu` exige Cliente. Nome tem entre 2 e 200 caracteres; telefone admite 7–15 algarismos e formatação simples; email opcional é validado. Erros usam `application/problem+json` com correlationId. Swagger expõe autenticação Bearer em Development.

```bash
dotnet ef migrations add NomeDaMigracao --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api
dotnet ef database update --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api
docker compose up --build -d
```

Aplicar `InicialDominio` com database update. Não gerar outra migração para substituir esta. O contexto chama-se `AppDbContext`.

Para testes PostgreSQL, criar uma base **exclusiva de testes** e definir `CADELABS_TEST_CONNECTION`. Os testes aplicam migrações e removem apenas as linhas que criam. Sem a variável, dois testes de integração ficam explicitamente skipped; não usar uma base de produção.

```bash
dotnet test
```

Validar pelo Swagger: obter JWT no login, usar o botão Authorize e testar como Gestor ou Cliente. Um cliente pode registar-se; Gestor/Operador são provisionados pelo bootstrap de ambiente. Recursos privados verificam propriedade no backend.

Arquitectura: `CadeLabs.Domain` contém entidades e regras; `CadeLabs.Application` contém serviços e DTOs; `Infrastructure` contém EF e integrações externas; `Api` contém controladores e autorização. Pagamentos são demonstrativos; não há gateway real.

Referências técnicas consultadas: [ProblemDetails ASP.NET Core 8](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling?view=aspnetcore-8.0), [Npgsql EF Core 8](https://www.npgsql.org/efcore/release-notes/8.0.html).
