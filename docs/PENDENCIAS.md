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
  - Feito na noite (T8): `GET /api/v1/estacoes/nossa?provincia&estado`, `GET /estacoes/{id}/serie`, `GET /estacoes/{id}/qualidade`, `PUT /estacoes/{id}/estado` (só Gestor; validar, suspender, fundir com motivo); as observações Suspeito já não entram nas pêntadas (nem na normal). TODO(P1f): decisão registada para reintegrar Suspeitos;
  - província da pasta verificada só pela distância à capital (≤ 300 km, `Pacotes:DistanciaMaximaCapitalKm`); faltam os polígonos das províncias;
  - possíveis duplicados comparados só dentro do pacote; falta comparar com estações de pacotes anteriores;
  - Feito no fecho (T8): `docs/datasets-nossa.md` com o formato verificado, o resultado do pacote real e as perguntas à NOSSA.
- TODO(P3a), parâmetros justificados (feature/parametros-justificados), fora do mínimo:
  - Feito na noite (T1): `RegistarUsoAsync` ligado à publicação do produto, apólice e evento; simulação/cotação só mostram `avisos` (não gravam). Feito no fecho (T7): `PARAMETRO_ILUSTRATIVO` no painel (`GET /ecras/painel-gestor`). Desde feature/fluxo-real o prémio usa os níveis quando a versão publicada os tem ligados; desde o fecho (T5) o semeador publica uma versão nova dos produtos de seca do seed com os níveis ligados; os de excesso continuam com a taxa.
  - TODO(P3a): margens de erro por fonte e região (escopo Regiao) quando houver backtest; o seed só tem o valor global.
  - TODO(P12): `docs/justificacao-parametros.md` gerado a partir da base (tabela por parâmetro e perguntas pendentes de `GET /api/v1/parametros/pendentes`).
  - Migração `20261215233659_ParametrosJustificados` (5 colunas em `parametros_actuariais`, tabelas `parametros_actuariais_versoes` e `ligacoes_parametro`; só aditiva): gerada, **não** aplicada à BD partilhada.
- TODO(P13), segurança e perfis: fechados P13a, P13b (blocos 1 a 6), P13d, P13e, P13f e P13g (feature/autenticacao-pendentes). O resumo está em `docs/seguranca.md`. Falta só o que depende de terceiros ou de uma decisão:
  - TODO(P13b): adaptador dos serviços de autenticação da NOSSA atrás de `IAutenticacaoProvider`. Espera pela especificação (OIDC, SAML ou outro).
  - TODO(P13b): recuperação de palavra-passe e confirmação de email, incluindo antes de ligar o registo a um agricultor que já existe com o mesmo email e NIF. Falta escolher o serviço de envio de email.
  - TODO(P13b): segundo factor (TOTP ou SMS). Decisão da NOSSA.
  - TODO(P13b): credenciais de sistema para as entradas INAMET/GGPEN (hoje `PodeCarregarDados`), se esses sistemas passarem a chamar a API directamente.
  - TODO(P13b): contadores de tentativas e limites por conta guardados em memória do processo. Com mais de uma instância no Render, passar para uma tabela ou para Redis. Os bloqueios de contas com email registado já estão na BD, e as chaves rodadas chegam às outras instâncias em `Autenticacao:SegundosRecargaChaves`.
  - TODO(P13c): endpoints de missões do Inspector (`PodeVerMissoes` existe, mas sem endpoints; o Inspector recebe 403 em tudo). Precisa de `Missao`, `RelatorioMissao` e da migração `AdicionarMissoes`.
  - Migração `20261215182650_AuditoriaSeguranca` (tabela `eventos_seguranca`, só aditiva): gerada e aplicada num Postgres 16 descartável, **não** aplicada à BD partilhada. A API aplica-a sozinha no deploy do Render (`ApplyMigrationsOnStartup`).
  - `Autenticacao:SegundosToleranciaRenovacao` fica a 0 (qualquer refresh reutilizado revoga a família). Se o front vier a renovar em vários separadores, pôr 10 a 30 segundos.

- Noite 2026-12-16 (feature/noite-fluxo), decisões tomadas sem ninguém a acompanhar (ver docs/NOITE.md):
  - D1 (T1): sem `motivosParametros` no pedido, publicar um produto usa o motivo da publicação como motivo de cada parâmetro Ilustrativo/Provisório (não bloqueia o front). TODO(P3): o front enviar motivo por parâmetro.
  - D2 (T1): os parâmetros que faltam na base não bloqueiam os fluxos antigos (que ainda não os lêem); só o cálculo que lê um parâmetro dá `PARAMETRO_EM_FALTA`.
  - D3 (T1): a cotação/simulação não grava ligações (não tem entidade); grava a proposta (T3) e a apólice.
  - Migração `20261216000354_NoiteSnapshotRegras` (coluna `apolices.SnapshotRegrasJson`, aditiva): gerada, **não** aplicada.
  - D4–D7 (T3), D8–D10 (T4), D11–D12 (T6), D13 (T8): ver docs/NOITE.md.
  - D13 (T8): `GET /estacoes` já lista as estações das apólices (`EstacaoMeteorologica`); as estações dos pacotes da NOSSA (`LocalObservacao` tipo Estação) ficam em `GET /estacoes/nossa`, e `serie`, `qualidade` e `estado` recebem o id do local. TODO(P1f): juntar os dois modelos de estação.
  - Migrações geradas, **não** aplicadas: `20261216001114_NoiteSubscricao`, `20261216001633_NoiteSinistro`, `20261216002421_NoiteOrdemPagamento`, `20261216002806_NoiteEstadoEstacoes` (todas aditivas).

- Fluxo real (feature/fluxo-real):
  - TODO(P3): o prémio por níveis não acrescenta imposto (`imposto` = 0); confirmar com a NOSSA se o imposto já está no `CARREGAMENTO_TOTAL_PCT` ou vai por cima.
  - TODO(P3): os produtos do seed não têm os níveis ligados (só as versões publicadas pela API têm), por isso continuam a cotar com a taxa. Para a demonstração usar o prémio por níveis, publicar uma versão do produto de milho.
  - TODO(P6): o leitor de pêntadas liga a estação da apólice ao local de observação pelo código (células) ou pelas coordenadas (estações, ±0,0005°). TODO(P1f): juntar os dois modelos de estação acaba com esta ligação.
  - TODO(P6): consenso `Divergente` não é calculado pela janela; a divergência vem da diferença entre a soma da fonte de confirmação e a da decisora (`FONTES_TOLERANCIA_MM`), como antes.
  - TODO(P3): a escolha por cultura (`GetActiveByCultura…`) só devolve produtos de seca; publicar uma versão regional de um produto de excesso não verifica se já há outra activa nessa região.
  - Migração `…_FluxoReal` (colunas `produtos_seguro.Risco`, `produtos_seguro.Campanha`, `eventos_sinistro.OrigemDados`, com valores por omissão; aditiva): gerada, **não** aplicada.
- Cobertura por zona (feature/cobertura-zonas):
  - TODO(P1g): municípios, `RecursoDados`, lacunas e o painel de recursos; polígonos da Lei 14/24 para Cuando, Cubango, Icolo e Bengo e Moxico Leste (hoje só o centroide).
  - TODO(P11b): nenhuma província chega a Calibrada (não há calibração nem margem de erro Homologadas).
  - TODO(P3): cobertura mínima por produto (hoje o parâmetro global `COBERTURA_MINIMA_PRODUTO`).
  - Por confirmar com a NOSSA: os mínimos `COBERTURA_*` (Provisórios: 10 anos, 80 %, 50 km, 5 % de suspeitos, EstacaoParcial).
  - `Backend/dados/FONTES.md` não existe: a atribuição dos limites veio do campo `atribuicao` do `.geojson`.
  - Migração `…_CoberturaZonas` (tabela `zonas_geograficas`; aditiva): gerada, **não** aplicada.


## Fecho do backend (2026-12-16, feature/cobertura-zonas)

Resumo completo em `docs/FECHO.md`. O que fica pendente:

- **A confirmar com a NOSSA:**
  - se o Cliente pode emitir a apólice ele próprio (D3, `PodeEmitirApolice`);
  - as probabilidades dos níveis (8/3/1 %, ilustrativas) e o imposto (`IMPOSTO_POR_DEFINIR`);
  - vender com só grelha (`COBERTURA_ACEITA_SO_GRELHA`, hoje 0);
  - as perguntas sobre os dados em `docs/datasets-nossa.md`.
- TODO(P11b): endpoint de calibração por fonte e região. `recursosEmFalta` em `EstacaoParcial` aponta hoje para `PUT /fontes/{id}/margens`.
- TODO(fecho): missões com fotografias (hoje só texto e um ponto GPS); notificação ao Inspector quando recebe uma missão.
- TODO(fecho): `GET /ecras/*` não têm ETag; o front pode pedir de novo ao voltar ao ecrã.
- Migração `MissoesInspector` (tabela `missoes`, só aditiva): gerada, **não** aplicada à BD partilhada.

## Fecho dos dados (2026-12-17): o que ficou por fazer

1. **Migração `FechoDadosQualidade`** gerada e só aditiva; aplica-se no arranque da API. Testar antes numa base local (`docs/FECHO-DADOS.md`).
2. **Importar 200 mil linhas em menos de 20 s:** não cumprido (31,7–48,6 s). Pede tornar parciais ou retirar índices (não aditivo). Ver `docs/desempenho.md`.
3. **NASA POWER e Copernicus CDS:** a fonte NASA_POWER está semeada inactiva; não há adaptador. O CDS tem só a interface `IClienteCopernicusCds` (precisa de conta e chave, que seriam opcionais).
4. **Índices de desempenho dos endpoints novos:** `/qualidade/resumo` e `/dados/estado` não foram medidos com 200 mil linhas.
5. **A confirmar com a NOSSA:** limites e percentagens dos níveis, carregamento, `FONTES_TOLERANCIA_MM`, `MARGEM_ERRO_FONTE_MM`, `CALIBRACAO_PENTADA_SECA_MM` (Ilustrativos); as 5 perguntas de `docs/datasets-nossa.md`; licença do Open-Meteo/ERA5 para uso comercial.

