# HackathonNS

Repositório do projeto do grupo CADE Labs para o hackathon da Nossa Seguros — 3ª. edição. A solução consiste numa plataforma digital para seguro paramétrico de chuva. 

## Frontend em desenvolvimento com Docker 

### Pré-requisitos

- Docker instalado e em execução;
- Docker Compose disponível através do comando `docker compose`.

### Iniciar 

Execute os comandos a partir deste diretório (`HackathonNS`):

```bash
cd front
docker compose up --build
```

Quando o container estiver pronto, abra [http://localhost:5173](http://localhost:5173).

O Compose monta `front/frontend` dentro do container e expõe a porta `5173`. Assim, as alterações aos arquivos do frontend são refletidas automaticamente pelo Vite.

Para iniciar em segundo plano:

```bash
cd front
docker compose up --build -d
```

Para acompanhar os logs:

```bash
cd front
docker compose logs -f frontend
```

Para parar o frontend:

```bash
cd front
docker compose down
```

### Configuração da API

Por padrão, o frontend usa a API de desenvolvimento hospedada em:

```text
https://cadelabs-api-dev.onrender.com
```

Portanto, para abrir o frontend, não é obrigatório iniciar o backend local.
Na primeira requisição, a API gratuita do Render pode levar até cerca de um minuto para acordar.

Para usar o backend local, crie `front/frontend/.env.local` com:

```env
VITE_API_URL=http://localhost:5003
```

Depois, reinicie o container para carregar a variável:

```bash
cd front
docker compose up --build
```

O frontend também pode ser executado sem backend, usando os dados simulados:

```text
http://localhost:5173/?mock=1
```

Esse modo é o recomendado para testar a interface sem configurar banco de
dados. Também pode ser ativado criando `front/frontend/.env.local` com:

```env
VITE_USE_MOCK=1
```

### Executar o backend localmente (opcional)

Use o backend local apenas quando precisar testar a API e a persistência em
PostgreSQL. O backend exige .NET 8 SDK e uma instância PostgreSQL acessível.


A API ficará disponível em [http://localhost:5003](http://localhost:5003) e o
endpoint de verificação será
[http://localhost:5003/health](http://localhost:5003/health).

Em outro terminal, configure o frontend para usar essa API:

```bash
cd front/frontend
cp .env.example .env.local
```

Edite `front/frontend/.env.local` e deixe estas opções:

```env
VITE_API_URL=http://localhost:5003
VITE_USE_MOCK=0
```

Depois reinicie o frontend para o Vite carregar as variáveis:

```bash
cd front
docker compose up --build
```

Se a base ainda não existir, crie-a no PostgreSQL antes de iniciar a API:

```sql
CREATE DATABASE cadelabs;
```

### Executar sem Docker

Se necessário, também é possível executar apenas o frontend com Node.js:

```bash
cd front/frontend
npm ci
npm run dev
```

Nesse caso, o endereço continua a ser [http://localhost:5173](http://localhost:5173).

### Se a página aparecer em branco

1. Abra `http://localhost:5173/?mock=1`. Se funcionar, o frontend está a
   carregar e o problema está na API remota ou na configuração do backend.
2. Verifique a consola do navegador e os logs do frontend:

   ```bash
   cd front
   docker compose logs -f frontend
   ```

3. Se estiver a usar o backend local, confirme
   `http://localhost:5003/health` e verifique se `VITE_API_URL` está correto.

## Dados climáticos e requisitos da NOSSA

- Fontes, papéis (decisora, confirmação, contingência, sombra), licenças e custos: `docs/dados/FONTES-DADOS.md`.
- Dados entregues pela NOSSA (ficam Restritos, fora do repositório): `docs/datasets-nossa.md`.
- As 10 demonstrações obrigatórias e onde cada requisito está: `docs/requisitos-nossa.md`; roteiro em `docs/roteiro-demo.md`.
- Desempenho medido no Postgres: `docs/desempenho.md`. Fecho desta fase: `docs/FECHO-DADOS.md`.
- O ERA5 (Open-Meteo, sem chave) é a contingência em Development e Staging. Em produção está desligado (o plano gratuito do Open-Meteo é só não comercial); muda-se com `FontesExternas__Era5Activo`.
- **Importação de dados: um ficheiro de cada vez.** `POST /api/v1/ficheiros-dados` (Gestor ou Operador) com a fonte, a província, o município e um CSV. Devolve a prévia e depois aceita-se ou rejeita-se o lote. Guia do formulário: `docs/front/formulario-importacao.md`. Fecho desta fase: `docs/FECHO-IMPORTACAO.md`.
- A entrada em massa (zip e `importar-massa`) saiu do contrato público: só com `Importacao__EmMassaActiva=true` (desligada por omissão).
