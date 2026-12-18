# CADE Labs — Seguro paramétrico agrícola

Plataforma de seguro paramétrico de chuva para a NOSSA Seguros. O repositório contém uma API ASP.NET Core, frontend React/Vite, ferramentas de importação de dados meteorológicos e documentação operacional.

Esta aplicação é um protótipo de apoio operacional. As decisões de cobertura dependem da qualidade e homologação das fontes configuradas; não usar dados de demonstração como decisão real.

## Frontend em desenvolvimento com Docker 

## Estrutura

- `Backend/` — solução .NET 8, API, camadas de aplicação/domínio/infraestrutura e testes.
- `front/frontend/` — aplicação React + TypeScript + Vite.
- `front/docker-compose.yml` — execução isolada do frontend em desenvolvimento; não inicia API nem PostgreSQL.
- `tools/` — extracção de séries de chuva, incluindo CHIRPS v3 e ERA5-Land.
- `docs/` — arquitectura, fontes de dados, contratos e fluxos de operação.

## Pré-requisitos

- Git.
- .NET SDK 8.
- Node.js e npm compatíveis com a versão de Vite fixada em `front/frontend/package-lock.json` (Node 22+ recomendado).
- PostgreSQL 14+ acessível para executar a API.
- Docker Desktop/Engine e Docker Compose, apenas se preferir o frontend em contentor.

## Executar o frontend

### Com Node.js

```bash
cd front/frontend
npm ci
cp .env.example .env.local
```

Edite `.env.local`: para usar a API local, defina `VITE_API_URL=http://localhost:5003`; para usar a API de desenvolvimento, indique a URL disponibilizada pela equipa. Não coloque credenciais neste ficheiro nem o versione. Depois:

```bash
npm run dev
```

Abra <http://localhost:5173/>. `npm run build` executa a verificação de tipos e gera `dist/`; `npm run lint` executa o linter.

### Com Docker Compose

```bash
cd front
docker compose up --build
```

Abra <http://localhost:5173/>. Este Compose só arranca o Vite; a API e a base de dados têm de estar acessíveis separadamente. Para parar: `docker compose down`.

## Executar a API localmente

1. Crie uma base PostgreSQL vazia (por exemplo, `cadelabs`) e confirme host, porta, utilizador e palavra-passe.
2. Configure a ligação fora do repositório. A API aceita `DATABASE_URL` ou `ConnectionStrings:Default`. Exemplo para bash, apenas na sessão local:

   ```bash
   export DATABASE_URL='Host=localhost;Port=5432;Database=cadelabs;Username=SEU_UTILIZADOR;Password=SUA_SENHA;SSL Mode=Prefer'
   export Database__ApplyMigrationsOnStartup=true
   ```

   Substitua os marcadores pelos seus valores locais. Nunca grave a ligação completa, tokens ou passwords no Git, em screenshots ou logs.

3. Inicie a API:

   ```bash
   dotnet run --project Backend/src/CadeLabs.Api/CadeLabs.Api.csproj
   ```

   A API escuta em <http://localhost:5003>. O arranque aplica migrações e dados de referência se `Database__ApplyMigrationsOnStartup=true`. Para desligar esta opção, use `false` depois de preparar a base por outro processo.

4. Configure `front/frontend/.env.local` com `VITE_API_URL=http://localhost:5003` e inicie o frontend. Verifique `/health` e `/swagger` na API; o Swagger pode estar desactivado conforme o ambiente/configuração.

Em PowerShell, use `$env:DATABASE_URL` e `$env:Database__ApplyMigrationsOnStartup` em vez de `export`. Em Render, use o campo de ambiente do serviço e uma URL interna da base; não use a URL interna fora da rede Render.

## Fluxo dos dados de chuva

### Carregar um CSV

No menu do Gestor, em **Dados climáticos → Ficheiros**:

1. Seleccione uma fonte elegível, província (código do catálogo), município e CSV.
2. **Ver prévia** envia o ficheiro para `POST /api/v1/ficheiros-dados`. O backend valida formato, mapeamento, datas, unidades, duplicados e qualidade, e cria um lote pendente; ainda não publica observações.
3. Reveja erros/avisos e escolha **Aceitar e gravar** ou **Rejeitar**. Só a aceitação publica as linhas válidas no pipeline comum de observações. Conflitos podem ficar em quarentena para revisão.
4. O ficheiro original fica registado com hash e permissões de uso; a página lista os ficheiros recebidos, não os descarrega nem os interpreta como fonte em tempo real.

Um CSV por envio, até aos limites mostrados pela API. Os formatos e a interpretação de coordenadas estão em [`docs/front/formulario-importacao.md`](docs/front/formulario-importacao.md). Ficheiros com coordenadas explícitas preservam o ponto da estação; sem elas, a aplicação pode usar uma célula/centroide aproximado, que não equivale a uma estação medida.

### Fontes e actualização automática

- **INAMET:** fonte de observações de estação; no estado actual recebe séries por importação. A seed deixa-a inactiva até existirem dados e validação. A plataforma pública agroclimática do INAMET cobre Huíla, Cunene e Namibe e divulga produtos/indicadores; não foi identificado um contrato público de API de precipitação para integração directa.
- **GGPEN:** fonte de confirmação configurada no catálogo; a API local recebe dados pelo fluxo de ingestão, mas não consulta automaticamente um serviço GGPEN externo. Os serviços públicos encontrados descrevem produtos geoespaciais/vegetação e prestação de serviços, sem contrato público de API de precipitação.
- **CHIRPS v3:** a ferramenta `tools/extrair_chuva.py` pode obter os rasters públicos oficiais e extrair séries nos locais configurados; o resultado segue para `POST /api/v1/fontes/chirps/importar`. É uma ingestão de grelha, não observação de estação nem endpoint de eventos.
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
- Backend: `DATABASE_URL` ou `ConnectionStrings:Default`; opções externas usam secções como `FontesExternas__Era5Activo`.
- `X-Demo-Perfil` e modos de demonstração destinam-se apenas a Development/Testing; não os active em produção.
- Consulte [`docs/seguranca.md`](docs/seguranca.md), [`docs/dados/FONTES-DADOS.md`](docs/dados/FONTES-DADOS.md) e [`docs/datasets-nossa.md`](docs/datasets-nossa.md) antes de carregar dados institucionais.

## Documentação relacionada

- [`docs/front/formulario-importacao.md`](docs/front/formulario-importacao.md) — formato e prévia de CSV.
- [`docs/dados/FONTES-DADOS.md`](docs/dados/FONTES-DADOS.md) — papéis, qualidade e fontes.
- [`docs/FECHO-DADOS.md`](docs/FECHO-DADOS.md) e [`docs/FECHO-IMPORTACAO.md`](docs/FECHO-IMPORTACAO.md) — decisões de implementação.
- [`tools/README.md`](tools/README.md) — planeamento e execução da extracção de séries.
- [`Backend/README.md`](Backend/README.md) e [`front/frontend/README.md`](front/frontend/README.md) — instruções específicas dos componentes.

## Verificações disponíveis

```bash
dotnet build Backend/CadeLabs.sln
dotnet test Backend/CadeLabs.sln
cd front/frontend && npm run build && npm run lint
```


Testes com serviços externos/rede podem exigir configuração adicional. Os comandos acima são sugestões; os resultados só devem ser reportados depois de os executar no ambiente correspondente.
