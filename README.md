# CADE Labs — Seguro paramétrico agrícola

Plataforma de seguro paramétrico de chuva para a NOSSA Seguros. O repositório contém uma API ASP.NET Core, frontend React/Vite, ferramentas de importação de dados meteorológicos e documentação operacional.

Esta aplicação é um protótipo de apoio operacional. As decisões de cobertura dependem da qualidade e homologação das fontes configuradas; não usar dados de demonstração como decisão real.

## O que faz

O agricultor marca a lavra no mapa e faz um seguro contra seca e excesso de chuva. O pagamento não depende de uma peritagem dos estragos: depende da chuva medida.

1. **Aceitação:** o GGPN diz se o solo é apto para a cultura.
2. **Preço:** calcula-se com a chuva de 1991 a 2025 da estação INAMET de referência. Sem estação adequada por perto, usa-se a célula de satélite CHIRPS.
3. **Acompanhamento:** durante a campanha, o índice é a chuva medida a dividir pela normal.
4. **Indemnização:** se o índice passar um limite, há pagamento. É automático quando todas as condições se cumprem; nos outros casos decide um Operador e o Gestor autoriza.

- **Províncias:** Huíla, Cuanza-Sul e Icolo e Bengo (nesta última só há monitorização: o solo não é apto para as culturas do piloto).
- **Culturas:** milho, feijão e batata-doce.
- **Perfis:** Agricultor, Gestor, Operador e Inspector.
- **Simulado nesta versão:** o pagamento do prémio e da indemnização.

## Índice

- [Instalação rápida](#instalação-rápida): no seu computador
- [Variáveis de ambiente](#variáveis-de-ambiente)
- [Instalar noutro servidor](#instalar-noutro-servidor): produção, actualizações e cópias de segurança
- [Custos](#custos)
- [Problemas comuns](#problemas-comuns)
- [Verificações disponíveis](#verificações-disponíveis): build e testes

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

## Variáveis de ambiente

Em variáveis de ambiente, `__` (dois traços baixos) separa as secções: `Cors:AllowedOrigins` escreve-se `Cors__AllowedOrigins__0`.

### API

| Variável | Obrigatória | Para que serve |
|---|---|---|
| `DATABASE_URL` | **Sim** | Ligação ao PostgreSQL: `postgres://utilizador:senha@servidor:5432/base` ou `Host=…;Port=…;Database=…`. Tem prioridade sobre `ConnectionStrings__Default`. |
| `ASPNETCORE_ENVIRONMENT` | Recomendada | `Development`, `Staging` ou `Production`. Com `dotnet run` é `Development`; no Docker, sem nada definido, é `Production`. |
| `Database__ApplyMigrationsOnStartup` | **Sim, em `Production`** | `true` cria ou actualiza as tabelas e os dados de referência no arranque. Por omissão só está ligada em `Staging`. |
| `Autenticacao__GestorInicial__Email` e `…__PalavraPasse` | **No primeiro arranque** | Criam o primeiro Gestor. São ignoradas se já houver um. |
| `Cors__AllowedOrigins__0` | Se o site e a API tiverem endereços diferentes | Endereço do site, com `https://` e sem barra final. Para mais endereços, use `__1`, `__2`… Cada número substitui o da mesma posição em `appsettings.json`. |
| `Autenticacao__ChaveAssinatura` | Não | Chave dos tokens, com 32 bytes ou mais. Sem ela, a API gera uma e guarda-a na base. |
| `PORT` | Não | Porta da API. No Docker é 8080; com `dotnet run` é 5003. |
| `FontesExternas__Era5Activo` | Não | Leituras complementares do Open-Meteo. Desligada em `Production`, ligada nos outros ambientes. |
| `DEMO_ENABLED` | Não | Ecrã de demonstração. Desligado em `Production`, ligado nos outros ambientes. |
| `Autenticacao__Demo__Activo` e `…__PalavraPasse` | Não | Contas de demonstração. Nunca em produção. |
| `ProxyReverso__Saltos` | Não | Número de proxies à frente da API (1 por omissão). Errado, os limites por IP deixam de funcionar bem. |
| `Inamet__Pasta` | Não | Pasta das séries INAMET, se não for `data/INAMET`. |
| `Logging__Formato` | Não | `simples` mostra os logs em texto em vez de JSON. |

### Frontend

São lidas **no build**: depois de as mudar, é preciso voltar a gerar e publicar o site.

| Variável | Para que serve |
|---|---|
| `VITE_API_URL` | Endereço da API, sem barra final. Vazia quando o site e a API estão no mesmo endereço. |
| `API_PROXY_ALVO` | Só para `npm run dev`: API para onde o Vite encaminha os pedidos. |
| `VITE_MAPA_SATELITE` e `VITE_MAPA_RUAS` | Outro fornecedor de mapas. Vazias, usam-se a Esri e o OpenStreetMap. |

## Instalar noutro servidor

Há dois caminhos: um servidor próprio com Docker ou a nuvem (Render e Vercel). Estes passos foram escritos a partir do código e ainda não foram ensaiados num servidor novo: faça primeiro um ensaio sem dados reais.

### Opção A: servidor próprio

O site e a API ficam no mesmo endereço, por isso não é preciso mexer em CORS. Precisa de Linux com Docker, Git, Node.js (só para o build do site), nginx e um domínio com certificado HTTPS.

**1. Base de dados**, depois de obter o código como na instalação rápida:

```bash
docker network create cadelabs
docker run -d --name cadelabs-pg --network cadelabs --restart unless-stopped \
  -v cadelabs-dados:/var/lib/postgresql/data \
  -e POSTGRES_PASSWORD='ESCOLHA_UMA_SENHA' -e POSTGRES_DB=cadelabs postgres:16
```

A base não fica exposta à Internet: só a API lhe chega.

**2. Configuração da API.** Crie `/etc/cadelabs.env` fora do repositório, **sem aspas** nos valores, e proteja-o com `sudo chmod 600 /etc/cadelabs.env`:

```ini
ASPNETCORE_ENVIRONMENT=Production
DATABASE_URL=Host=cadelabs-pg;Port=5432;Database=cadelabs;Username=postgres;Password=ESCOLHA_UMA_SENHA;SSL Mode=Prefer
Database__ApplyMigrationsOnStartup=true
Autenticacao__GestorInicial__Email=gestor@exemplo.ao
Autenticacao__GestorInicial__PalavraPasse=ESCOLHA_OUTRA_SENHA
```

**3. API**, na raiz do repositório:

```bash
docker build -f Backend/Dockerfile -t cadelabs-api .
sudo docker run -d --name cadelabs-api --network cadelabs --restart unless-stopped \
  -p 127.0.0.1:5003:8080 --env-file /etc/cadelabs.env cadelabs-api
docker logs -f cadelabs-api
```

**4. Site:**

```bash
cd front/frontend
npm ci
VITE_API_URL= npm run build
sudo mkdir -p /var/www/cadelabs
sudo cp -r dist/. /var/www/cadelabs/
```

**5. nginx.** Dentro de `server { … }`, já com HTTPS configurado:

```nginx
root /var/www/cadelabs;
client_max_body_size 100m;

add_header Content-Security-Policy "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; font-src 'self' data:; img-src 'self' data: blob: https://server.arcgisonline.com https://tile.openstreetmap.org; connect-src 'self'; frame-src https://www.google.com https://maps.google.com; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'" always;
add_header X-Frame-Options DENY always;
add_header X-Content-Type-Options nosniff always;
add_header Referrer-Policy strict-origin-when-cross-origin always;
add_header Permissions-Policy "geolocation=(self), camera=(self), microphone=()" always;

location / { try_files $uri /index.html; }
location /assets/ { try_files $uri =404; }
location ~ ^/(api|health) {
    proxy_pass http://127.0.0.1:5003;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $remote_addr;
    proxy_set_header X-Forwarded-Proto $scheme;
}
```

Aplique com `sudo nginx -t && sudo systemctl reload nginx`. O HTTPS é necessário: sem ele, o browser não dá a localização, e as palavras-passe circulariam sem protecção.

### Opção B: Render e Vercel

1. **Render:** crie um Blueprint a partir do `render.yaml`, que descreve a base e duas APIs (`dev` e `main`). Para uma instalação separada, mude os nomes. **As duas APIs partilham a mesma base:** em produção real, crie uma para cada.
2. **API de produção no Render:** acrescente `Database__ApplyMigrationsOnStartup=true`, as variáveis `Autenticacao__GestorInicial__*` e `Cors__AllowedOrigins__0` com o endereço do site.
3. **Vercel:** importe o repositório com a pasta raiz `front/frontend`, o comando `npm run build` e a saída `dist`. Defina `VITE_API_URL` com o endereço da API.
4. **`front/frontend/vercel.json`:** em `connect-src`, ponha o endereço da sua API. Sem isto o browser bloqueia todos os pedidos. Se mudar o fornecedor de mapas, acrescente-o em `img-src`.
5. Volte a publicar o site.

No Render, use a ligação interna da base. O `render.yaml` aceita ligações à base de qualquer IP; para fechar, use `ipAllowList: []`.

### Confirmar a instalação

```bash
curl -i https://SEU_DOMINIO/health         # 200: a API está de pé
curl -i https://SEU_DOMINIO/health/ready   # 200: a base está pronta (503 enquanto prepara)
```

Na opção B, use o endereço da API. Depois:

1. Entre com a conta do Gestor e veja as 13 estações em **Dados climáticos → Fontes de dados**.
2. Retire as variáveis `Autenticacao__GestorInicial__*` e volte a criar o contentor.
3. Crie as contas de Operador e Inspector.
4. Reveja com a NOSSA os parâmetros do seguro antes de vender: alguns são estimativas.

### Actualizar

Faça primeiro uma cópia de segurança. Depois, na raiz do repositório:

```bash
git pull
docker build -f Backend/Dockerfile -t cadelabs-api .
docker rm -f cadelabs-api
```

Repita o `docker run` do passo 3 e o passo 4. As tabelas são actualizadas no arranque, com `Database__ApplyMigrationsOnStartup=true`.

### Cópias de segurança

Tudo o que é gravado, incluindo fotografias e anexos, está no PostgreSQL: basta copiar a base.

```bash
docker exec cadelabs-pg pg_dump -U postgres -Fc cadelabs > cadelabs-$(date +%F).dump
```

Para repor, pare a API e carregue a cópia. **Isto substitui os dados actuais:**

```bash
docker stop cadelabs-api
docker exec -i cadelabs-pg pg_restore -U postgres -d cadelabs --clean --if-exists < cadelabs-AAAA-MM-DD.dump
docker start cadelabs-api
```

Faça uma cópia por dia, guarde-a noutro servidor e ensaie a reposição. A cópia contém dados pessoais: proteja-a.

## Custos

Preços de lista consultados a 20/12/2026, em dólares e sem impostos. Confirme-os antes de orçamentar.

### Hoje

**0 USD por mês**, com os planos gratuitos descritos no `render.yaml` e o site na Vercel. Servem para demonstração, não para produção:

- A base gratuita do Render tem 1 GB e **expira 30 dias depois de criada**. Há mais 14 dias para a passar a paga; depois é apagada.
- As APIs gratuitas adormecem sem uso, e o primeiro pedido demora cerca de um minuto.
- A Vercel Hobby e o Open-Meteo gratuito são só para uso não comercial.

### Produção na nuvem (estimativa mínima)

| Item | USD por mês |
|---|---|
| API no Render, plano Starter (512 MB) | 7 |
| PostgreSQL no Render, 1 GB de memória | 19, mais 0,30 por GB de disco |
| Vercel Pro, 1 lugar | 20 |
| **Total** | **cerca de 46, mais o disco** |
| Ambiente de testes separado (API e base pequena) | + 13, mais o disco |
| Open-Meteo comercial, só se ligar o ERA5 | + 29 ou mais |

Num servidor próprio (opção A), estas linhas são substituídas pelo custo do servidor. O ERA5 não decide pagamentos e pode ficar desligado.

### Por orçamentar

- Acesso aos dados actualizados do INAMET e do GGPN.
- Contrato para os mapas: confirmar as condições da Esri e do OpenStreetMap.
- Gateway de pagamento, SMS e email, que ainda não estão ligados.
- Domínio, cópias de segurança noutro local, vigilância e manutenção.
- Visitas dos Inspectores.

Fontes: [Render](https://render.com/pricing), [planos gratuitos do Render](https://render.com/docs/free), [Vercel](https://vercel.com/docs/pricing), [Vercel Hobby](https://vercel.com/docs/plans/hobby), [Open-Meteo](https://open-meteo.com/en/pricing).

## Problemas comuns

| O que acontece | O que fazer |
|---|---|
| `Base de dados não configurada` | Falta `DATABASE_URL` no terminal onde corre a API. As variáveis com `export` perdem-se ao fechar o terminal. |
| A API responde 503 `A_INICIAR` durante muito tempo | A base não responde ou a ligação está errada. O log diz em que etapa falhou; a API volta a tentar sozinha. |
| Erros de tabelas inexistentes | Reinicie com `Database__ApplyMigrationsOnStartup=true`. |
| Não sei a palavra-passe do Gestor | Numa base local sem dados a guardar, apague-a, crie-a de novo e arranque com as variáveis `Autenticacao__GestorInicial__*`. Mudá-las não altera uma conta que já existe. |
| O Gestor não foi criado | Procure `GestorInicial ignorado` no log: a palavra-passe não cumpre as regras. |
| Não há estações do INAMET | Com `dotnet run`, a importação só corre se o host da base for `localhost`, `127.0.0.1` ou `::1`, para não escrever numa base remota. |
| O site abre, mas todos os pedidos à API falham | Veja a consola do browser. Se falar de `Content-Security-Policy`, falta a API em `connect-src`; se falar de `CORS`, falta o site em `Cors__AllowedOrigins__0`. |
| Mudei `VITE_API_URL` e nada mudou | É lida no build: volte a gerar e a publicar o site. |
| Porta 5432 ocupada | Mude a porta do contentor (`-p 5433:5432`) e use `Port=5433` em `DATABASE_URL`. |
| Porta 5003 ocupada | Junte `--urls http://localhost:5010` ao `dotnet run` e mude `API_PROXY_ALVO`. |
| O frontend mostra dados que não são meus | Está ligado à API partilhada: preencha `API_PROXY_ALVO` e reinicie o Vite. |
| A versão do .NET não é encontrada | Instale o SDK 8. `dotnet --list-sdks` mostra as versões instaladas. |

## Fluxo dos dados de chuva

Não há carregamento de ficheiros pela aplicação. As séries do INAMET estão em `data/INAMET` e a API importa-as no arranque; as camadas do GGPN estão em `Backend/dados`. O que existe, e para que serve, vê-se em **Dados climáticos → Fontes de dados** (`GET /api/v1/dados/fontes`).

### Fontes e actualização automática

- **INAMET (principal):** 13 estações, importadas de `data/INAMET` no arranque da API. Onde há estação de referência, é o INAMET que decide o índice e o pagamento.
- **GGPN (confirmação):** camadas de aptidão por cultura, NDVI, SPI-3 e % da normal, lidas de `Backend/dados`. Ver [`docs/DADOS_GGPN.md`](docs/DADOS_GGPN.md).
- **CHIRPS (comparação histórica e contingência):** acumulados por célula em `Backend/dados`, gerados por `tools/chirps_celulas.py`. Serve de referência onde não há estação INAMET adequada; nesse caso, um Operador confirma antes de pagar.
- **ERA5/Open-Meteo:** é a integração externa automática actualmente implementada. Quando `FontesExternas__Era5Activo=true`, o worker consulta a API Archive para os locais ligados a apólices activas, converte `precipitation_sum` diária em observações e as encaminha pelo pipeline da API. A disponibilidade e o uso permitido dependem do plano Open-Meteo configurado.

Depois da ingestão, o worker de eventos avalia janelas de apólices com os dados gravados, respeitando papel, atribuição, completude e estado de qualidade. A ingestão de uma fonte não significa por si só que houve sinistro ou que uma apólice deve pagar. Estado, qualidade e fundamento da decisão são consultáveis em **Dados**, **Eventos** e na auditoria.

O código já permite comparar duas fontes por região e período. A comparação usa pêntadas, locais com dados, viés, EAM, RMSE, correlação e completude; dados ausentes não são convertidos em zero. INAMET/GGPEN só podem fornecer confirmação real quando as suas observações tiverem sido recebidas e aceites.

## Eventos, casos e triagem

- **Eventos** representam janelas de apólices avaliadas pelo motor e podem exigir homologação conforme as fontes/qualidade.
- **Casos** são pedidos ou ocorrências de atendimento. A triagem (classificação e prioridade) cabe ao Gestor/Operador autorizado. A primeira triagem de um caso aberto muda-o para **Em análise**; outras transições são decisões do fluxo (por exemplo, pedir informação ou encerrar), com motivo e registo na linha do tempo.
- O **Inspector** executa uma missão de campo atribuída: visita, evidências e relatório. Não é quem altera directamente o estado do caso.

## Configuração e segurança

- Segredos ficam em variáveis locais/secret manager do fornecedor, nunca em `.env` versionado, código-fonte, documentação ou commits.
- A lista completa está em [Variáveis de ambiente](#variáveis-de-ambiente). Nunca grave ligações, tokens ou palavras-passe no Git, em capturas de ecrã ou em logs.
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
