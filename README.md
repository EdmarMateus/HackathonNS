# CADE Labs — Seguro paramétrico agrícola

Plataforma de seguro paramétrico de chuva para a NOSSA Seguros. O repositório contém uma API ASP.NET Core, frontend React/Vite, ferramentas de importação de dados meteorológicos e documentação operacional.

Esta aplicação é um protótipo de apoio operacional. As decisões de cobertura dependem da qualidade e homologação das fontes configuradas; não usar dados de demonstração como decisão real.

## Instalação rápida

Do zero até entrar como Gestor, com tudo no seu computador. Os comandos são para bash; em PowerShell, use `$env:NOME='valor'` em vez de `export NOME='valor'`.

**1. Obter o código**

```bash
git clone https://github.com/EdmarMateus/HackathonNS.git
cd HackathonNS
```

**2. Criar a base de dados.** Com Docker:

```bash
docker run -d --name cadelabs-pg -p 5432:5432 -e POSTGRES_PASSWORD='ESCOLHA_UMA_SENHA' -e POSTGRES_DB=cadelabs postgres:16
```

Se já tem PostgreSQL instalado, basta `createdb -U postgres cadelabs`.

**3. Iniciar a API**, na raiz do repositório:

```bash
export DATABASE_URL='Host=localhost;Port=5432;Database=cadelabs;Username=postgres;Password=ESCOLHA_UMA_SENHA;SSL Mode=Prefer'
export Database__ApplyMigrationsOnStartup=true
export Autenticacao__GestorInicial__Email='gestor@exemplo.ao'
export Autenticacao__GestorInicial__PalavraPasse='ESCOLHA_OUTRA_SENHA'
dotnet run --project Backend/src/CadeLabs.Api/CadeLabs.Api.csproj
```

A palavra-passe do Gestor precisa de 10 caracteres ou mais e não pode ser uma palavra comum. O primeiro arranque cria as tabelas, os dados de referência e a conta do Gestor, e depois importa as séries do INAMET. Deixe este terminal aberto.

**4. Iniciar o frontend**, noutro terminal:

```bash
cd front/frontend
npm ci
cp .env.example .env.local
```

Em `.env.local`, preencha `API_PROXY_ALVO=http://localhost:5003` e deixe `VITE_API_URL` vazio. Depois:

```bash
npm run dev
```

> Sem `API_PROXY_ALVO` nem `VITE_API_URL`, o frontend liga-se à **API de desenvolvimento partilhada** no Render: o que gravar fica visível para a equipa.

**5. Confirmar que ficou bem**

- <http://localhost:5003/health/ready> responde 200. Enquanto a base é preparada, responde 503.
- <http://localhost:5173/> abre, e entra com o email e a palavra-passe do passo 3.
- Em **Dados climáticos → Fontes de dados** aparecem as 13 estações do INAMET. A importação continua depois de a API abrir: se faltarem, espere um pouco e actualize a página.

Se algo falhar, veja [Problemas comuns](#problemas-comuns).

## Estrutura

- `Backend/` — solução .NET 8, API, camadas de aplicação/domínio/infraestrutura e testes.
- `front/frontend/` — aplicação React + TypeScript + Vite.
- `front/docker-compose.yml` — execução isolada do frontend em desenvolvimento; não inicia API nem PostgreSQL.
- `tools/` — extracção de séries de chuva, incluindo CHIRPS v3 e ERA5-Land.
- `docs/` — arquitectura, fontes de dados, contratos e fluxos de operação.

## Pré-requisitos

- Git.
- .NET SDK 8.
- Node.js 22.12 ou superior da série 22, ou Node.js 24, com npm.
- PostgreSQL 14+ para executar a API (instalado ou em Docker).
- Docker com Docker Compose, só para correr o PostgreSQL, a API ou o frontend em contentores.

## Contas e perfis

- **Gestor inicial:** criado no arranque, só se ainda não existir nenhum Gestor, com `Autenticacao__GestorInicial__Email` e `Autenticacao__GestorInicial__PalavraPasse`.
- **Sem essas variáveis, em desenvolvimento:** a API cria `gestor@cadelabs.local` com uma palavra-passe aleatória, escrita **uma só vez** no log (procure `Gestor de desenvolvimento criado`). Nos outros ambientes não cria nenhuma conta.
- **Uma conta por perfil, para demonstração:** antes de iniciar a API, defina também:

  ```bash
  export Autenticacao__Demo__Activo=true
  export Autenticacao__Demo__PalavraPasse='ESCOLHA_UMA_SENHA'
  ```

  Cria `cliente@`, `gestor@`, `operador@` e `inspector@demo.cadelabs.local`, todas com essa palavra-passe (10 caracteres ou mais).

**Ecrã de demonstração:** está sempre no menu do Gestor. Em desenvolvimento e no ambiente dev já vem ligado; em produção é preciso pôr `DEMO_ENABLED=true` na API, e só durante a apresentação. O guião está em [`docs/DEMO.md`](docs/DEMO.md). Não ligue as contas de demonstração em produção.

## Outras formas de executar

### Ligar o frontend à API

| Variável em `.env.local` | Quando usar |
|---|---|
| `API_PROXY_ALVO=http://localhost:5003` | `npm run dev` com a API local. O Vite encaminha os pedidos, sem problemas de CORS. |
| `VITE_API_URL=http://localhost:5003` | Frontend em Docker com a API local em desenvolvimento: o browser chama a API directamente. |
| `VITE_API_URL=https://…` | Build publicado. É obrigatória no ambiente do deploy. |

Se `VITE_API_URL` estiver preenchida, `API_PROXY_ALVO` não tem efeito. Reinicie o Vite depois de mudar o ficheiro. Não ponha segredos em variáveis `VITE_`: ficam visíveis no JavaScript publicado.

### Frontend com Docker Compose

```bash
cd front
docker compose up --build
```

Só arranca o Vite, em <http://localhost:5173/>. A API e a base correm à parte. Para parar: `docker compose down`.

### API com Docker

A partir da raiz do repositório, com o contentor `cadelabs-pg` do passo 2:

```bash
docker build -f Backend/Dockerfile -t cadelabs-api .
docker network create cadelabs
docker network connect cadelabs cadelabs-pg
docker run --rm --name cadelabs-api --network cadelabs -p 5003:8080 \
  -e ASPNETCORE_ENVIRONMENT=Staging \
  -e DATABASE_URL='Host=cadelabs-pg;Port=5432;Database=cadelabs;Username=postgres;Password=ESCOLHA_UMA_SENHA;SSL Mode=Prefer' \
  -e Autenticacao__GestorInicial__Email='gestor@exemplo.ao' \
  -e Autenticacao__GestorInicial__PalavraPasse='ESCOLHA_OUTRA_SENHA' \
  cadelabs-api
```

`Staging` aplica as migrações sozinho. Fora de desenvolvimento a API recusa pedidos directos de `localhost` (CORS), por isso ligue o frontend com `API_PROXY_ALVO`.

### Publicação

O `render.yaml` descreve a base e as APIs de `dev` e `main` no Render; o frontend é publicado na Vercel com `VITE_API_URL`. Em `Production` as migrações **não** correm no arranque, a não ser com `Database__ApplyMigrationsOnStartup=true`. No Render, use a ligação interna da base; fora dele, a externa.

## Problemas comuns

| O que acontece | O que fazer |
|---|---|
| `Base de dados não configurada` | Falta `DATABASE_URL` no terminal onde corre a API. As variáveis com `export` perdem-se ao fechar o terminal. |
| A API responde 503 `A_INICIAR` durante muito tempo | A base não responde ou a ligação está errada. O log diz em que etapa falhou; a API volta a tentar sozinha. |
| Erros de tabelas inexistentes | Reinicie com `Database__ApplyMigrationsOnStartup=true`. |
| Não sei a palavra-passe do Gestor | Numa base local sem dados a guardar, apague-a, crie-a de novo e arranque com as variáveis `Autenticacao__GestorInicial__*`. Mudá-las não altera uma conta que já existe. |
| O Gestor não foi criado | Procure `GestorInicial ignorado` no log: a palavra-passe não cumpre as regras. |
| Não há estações do INAMET | Com `dotnet run`, a importação só corre se o host da base for `localhost`, `127.0.0.1` ou `::1`, para não escrever numa base remota. |
| Porta 5432 ocupada | Mude a porta do contentor (`-p 5433:5432`) e use `Port=5433` em `DATABASE_URL`. |
| Porta 5003 ocupada | Junte `--urls http://localhost:5010` ao `dotnet run` e mude `API_PROXY_ALVO`. |
| O frontend mostra dados que não são meus | Está ligado à API partilhada: preencha `API_PROXY_ALVO` e reinicie o Vite. |
| A versão do .NET não é encontrada | Instale o SDK 8. `dotnet --list-sdks` mostra as versões instaladas. |

## Fluxo dos dados de chuva

Não há carregamento de ficheiros pela aplicação. As séries do INAMET estão em `data/INAMET` e a API importa-as no arranque; as camadas do GGPN estão em `Backend/dados`. O que existe, e para que serve, vê-se em **Dados climáticos → Fontes de dados** (`GET /api/v1/dados/fontes`).

### Fontes e actualização automática

- **INAMET (principal):** 13 estações, importadas de `data/INAMET` no arranque da API. Só o INAMET decide o índice e o pagamento.
- **GGPN (confirmação):** camadas de aptidão por cultura, NDVI, SPI-3 e % da normal, lidas de `Backend/dados`. Ver [`docs/DADOS_GGPN.md`](docs/DADOS_GGPN.md).
- **CHIRPS (comparação histórica e contingência):** acumulados por célula em `Backend/dados`, gerados por `tools/chirps_celulas.py`. Nunca decide o pagamento.
- **ERA5/Open-Meteo:** é a integração externa automática actualmente implementada. Quando `FontesExternas__Era5Activo=true`, o worker consulta a API Archive para os locais ligados a apólices activas, converte `precipitation_sum` diária em observações e as encaminha pelo pipeline da API. A disponibilidade e o uso permitido dependem do plano Open-Meteo configurado.

Depois da ingestão, o worker de eventos avalia janelas de apólices com os dados gravados, respeitando papel, atribuição, completude e estado de qualidade. A ingestão de uma fonte não significa por si só que houve sinistro ou que uma apólice deve pagar. Estado, qualidade e fundamento da decisão são consultáveis em **Dados**, **Eventos** e na auditoria.

O código já permite comparar duas fontes por região e período. A comparação usa pêntadas, locais com dados, viés, EAM, RMSE, correlação e completude; dados ausentes não são convertidos em zero. INAMET/GGPEN só podem fornecer confirmação real quando as suas observações tiverem sido recebidas e aceites.

## Eventos, casos e triagem

- **Eventos** representam janelas de apólices avaliadas pelo motor e podem exigir homologação conforme as fontes/qualidade.
- **Casos** são pedidos ou ocorrências de atendimento. A triagem (classificação e prioridade) cabe ao Gestor/Operador autorizado. A primeira triagem de um caso aberto muda-o para **Em análise**; outras transições são decisões do fluxo (por exemplo, pedir informação ou encerrar), com motivo e registo na linha do tempo.
- O **Inspector** executa uma missão de campo atribuída: visita, evidências e relatório. Não é quem altera directamente o estado do caso.

## Configuração e segurança

- Segredos ficam em variáveis locais/secret manager do fornecedor, nunca em `.env` versionado, código-fonte, documentação ou commits.
- Frontend: `VITE_API_URL` (URL pública da API).
- Backend: `DATABASE_URL` ou `ConnectionStrings:Default` (a primeira tem prioridade). Nunca grave a ligação, tokens ou palavras-passe no Git, em capturas de ecrã ou em logs. Opções externas usam secções como `FontesExternas__Era5Activo`.
- `X-Demo-Perfil` e modos de demonstração destinam-se apenas a Development/Testing; não os active em produção.
- Consulte [`docs/seguranca.md`](docs/seguranca.md), [`docs/dados/FONTES-DADOS.md`](docs/dados/FONTES-DADOS.md) e [`docs/datasets-nossa.md`](docs/datasets-nossa.md) antes de carregar dados institucionais.

## Documentação relacionada

- [`docs/ARQUITECTURA.md`](docs/ARQUITECTURA.md) — camadas, dados, fluxos, garantias e limites.
- [`docs/INTERFACES.md`](docs/INTERFACES.md) — ecrãs por perfil, API e ligações às fontes de dados.
- [`docs/DADOS_GGPN.md`](docs/DADOS_GGPN.md) — camadas do GGPN, classes, aptidão e limitações.
- [`docs/dados/FONTES-DADOS.md`](docs/dados/FONTES-DADOS.md) — papéis, qualidade e fontes.
- [`docs/FECHO-DADOS.md`](docs/FECHO-DADOS.md) — decisões de implementação.
- [`tools/README.md`](tools/README.md) — planeamento e execução da extracção de séries.
- [`front/frontend/README.md`](front/frontend/README.md) — frontend: comandos e estrutura.
- [`docs/API.md`](docs/API.md) — endpoints da API.

## Verificações disponíveis

```bash
dotnet build Backend/CadeLabs.sln
dotnet test Backend/CadeLabs.sln
cd front/frontend && npm run build && npm run lint && npm test
```

Testes com serviços externos/rede podem exigir configuração adicional. Os comandos acima são sugestões; os resultados só devem ser reportados depois de os executar no ambiente correspondente.
