# Pendências

Coisas que não ficaram feitas nesta sessão, com o motivo e uma sugestão.

## 1. Aplicar a migração à BD partilhada (Render)

- **O quê:** a migração `20261212014949_AdicionarParametrosCasosAuditoria` está gerada e validada, mas não foi aplicada.
- **Motivo:** a sessão não tinha nenhuma ligação à BD configurada por variável de ambiente, e a BD é partilhada com o prod. Aplicar é decisão tua.
- **O que foi verificado:**
  - numa BD Postgres 16 vazia (Docker) as 4 migrações correram do zero;
  - `dotnet ef migrations has-pending-model-changes` diz "No changes";
  - o `Up` não tem nenhum `Drop`, `Rename` nem `AlterColumn`.
- **O que a migração faz:**
  - acrescenta 6 colunas a `produtos_seguro` e 3 a `indemnizacoes`, todas anuláveis ou com valor por omissão;
  - preenche `ProdutoRaizId` com o próprio `Id`;
  - cria as tabelas `casos`, `caso_eventos` e `registos_auditoria`, e os índices.
- **Sugestão:**
  ```bash
  cd Backend
  export ConnectionStrings__Default='<a tua ligação>'
  DOTNET_ROLL_FORWARD=Major dotnet ef migrations script 20261211233754_AdicionarMotorParametrico -p src/CadeLabs.Infrastructure -s src/CadeLabs.Api -o /tmp/p3.sql   # revê o SQL
  DOTNET_ROLL_FORWARD=Major dotnet ef database update -p src/CadeLabs.Infrastructure -s src/CadeLabs.Api
  ```
  **Atenção:** a API aplica as migrações sozinha ao arrancar (`Program.cs`, linha 35, `MigrateAsync`). Assim que fizeres deploy desta versão no Render, a migração é aplicada à BD partilhada, mesmo sem correres nada à mão. Faz primeiro a verificação do índice (abaixo).
- **Risco:** depois de migrar, uma API antiga que ainda esteja a correr vai encontrar nas indemnizações os estados novos (`AguardaAutorizacao`, `Autorizada`, `Suspensa`) e falha ao lê-los. Faz o deploy da API nova logo a seguir à migração, ou deixa que seja ela a migrar.
- **Índice único "uma versão activa por cultura":** se o prod tiver dois produtos activos da mesma cultura, a criação desse índice falha. Verifica antes com `SELECT "Cultura", count(*) FROM produtos_seguro WHERE "Activo" GROUP BY 1 HAVING count(*) > 1;`. O resultado deve vir vazio.

## 2. Fase 7: Missões (opcional), não feita

- **O quê:** missões de inspecção (criar, aceitar, enviar relatório, rever). As acções de auditoria já estão reservadas em `AccoesAuditoria`.
- **Motivo:** exigiria tabelas novas, ou seja, uma segunda migração. A regra era uma só migração aditiva.
- **Sugestão:** criar as entidades `Missao` e `RelatorioMissao` ligadas a `Caso` (o perfil `Inspector` já existe no cabeçalho `X-Demo-Perfil`) e gerar uma migração nova `AdicionarMissoes`, também aditiva.

## 3. Frontend não ligado aos novos endpoints

- **O quê:** o backend tem o contrato completo (`docs/API.md`), mas o `front/` não foi alterado nesta sessão.
- **Sugestão:** começar pelo painel (`GET /painel/indicadores`) e pela lista de casos (`GET /casos`). Todos os pedidos de funcionário devem enviar `X-Demo-Perfil: FuncionarioNossa`.

## 4. Divergências entre o front e o backend (resolvidas na P4, 12/12 à tarde)

> **Estado:** todas resolvidas do lado do front: corpo plano em versões, rota `confirmar-pagamento-simulado`, sonda de capacidades em vez de `POR_PUBLICAR`, fórmulas locais em vez de `GET /formulas`, e missões só no modo contingência. A tabela abaixo fica como histórico.

Verificado em `front/frontend/src/api/client.ts` às 03:00. Não toquei no front. O backend segue o contrato combinado: os DTOs são a fonte de verdade.

| O front chama | O backend tem | Sugestão |
|---|---|---|
| `POST /produtos/{id}/versoes` com `{parametros: {...}, motivo}` | corpo **plano**: `{taxaPremio, …, fases, motivo}` | No front: `{ ...p, motivo }` |
| `POST /indemnizacoes/{id}/pagamento-simulado` | `POST /indemnizacoes/{id}/confirmar-pagamento-simulado` | Mudar a rota no front |
| `GET /formulas` | não existe (o front tem um *fallback* local `FORMULAS`); as fórmulas do painel vêm em `GET /painel/indicadores → formulas` | Usar o fallback, ou ler de `indicadores.formulas` |
| `GET/POST /missoes…` | não existe (Fase 7 não feita) | O front já trata a falta com `ouVazio` |
| `POR_PUBLICAR` marca `casos`, `indemnizacoes`, `parametros`, `auditoria`, `cenarioC`, `carteira` como "ainda não publicados" | **já estão publicados** | Tirar esses itens do conjunto quando o backend novo estiver em deploy |

Os tipos de `front/frontend/src/api/tipos.ts` não foram comparados campo a campo. Usa os exemplos reais da `docs/API.md`.

## 5. P4: o que ficou por fazer

- **Missões/Inspector no servidor** (item 18 a): não implementado. O perfil Inspector está escondido fora do modo contingência. Para o fazer: entidades `Missao` + `RelatorioMissao`, migração aditiva nova `AdicionarMissoes`, regra "o relatório nunca autoriza pagamento". A sonda do front (`GET /missoes`) liga o perfil sozinha quando o endpoint existir.
- **Notificações antigas "Chuva de dd/mm"** que já estão na BD partilhada não foram apagadas. O front agrupa-as por semana; as novas já não são criadas.
- **Avisos `only-export-components` do oxlint** (5, já existiam): `Campo.tsx`, `comum.tsx` e `contexto.tsx` exportam funções junto com componentes. Só afecta o fast refresh em desenvolvimento.
- **Cenário C no servidor:** fecha com chuva manual (INAMET) dos dias em falta, não com "Avançar". Se quiseres o botão também no servidor, acrescenta C ao `DemoService.AvancarAsync` (hoje: "Só os cenários A e B avançam.").
- **`OperationCanceledException` no log da API:** quando o browser cancela um pedido ao mudar de ecrã, o `ErrorHandlingMiddleware` regista-o como `fail`. Não afecta o utilizador; pode passar a `debug`.

## 6. Comandos que tens de correr

1. **Antes de qualquer deploy** (a API aplica as migrações ao arrancar no Render), na BD partilhada:
   ```sql
   SELECT "Cultura", count(*) FROM produtos_seguro WHERE "Activo" GROUP BY 1 HAVING count(*) > 1;
   ```
   Tem de vir **vazio**. A P4 **não** criou migrações novas: a única pendente continua a ser `20261212014949_AdicionarParametrosCasosAuditoria` (§1).
2. Verificar localmente:
   ```bash
   cd Backend && DOTNET_ROLL_FORWARD=Major dotnet test CadeLabs.sln        # 82/82
   cd ../front/frontend && npm run build && npx oxlint && npx vitest run  # 21/21
   npm run dev   # http://localhost:5173 ; pior caso: http://localhost:5173/?data=worst
   ```
3. Commits: ver `RELATORIO_FINAL.md`, secção "P4 · commits sugeridos".

## 7. P5: cobertura nacional, o que falta e o que está por confirmar

### 7.1 Migração `20261212134527_AdicionarCoberturaNacional` (gerada, NÃO aplicada à BD partilhada)

**Atenção:** a API aplica as migrações e corre o seeder **ao arrancar**. Um deploy desta versão no Render:
1. aplica a migração à BD partilhada;
2. cria **16 estações "[DEMO] Estação de exemplo · {capital}"** (províncias sem estação) e **6 produtos [DEMO]** (Mandioca, Feijão, Massambala, Batata-doce, Amendoim, Arroz de sequeiro), só se a cultura ainda não tiver produto activo.

O que a migração faz:
- colunas novas com valor por omissão em `fazendas`, `parcelas`, `estacoes_meteorologicas`, `fases_cobertura`, `produtos_seguro`, `apolices` e `casos`;
- tabela nova `parcela_culturas` e, por SQL, 1 linha a 100% por parcela existente (campanha calculada a partir do `CreatedAt`);
- **duas excepções a "só aditivas"** (ver DECISOES.md): alarga `AreaHectares` de 12,2 para 14,4 e troca o índice único de produto activo por cultura por um de (cultura, região), que é mais permissivo.

Validada numa BD Postgres 16 descartável (Docker): migração anterior → linhas antigas inseridas à mão → migração nova. O backfill, as omissões e o índice ficaram como esperado; `has-pending-model-changes` diz "No changes".

Verificações SQL **antes** do deploy (só leitura):
```sql
-- áreas que não cabem em 14,4 (deve vir 0; o máximo é 9 999 999 999,9999)
SELECT count(*) FROM fazendas WHERE "AreaHectares" >= 10000000000;
-- nomes de estação que vão colidir com as [DEMO] (deve vir vazio)
SELECT "Nome" FROM estacoes_meteorologicas WHERE "Nome" LIKE '[DEMO] Estação de exemplo%';
-- culturas que já têm produto activo (essas não recebem produto [DEMO])
SELECT "Cultura", "Nome" FROM produtos_seguro WHERE "Activo";
```
Verificações **depois**:
```sql
SELECT count(*) FROM parcelas p WHERE NOT EXISTS (SELECT 1 FROM parcela_culturas pc WHERE pc."ParcelaId" = p."Id"); -- 0
SELECT "AreaUnidade", count(*) FROM parcelas GROUP BY 1;                       -- só 'Ha'
SELECT "Tipo", "Demo", count(*) FROM estacoes_meteorologicas GROUP BY 1, 2;  -- Estacao/false = reais; Estacao/true = 16 [DEMO]
SELECT "Cultura", "RegiaoCodigo", count(*) FROM produtos_seguro WHERE "Activo" GROUP BY 1, 2 HAVING count(*) > 1; -- vazio
```
Para rever o SQL antes:
```bash
cd Backend
DOTNET_ROLL_FORWARD=Major dotnet ef migrations script 20261212014949_AdicionarParametrosCasosAuditoria 20261212134527_AdicionarCoberturaNacional \
  -p src/CadeLabs.Infrastructure -s src/CadeLabs.Api -o /tmp/p5.sql
```
A ordem certa: aplicar primeiro a migração da P3 (`20261212014949_…`), se ainda não estiver aplicada.

### 7.2 Por confirmar com o INAMET e a NOSSA
- **Lista real de estações** com coordenadas: carregar com `docs/estacoes-template.csv` → `POST /api/v1/estacoes/importar`. As estações [DEMO] ficam (não se apagam dados), mas as reais, mais perto, passam a ganhar na escolha.
- **Janelas da época chuvosa das 7 regiões** (`CatalogoRegioes`, versão "INAMET-2025-7R (a confirmar)") e a **ligação província → região**. Hoje uma província tem uma só região, mas há províncias divididas entre duas (por exemplo, o Cuanza Sul). A região da apólice já é a da fonte de chuva; falta ter a região por estação/célula em vez de por província.
- **Calendários oficiais por cultura e região** e os parâmetros dos 6 produtos [DEMO]: são exemplos.
- **Coordenadas das capitais** (`CatalogoProvincias`): aproximadas, só servem para lavras sem GPS e para as estações de exemplo.
- **Raio de 30 km**: valor de exemplo, configurável por produto.
- **Ingestão real do CHIRPS**: as células têm `Fonte = Simulada`; os mm entram pela consola ou por `POST /eventos/inamet/chuva` com `fonteTipo: "CHIRPS_GRADE"`.
- **SPI**: precisa da série histórica (≥ 30 anos) de cada estação/célula.

### 7.3 Front (o que não foi feito)
- Editar uma parcela existente (área, culturas) pelo front: o back tem `PUT /parcelas/{id}` e `PUT /parcelas/{id}/culturas`, o front ainda não.
- Mapa das fontes de chuva e escolha de ponto no mapa.
- A tabela da carteira (`nossa/Carteira.tsx`) mostra as fases CDD como mm ("x de 10 mm"); o resto (Quanto choveu, Eventos e decisões, Simular, Contratar) já fala em dias.
- O editor de parâmetros da NOSSA não deixa escolher o índice nem a região; usa-se a API (receita em PARAMETROS.md).
- No mock, a fonte de chuva é sempre uma estação (não simula a grelha CHIRPS).






# Pendentes

- P1e, medições no Postgres 16 local (docker; 4 threads, 7 GB RAM), 200 mil linhas diárias (33,5 MB):
  - importação 32–37 s (orçamento 20 s, por cumprir; leitura+COPY ~10 s, INSERT ~23 s);
  - reimportação idempotente 9,8 s;
  - pêntadas 15–19 s e climatologia ~2 s;
  - janela de 30 dias por HTTP: mediana 15,8 ms e p95 42 ms (orçamento 100 ms, cumprido);
  - mapa com 16 estações: mediana 21,8 ms sem cache e 1,7 ms com cache.
  - TODO(P1e): testes ignorados `Importar200MilLinhas_EmMenosDe20Segundos` e `WorkerParadoAMeioDaImportacao_RetomaNoArranqueSeguinte_SemDuplicar`. A retoma passa o tempo limite de 30 s na verificação de conflitos (o join escolhe juntar só por VersaoId); a correcção candidata é `CROSS JOIN LATERAL … LIMIT 1` no índice único.
- TODO(P1f), importação de pacotes da NOSSA (feature/importacao-lote-nossa), fora do mínimo:
  - endpoints `GET /api/v1/estacoes?provincia&estado`, `GET /api/v1/estacoes/{id}/serie`, `GET /api/v1/estacoes/{id}/qualidade` e `PUT /api/v1/estacoes/{id}/estado` (validar, suspender, fundir com motivo); hoje há `GET/PUT /api/v1/locais` (P1d) e o relatório de cada lote;
  - observações com qualidade Suspeito (zeros suspeitos) ainda entram nas pêntadas e na climatologia (`ObservacaoLeve` sem qualidade); falta a decisão registada para as reintegrar;
  - província da pasta verificada só pela distância à capital (≤ 300 km, `Pacotes:DistanciaMaximaCapitalKm`); faltam os polígonos das províncias;
  - possíveis duplicados comparados só dentro do pacote; falta comparar com estações de pacotes anteriores;
  - `docs/datasets-nossa.md` (resultado do pacote real e perguntas à NOSSA) fica para o P12.
- TODO(P13), segurança e perfis (feature/seguranca-perfis), fora do mínimo:
  - TODO(P13a): âmbito do Cliente nos endpoints por id de casos, mensagens, notificações e cotações (hoje: listagens com `agricultorId` pelo filtro global, `GET /apolices/{id}` e `/explicacao`); fazendas e parcelas ficam só para Gestor/Operador até lá;
  - TODO(P13b): adaptador dos serviços de autenticação da organização (`IAutenticacaoProvider`), por configuração; credenciais de sistema para as entradas INAMET/GGPEN (hoje `PodeCarregarDados`);
  - TODO(P13c): endpoints de missões do Inspector (`PodeVerMissoes` existe, sem endpoints; o Inspector recebe 403 em tudo);
  - TODO(P13d): dois arranques em simultâneo sem chave configurada podem gerar duas chaves (o índice único recusa a segunda; falta reler);
  - TODO(P13e): `UseForwardedHeaders` com os proxies do Render (esquema e IP reais para HTTPS e limitação por IP);
  - TODO(P13f): telefone e documento (Nif) mascarados nas respostas e nos logs;
  - TODO(P13g): `tools/verificar_segredos` (procura segredos no código e no histórico git);
  - `docs/seguranca.md` (matriz de acessos por endpoint e rotação de segredos) fica para o P12.
- TODO(P13b), autenticação completa (feature/autenticacao-completa); feitos os blocos 1 a 4 (contas, sessões, abuso, autorização por objecto); P13a e P13e fechados:
  - bloco 5 por fazer: cabeçalhos X-Content-Type-Options, Referrer-Policy e frame-ancestors; Cache-Control no-store em /auth e nas respostas com dados pessoais; CORS só com os domínios do front (localhost só em desenvolvimento); telefone e documento mascarados (últimos 3 caracteres) para todos menos o próprio Cliente e o Operador (P13f); logs sem email completo nem tokens;
  - bloco 6 por fazer: auditoria de segurança (entrada ok e falhada, bloqueio, refresh reutilizado, criação e estado de utilizadores, palavra-passe) com utilizador, IP, user-agent e CorrelationId, e `GET /api/v1/auditoria/seguranca?tipo&utilizador` só para o Gestor; hoje estes eventos vão para a auditoria geral sem IP nem user-agent (`IContextoPedido` já os dá);
  - a matriz de políticas não mudou: os endpoints de utilizadores e a rotação de chave usam `PodeConfigurar` (só Gestor); falta decidir se querem uma política própria (`PodeGerirUtilizadores`);
  - contadores de tentativas e limites por conta em memória do processo (não partilhados entre instâncias); as chaves rodadas só chegam às outras instâncias ao reiniciar;
  - duas renovações em simultâneo com o mesmo refresh são tratadas como reutilização (a família é revogada); falta uma janela de tolerância se o front o fizer;
  - o registo liga um agricultor existente com email e NIF iguais, sem confirmar o email;
  - o 429 da limitação de pedidos pública diz "uploads" no texto (mensagem partilhada com a política de uploads);
  - ainda por fazer: adaptador da organização atrás de `IAutenticacaoProvider` (P13b anterior); recuperação de palavra-passe por email; segundo factor; missões do Inspector (P13c); `tools/verificar_segredos` (P13g); `docs/seguranca.md` (P12).
