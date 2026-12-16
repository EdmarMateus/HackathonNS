# Noite — feature/noite-fluxo

## Resumo (fim da noite, 2026-12-16)

**Feito:** T1 (registo das versões dos parâmetros + avisos PARAMETRO_ILUSTRATIVO + SnapshotRegras), T2 (janela, níveis, climatologia, prémio por níveis 18 200 AOA, versão publicada imutável), T3 (P4: propostas → aceitar → pagamento → emitir NS-AAAA-NNNNNN), T4 (P6: eventos de sinistro idempotentes, revisão, decisão do Operador, recálculo), T5 (P3b: explicação em cadeia + `tools/verificar_calculo.py`), T6 (monitorização + cenários seca/excesso/divergência no fluxo novo), T7 (ordem e confirmação do pagamento da indemnização, notificações sem montantes na pré-visualização, auditoria antes → depois), T8 (estações NOSSA: lista, série, qualidade, estado; Suspeito fora das pêntadas).

**Parcial (TODO registados):** T2/T3 — o prémio da proposta ainda é o do `ProdutoSeguro` (o `PremioNiveisCalculator` existe e está testado, mas o produto ainda não tem os níveis como colunas). T4/T6 — `POST /eventos/gerar` recebe a chuva e a normal; falta lê-las das pêntadas, da climatologia e do consenso. T5 — sem explicação para a simulação sem proposta. TODO(P1g): elegibilidade por zona. TODO(P3): avisos no painel.

**Por fazer (fora do âmbito pedido):** P1g completo, P11, P11b, P13c, P15, P16, P17.

**Decisões tomadas sem perguntar:** D1–D13 (em docs/PENDENCIAS.md e nas secções abaixo). A mais visível: `GET /eventos` e `GET /estacoes` mantêm o significado antigo; os sinistros estão em `GET /eventos/sinistros` e as estações NOSSA em `GET /estacoes/nossa`. Também `docs/API.md`: **acrescentei** uma secção no fim, só com os endpoints novos ou alterados, em vez de reescrever o ficheiro (apagar 1 600 linhas de documentação não era seguro).

**Estado final:** `dotnet build` 0 erros, 1 aviso (MSB3277, conflito de versões do EF no projecto de testes; já existia, não mexi em pacotes). `dotnet test` (.NET 8 em /usr/lib/dotnet): **571 aprovados, 0 falhados, 7 ignorados (578)**. Python: `python3 -m unittest tools/test_verificar_calculo.py`: 3 OK. A primeira suite completa teve 2 falhas (`EnumsEndpointTests`: os enums novos não estavam em `/enums`), que corrigi antes da segunda execução (secção "Fecho").

**Migrações geradas, nenhuma aplicada** (por ordem): `20261216000354_NoiteSnapshotRegras`, `20261216001114_NoiteSubscricao`, `20261216001633_NoiteSinistro`, `20261216002421_NoiteOrdemPagamento`, `20261216002806_NoiteEstadoEstacoes`. Todas aditivas. Para aplicar localmente (não na Render): `cd Backend && DOTNET_ROLL_FORWARD=Major dotnet ef database update -p src/CadeLabs.Infrastructure -s src/CadeLabs.Api`.

**Commits:** um por tarefa, pela ordem das secções. Alguns ficheiros (AppDbContext, AppDbContextModelSnapshot, DependencyInjection, AccoesAuditoria, EventosController, EventoSinistroService) foram alterados por várias tarefas: o `git add` da primeira tarefa que os lista leva já as alterações das seguintes. Se quiser commits exactos por tarefa, use `git add -p` nesses ficheiros.

## P3a

Estado à partida: `git status` limpo; o P3a já estava no commit `8425aa7` (nada pendente para levar).
A branch `feature/noite-fluxo` foi criada com `git switch -c` a partir de `feature/parametros-justificados`.

Ficheiros do P3a (commit 8425aa7):
- Backend/src/CadeLabs.Api/Controllers/EnumsController.cs, ParametrosController.cs
- Backend/src/CadeLabs.Application/Auditoria/AccoesAuditoria.cs
- Backend/src/CadeLabs.Application/DTOs/Request/OnboardingRequests.cs, DTOs/Response/OnboardingResponses.cs
- Backend/src/CadeLabs.Application/Interfaces/IParametroActuarialService.cs
- Backend/src/CadeLabs.Application/Parametros/CodigosParametros.cs, CsvParametros.cs, RegrasParametro.cs
- Backend/src/CadeLabs.Application/Services/ParametroActuarialService.cs
- Backend/src/CadeLabs.Domain/Entities/LigacaoParametro.cs, ParametroActuarial.cs, ParametroActuarialVersao.cs
- Backend/src/CadeLabs.Domain/Enums/ParametrosJustificados.cs
- Backend/src/CadeLabs.Domain/Interfaces/IParametroActuarialRepository.cs
- Backend/src/CadeLabs.Infrastructure/Persistence/AppDbContext.cs, Configurations/ParametroActuarialConfiguration.cs
- Backend/src/CadeLabs.Infrastructure/Persistence/Migrations/20261215233659_ParametrosJustificados(.Designer).cs, AppDbContextModelSnapshot.cs
- Backend/src/CadeLabs.Infrastructure/Persistence/Repositories/OnboardingRepositories.cs
- Backend/src/CadeLabs.Infrastructure/Persistence/Seed/ParametrosActuariaisSeed.cs
- Backend/tests/CadeLabs.Tests/FontesObservacoesFalsos.cs, OnboardingEndpointTests.cs, ParametroActuarialServiceTests.cs, ParametrosJustificadosTests.cs
- docs/PENDENCIAS.md

Build de partida: verde (.NET 8 em /usr/lib/dotnet; não uso DOTNET_ROLL_FORWARD=Major porque dá 500 falsos no runtime 10).

## T1 — uso dos parâmetros e avisos PARAMETRO_ILUSTRATIVO — feita

Já existia: `RegistarUsoAsync`/`LigacaoParametro` (P3a), sem chamadores; produto/cotação/apólice/evento calculam com `ProdutoSeguro`.
Feito: publicar produto, criar apólice e processar evento registam as versões; cotação devolve `avisos` sem gravar; `Apolice.SnapshotRegrasJson` guarda produto+versões; `avisos` em ProdutoResponse, CotacaoResponse, ApoliceResponse, IngestaoResponse. Dependências novas opcionais no fim dos construtores (os testes antigos não mudam). Decisões D1–D3 em docs/PENDENCIAS.md.
Testes: NoiteUsoParametrosTests (2) + VersionamentoProduto, CotacaoP5, ParametrosJustificados: 31/31.

```
cd Backend
git add src/CadeLabs.Application/DTOs/Request/ParametrosProdutoRequest.cs src/CadeLabs.Application/DTOs/Response/{ApoliceResponse,CotacaoResponse,IngestaoResponse,ProdutoResponse}.cs src/CadeLabs.Application/Interfaces/IParametroActuarialService.cs src/CadeLabs.Application/Mappers/ApoliceMapper.cs src/CadeLabs.Application/Parametros/{CodigosParametros,SnapshotRegras}.cs src/CadeLabs.Application/Services/{ApoliceService,CotacaoService,EventoProcessor,ParametroActuarialService,ProdutoService}.cs src/CadeLabs.Domain/Entities/Apolice.cs src/CadeLabs.Infrastructure/Persistence/Configurations/ApoliceConfiguration.cs src/CadeLabs.Infrastructure/Persistence/Migrations/AppDbContextModelSnapshot.cs src/CadeLabs.Infrastructure/Persistence/Migrations/20261216000354_NoiteSnapshotRegras*.cs tests/CadeLabs.Tests/NoiteUsoParametrosTests.cs ../docs/PENDENCIAS.md ../docs/NOITE.md && git commit -m 'feat(parametros): T1 — regista versões usadas no produto, apólice e evento; avisos PARAMETRO_ILUSTRATIVO; SnapshotRegras na apólice'
```
Migração (não corrida): `DOTNET_ROLL_FORWARD=Major dotnet ef database update -p src/CadeLabs.Infrastructure -s src/CadeLabs.Api`

## T2 — lacunas do P3 (janela, níveis, climatologia, versão imutável) — feita (núcleo puro)

Já existia: fases com gatilho/saída em `ProdutoSeguro`, `ClimatologiaPentada`, `PremioCalculator` (taxa fixa), versões de produto por cópia.
Feito: `Domain/Regras/RegrasNiveis.cs` (JanelaObservacao múltipla de 5 dias, NivelSeveridade ordenados sem sobreposição + nível atingido, ClimatologiaJanela, RegrasVersaoProduto); `PremioNiveisCalculator` (prémio por níveis a partir de NIVEL_n_* e CARREGAMENTO_TOTAL_PCT); guarda em `AppDbContext.SaveChangesAsync`: numa versão gravada só mudam Activo/ProdutoRaizId, as fases nunca (VERSAO_PUBLICADA_IMUTAVEL). Aceitação 200 000 / 180 mm / 70-55-40 % / 25-50-100 % / 8-5-2 % / 40 % = 18 200 AOA verificada.
Parcial: TODO(P3) — os níveis e a janela ainda não são colunas do produto (o produto continua com fases); a proposta (T3) usa o prémio por níveis a partir dos parâmetros. Sem migração.
Testes: NoiteNiveisTests (16) + VersionamentoProduto: 20/20.

```
cd Backend
git add src/CadeLabs.Domain/Regras/RegrasNiveis.cs src/CadeLabs.Application/Calculators/PremioNiveisCalculator.cs src/CadeLabs.Infrastructure/Persistence/AppDbContext.cs tests/CadeLabs.Tests/NoiteNiveisTests.cs ../docs/NOITE.md && git commit -m 'feat(produto): T2 — janela múltipla de 5 dias, níveis de severidade, climatologia da janela, prémio por níveis e versão publicada imutável'
```

## T3 — P4 subscrição — feita

Já existia: `POST /apolices` (cria em AguardaPagamento) + `/apolices/{id}/pagamento-simulado` (activa); `GET /apolices` e `/apolices/{id}` (mantidos, sem alias novo).
Feito: `Proposta`, `AceitacaoCondicoes`, `PagamentoPremio` (+ enums `EstadoProposta`, `EstadoPagamentoPremio`), `Apolice.PropostaId` (único), `IPropostaRepository`, `PropostaService`, `PropostasController` (POST /propostas, GET /propostas[/{id}], POST /{id}/aceitar, /{id}/pagamento, /{id}/emitir) e `PagamentosPremioController` (POST /pagamentos-premio/{id}/simular-confirmacao, 404 fora de Development/Staging/Testing). `ConflitoException` → 409 com código. Número NS-AAAA-NNNNNN sequencial. Cada mudança de estado na auditoria ("Estado: antes → depois").
Decisões: D4 — sobreposição verificada por parcela + campanha + **cultura** (não partir o consórcio); D5 — o prémio da proposta é o da cotação actual (`ProdutoSeguro`); TODO(P3) passar a `PremioNiveisCalculator`; D6 — proposta expirada fica Expirada e pede-se nova proposta (`COTACAO_EXPIRADA`); emitir depois de pago não volta a verificar a validade; D7 — `simular-confirmacao` também em Testing (para os testes de API). TODO(P1g): elegibilidade por zona.
Testes: NoiteSubscricaoTests 5/5 (emitir sem pagamento falha, pagamento duplicado não duplica, expirada volta à revisão, limites/sobreposição, fluxo completo com NS-2026-000123).

```
cd Backend
git add src/CadeLabs.Domain/Entities/{Proposta,Apolice}.cs src/CadeLabs.Domain/Enums/Subscricao.cs src/CadeLabs.Domain/Interfaces/IPropostaRepository.cs src/CadeLabs.Domain/Exceptions/DominioExcecao.cs src/CadeLabs.Api/Middlewares/ErrorHandlingMiddleware.cs src/CadeLabs.Api/Controllers/PropostasController.cs src/CadeLabs.Application/DTOs/Request/PropostaRequests.cs src/CadeLabs.Application/DTOs/Response/PropostaResponses.cs src/CadeLabs.Application/Interfaces/IPropostaService.cs src/CadeLabs.Application/Services/PropostaService.cs src/CadeLabs.Application/Auditoria/AccoesAuditoria.cs src/CadeLabs.Application/DependencyInjection.cs src/CadeLabs.Infrastructure/DependencyInjection.cs src/CadeLabs.Infrastructure/Persistence/AppDbContext.cs src/CadeLabs.Infrastructure/Persistence/Configurations/{ApoliceConfiguration,PropostaConfiguration}.cs src/CadeLabs.Infrastructure/Persistence/Repositories/PropostaRepository.cs src/CadeLabs.Infrastructure/Persistence/Migrations/20261216001114_NoiteSubscricao*.cs src/CadeLabs.Infrastructure/Persistence/Migrations/AppDbContextModelSnapshot.cs tests/CadeLabs.Tests/NoiteSubscricaoTests.cs ../docs/NOITE.md && git commit -m 'feat(subscricao): T3/P4 — propostas, aceitação de condições, pagamento do prémio simulado e emissão NS-AAAA-NNNNNN'
```
(AppDbContext.cs e ApoliceConfiguration.cs também têm alterações da T1/T2: se fizer os commits por ordem, já entram nesses.)
Migração (não corrida): `DOTNET_ROLL_FORWARD=Major dotnet ef database update -p src/CadeLabs.Infrastructure -s src/CadeLabs.Api`

## T4 — P6 sinistro e indemnização — feita

Já existia: `AvaliacaoFase` + `Indemnizacao` (fases gatilho/saída, autorização por `LimiteAutorizacaoAutomatica` do produto), `EventoRecebido` (dados INAMET/GGPEN) e `GET /eventos` (lista os dados recebidos).
Feito: `EventoSinistro` (ChaveIdempotencia única = apólice + janela + versão da regra; estados Avaliacao|Confirmado|EmRevisao|Aprovado|Rejeitado|Pago|Suspenso; entradas, passos e motivos guardados), `DecisaoOperador`, `SinistroCalculator` (puro), `EventoSinistroService`, endpoints em `EventosController`: POST /eventos/gerar, GET /eventos/sinistros, GET /eventos/{id}, GET /eventos/{id}/recalculo, POST /eventos/{id}/decisao (PodeDecidir = Operador, motivo ≥ 5), POST /eventos/{id}/pagamento-simulado.
Decisões: D8 — `GET /eventos` continua a listar os dados recebidos (o front usa-o); a lista de sinistros é `GET /eventos/sinistros`. D9 — Divergente/Preliminar/Limítrofe/capital esgotado → EmRevisao; Confirmado e acima de APROVACAO_AUTOMATICA_LIMIAR_AOA → fica Confirmado à espera do Operador; sem nível → Rejeitado (ou EmRevisao se limítrofe). D10 — os níveis vêm da fotografia da apólice (SnapshotRegras); a margem, a tolerância e o limiar vêm dos parâmetros em vigor (PARAMETRO_EM_FALTA se faltarem). TODO(P6): o pedido traz a chuva e a normal; falta lê-las das pêntadas/ClimatologiaPentada e do ConsensoService.
Testes: NoiteSinistroTests 8/8 (idempotência, capital esgotado, divergência + decisão, aprovação automática vs Confirmado acima do limiar, suspenso sem pagamento, limítrofe, 200 000 × nível 2 = 100 000).

```
cd Backend
git add src/CadeLabs.Domain/Entities/EventoSinistro.cs src/CadeLabs.Domain/Enums/Subscricao.cs src/CadeLabs.Domain/Interfaces/IEventoSinistroRepository.cs src/CadeLabs.Application/Calculators/SinistroCalculator.cs src/CadeLabs.Application/DTOs/Request/EventoSinistroRequests.cs src/CadeLabs.Application/DTOs/Response/EventoSinistroResponses.cs src/CadeLabs.Application/Interfaces/IEventoSinistroService.cs src/CadeLabs.Application/Services/EventoSinistroService.cs src/CadeLabs.Application/Auditoria/AccoesAuditoria.cs src/CadeLabs.Application/DependencyInjection.cs src/CadeLabs.Api/Controllers/EventosController.cs src/CadeLabs.Infrastructure/DependencyInjection.cs src/CadeLabs.Infrastructure/Persistence/AppDbContext.cs src/CadeLabs.Infrastructure/Persistence/Configurations/EventoSinistroConfiguration.cs src/CadeLabs.Infrastructure/Persistence/Repositories/EventoSinistroRepository.cs src/CadeLabs.Infrastructure/Persistence/Migrations/20261216001633_NoiteSinistro*.cs src/CadeLabs.Infrastructure/Persistence/Migrations/AppDbContextModelSnapshot.cs tests/CadeLabs.Tests/NoiteSinistroTests.cs ../docs/NOITE.md && git commit -m 'feat(sinistro): T4/P6 — eventos de sinistro idempotentes, cálculo com entradas guardadas, revisão, decisão do Operador e recálculo'
```
Migração (não corrida): `DOTNET_ROLL_FORWARD=Major dotnet ef database update -p src/CadeLabs.Infrastructure -s src/CadeLabs.Api`

## T5 — P3b explicação — feita

Já existia: `IExplicacaoService.GetAsync(apoliceId)` e `GET /apolices/{id}/explicacao` (prémio, fases, decisão, linha do tempo): mantidos.
Feito: `IExplicacaoService.ExplicarAsync(tipo, id)` + `GET /api/v1/explicacao?tipo=proposta|cotacao|simulacao|apolice|evento&id=…&formato=json|texto`; `ExplicacaoCadeia` (puro) por esta ordem: medido (fonte, versão, data) → regra → parâmetros usados (código, versão, estado, valor) → resultado decimal → ±10 mm → margem de erro e Limítrofe → risco de base; `tools/verificar_calculo.py` (Decimal, ROUND_HALF_UP, compara ao cêntimo, sai 1 se diferente) + `tools/test_verificar_calculo.py`.
Parcial: TODO(P3b) — a simulação sem proposta (`POST /cotacoes`) não tem id, por isso a explicação da cotação é a da proposta; ±10 mm só no evento (o prémio não depende da chuva medida).
Testes: NoiteExplicacaoTests 4/4 (1000 recálculos iguais; na seca menos chuva nunca paga menos, de 0 a 250 mm; nunca passa o capital nem o restante, 2000 casos; ordem das 7 linhas). Python: 3/3 (`python3 -m unittest tools/test_verificar_calculo.py`).

```
cd Backend
git add src/CadeLabs.Application/DTOs/Response/ExplicacaoCadeiaResponse.cs src/CadeLabs.Application/Calculators/ExplicacaoCadeia.cs src/CadeLabs.Application/Interfaces/IExplicacaoService.cs src/CadeLabs.Application/Services/ExplicacaoService.cs src/CadeLabs.Api/Controllers/ExplicacaoController.cs tests/CadeLabs.Tests/NoiteExplicacaoTests.cs ../tools/verificar_calculo.py ../tools/test_verificar_calculo.py ../docs/NOITE.md && git commit -m 'feat(explicacao): T5/P3b — explicação em cadeia (medido, regra, parâmetros, resultado, ±10 mm, margem, risco de base) e verificador em Python'
```

## T6 — P5 lacunas: monitorização e cenários — feita

Já existia: cenários A/B/B2/C (`POST /demo/cenarios/{c}`, fluxo antigo de fases), carteira demo, painel e indicadores.
Feito: `GET /eventos/monitorizacao` (janelas das apólices activas: PorAbrir/Aberta/Fechada, dias para fechar, se já têm evento; eventos pendentes por estado); `POST /demo/fluxo/{Seca|ExcessoChuva|Divergencia}` (`DemoFluxoService`: agricultor [DEMO] → proposta → aceitar → pagamento → confirmação simulada → emitir → evento; Seca é paga, ExcessoChuva fica Rejeitado, Divergencia fica EmRevisao); `DemoRepository` passa a apagar propostas, aceitações, pagamentos, eventos de sinistro e decisões dos agricultores [DEMO].
Decisões: D11 — o cenário usa a janela dos 25 dias até ontem e chuva/normal do roteiro (normal 180 mm), não pêntadas reais; TODO(P6) ligar às pêntadas. D12 — o produto só cobre seca: o excesso de chuva mostra-se como Rejeitado (TODO(P6): produto de excesso de chuva).
Testes: NoiteFluxoEndpointTests 1/1 (API completa: 3 cenários, monitorização, 403 para o Gestor na decisão, decisão do Operador, recálculo igual, explicação em texto, 409 ao emitir outra vez).

```
cd Backend
git add src/CadeLabs.Application/Demo/DemoFluxoService.cs src/CadeLabs.Application/DTOs/Response/MonitorizacaoResponses.cs src/CadeLabs.Application/Interfaces/IEventoSinistroService.cs src/CadeLabs.Application/Services/EventoSinistroService.cs src/CadeLabs.Application/DependencyInjection.cs src/CadeLabs.Api/Controllers/{DemoController,EventosController}.cs src/CadeLabs.Infrastructure/Persistence/Repositories/DemoRepository.cs tests/CadeLabs.Tests/NoiteFluxoEndpointTests.cs ../docs/NOITE.md && git commit -m 'feat(demo): T6/P5 — monitorização das janelas e eventos pendentes; cenários seca, excesso de chuva e divergência no fluxo novo'
```

## T7 — P7 lacunas: pagamento, notificações e auditoria — feita

Já existia: `Indemnizacao` com `confirmar-pagamento-simulado` (fluxo antigo), `INotificacaoService` (deduplicação por tipo+título), `IAuditoriaService` (quem e quando).
Feito: pagamento da indemnização do evento em dois passos — `POST /eventos/{id}/pagamento-simulado` (ordem, fica Aprovado, "ainda não recebido") e `POST /eventos/{id}/pagamento-simulado/confirmar` (Pago; só Development/Staging/Testing; repetir não muda nada); `EventoSinistro.OrdemPagamentoEm`; notificações apólice emitida (emissão da proposta), evento confirmado (Aprovado automático ou do Operador) e pagamento recebido (só depois da confirmação); `NotificacaoResponse.PreVisualizacao` (título + 1.ª frase, montantes trocados por "(valor na app)", ≤ 120 caracteres); auditoria "Estado: antes → depois" em proposta, pagamento do prémio, apólice, evento, decisão, ordem e pagamento (quem e quando vêm do `IAuditoriaService`).
Testes: NoiteSinistroTests 9/9 (ordem ≠ recebido; confirmação idempotente; suspenso sem ordem; pré-visualização sem montantes) + NoiteFluxoEndpointTests 1/1.

```
cd Backend
git add src/CadeLabs.Domain/Entities/EventoSinistro.cs src/CadeLabs.Application/Notificacoes/PreVisualizacao.cs src/CadeLabs.Application/DTOs/Response/{NotificacaoResponse,EventoSinistroResponses}.cs src/CadeLabs.Application/Interfaces/IEventoSinistroService.cs src/CadeLabs.Application/Services/EventoSinistroService.cs src/CadeLabs.Application/Demo/DemoFluxoService.cs src/CadeLabs.Api/Controllers/EventosController.cs src/CadeLabs.Infrastructure/Persistence/Migrations/20261216002421_NoiteOrdemPagamento*.cs src/CadeLabs.Infrastructure/Persistence/Migrations/AppDbContextModelSnapshot.cs tests/CadeLabs.Tests/NoiteSinistroTests.cs ../docs/NOITE.md && git commit -m 'feat(pagamentos): T7/P7 — ordem e confirmação simuladas da indemnização, notificações sem montantes na pré-visualização, auditoria antes/depois'
```
Migração (não corrida): `DOTNET_ROLL_FORWARD=Major dotnet ef database update -p src/CadeLabs.Infrastructure -s src/CadeLabs.Api`

## T8 — restos do P1f (estações) — feita

Já existia: `GET /estacoes?provincia&tipo` e `/estacoes/{id}/observacoes` (estações das apólices, `EstacaoMeteorologica`); `GET /lotes/locais-observacao?estado` e `POST …/confirmar` (PorValidar → Validado).
Feito: `EstadoLocalObservacao` ganha Suspensa e Fundida; `LocalObservacao.FundidaEmId` e `MotivoEstado`; `EstacaoNossaService`; `GET /estacoes/nossa?provincia&estado`, `GET /estacoes/{id}/serie?de&ate`, `GET /estacoes/{id}/qualidade?de&ate`, `PUT /estacoes/{id}/estado` (PodeConfigurar = só Gestor, motivo ≥ 5, auditoria antes → depois); `ObservacaoLeve` traz a qualidade e `RecalcularPentadasExecutor.EntramNasPentadas` tira as Suspeito (a pêntada fica incompleta, nunca com zero).
Decisão D13: ver docs/PENDENCIAS.md (dois modelos de estação, rota `/estacoes/nossa`).
Testes: NoiteEstacoesTests 3/3.

```
cd Backend
git add src/CadeLabs.Domain/Enums/OnboardingFontes.cs src/CadeLabs.Domain/Entities/LocalObservacao.cs src/CadeLabs.Application/Interfaces/IVolume.cs src/CadeLabs.Application/Volume/Executores.cs src/CadeLabs.Application/DTOs/Request/EstacaoNossaRequests.cs src/CadeLabs.Application/DTOs/Response/EstacaoNossaResponses.cs src/CadeLabs.Application/Services/EstacaoNossaService.cs src/CadeLabs.Application/DependencyInjection.cs src/CadeLabs.Api/Controllers/EstacoesController.cs src/CadeLabs.Infrastructure/Persistence/Configurations/LocalObservacaoConfiguration.cs src/CadeLabs.Infrastructure/Persistence/Repositories/VolumeRepositories.cs src/CadeLabs.Infrastructure/Persistence/Migrations/20261216002806_NoiteEstadoEstacoes*.cs src/CadeLabs.Infrastructure/Persistence/Migrations/AppDbContextModelSnapshot.cs tests/CadeLabs.Tests/NoiteEstacoesTests.cs ../docs/PENDENCIAS.md ../docs/NOITE.md && git commit -m 'feat(estacoes): T8/P1f — estações NOSSA por província e estado, série, qualidade, mudança de estado pelo Gestor; Suspeito fora das pêntadas'
```
Migração (não corrida): `DOTNET_ROLL_FORWARD=Major dotnet ef database update -p src/CadeLabs.Infrastructure -s src/CadeLabs.Api`

## Fecho — enums novos em /enums e docs

Os 2 testes `EnumsEndpointTests` exigem um `GET /enums/<nome>` por enum do domínio: acrescentei `estadoproposta`, `estadopagamentopremio`, `estadoeventosinistro` e `estadoconsensojanela`. `docs/API.md`: secção nova no fim com os endpoints novos ou alterados.

```
cd Backend
git add src/CadeLabs.Api/Controllers/EnumsController.cs ../docs/API.md ../docs/NOITE.md && git commit -m 'docs(api): endpoints da noite; enums da subscrição e do sinistro em /enums'
```

## Fluxo real — feature/fluxo-real (2026-12-16)

Branch `feature/fluxo-real` criada a partir da `dev` actualizada (986be88). Fecha os parciais da noite: T2/T3 (prémio por níveis), T4/T6 (`/eventos/gerar` a ler as pêntadas), T5 (explicação da simulação sem proposta).

1. **Produto de excesso de chuva.** Já existia: o motor de sinistro só cobria seca (níveis abaixo da normal); a cotação escolhia o produto só pela cultura; o cenário `ExcessoChuva` terminava `Rejeitado`. Feito: `RiscoCoberto` (Seca, ExcessoChuva) e `Campanha` em `ProdutoSeguro`; seed `[DEMO] Seguro Milho Excesso de Chuva · Huíla 2026/2027` (R6, sem fases) com `EXCESSO_GATILHO_PCT_NORMAL` 130 e `EXCESSO_SAIDA_PCT_NORMAL` 160 (Ilustrativos, escopo Produto); `RegraExcesso` no `SinistroCalculator` (linha recta entre o gatilho e a saída, limítrofe a uma margem de erro de cada um); `produtoId` opcional na cotação e na proposta; a escolha por cultura só devolve seca; a elegibilidade recusa um produto de outra campanha ou região; a proposta fotografa os EXCESSO_*. O cenário passa a terminar `Aprovado` → `Pago` (simulação): 145 % → 50 % do capital.
2. **`POST /eventos/gerar` lê os dados.** Já existia: `ConsensoService` (pêntada a pêntada, fonte decisora), `AcumuladoPentada` e `ClimatologiaPentada` pré-calculadas, `FonteChuvaService` (estação/célula da apólice). Feito: `ChuvaJanelaService` (local da fonte → consenso → pêntadas completas da decisora → percentil da normal) e `FonteChuvaService.LocalDeObservacaoAsync`. Falta de dado → 400 `SEM_DADOS_NA_JANELA`, sem cálculo. Chuva e normal no pedido continuam aceites e ficam `origemDados: "manual"` (coluna nova) e na evidência (passos e explicação).
3. **Prémio por níveis.** Já existia: `PremioNiveisCalculator` (testado, 18 200 AOA) e ligações das versões ao publicar um produto; a cotação usava sempre `PremioCalculator`. Feito: `PremioProduto` escolhe os níveis quando a versão do produto tem todos os NIVEL_n_* e CARREGAMENTO_TOTAL_PCT ligados (valores dessas versões), senão a taxa. A forma da resposta não muda. Não partiu nenhum teste.
4. **Explicação da cotação sem proposta.** Já existia: `tipo=cotacao` era sinónimo de proposta (precisava de id). Feito: sem `id`, `GET /explicacao?tipo=cotacao&parcelaId&produtoId&capital&dataSementeira` cota sem gravar e explica (`ExplicacaoCadeia.Cotacao`).

**Decisões sem perguntar:** D14 — o produto de excesso não tem fases (o gatilho e a saída vivem só nos parâmetros: uma única fonte de verdade; o monitor de janelas não o mostra). D15 — "o produto tem NIVEL_n_*" = a versão publicada tem as ligações (os produtos do seed não têm, por isso continuam a cotar com a taxa). D16 — no prémio por níveis `imposto` = 0 (TODO(P3)). D17 — consenso `Preliminar` quando decide a fonte de contingência; não há `Divergente` pela janela (a divergência continua a sair da soma da confirmação). D18 — a janela lida tem de coincidir com pêntadas inteiras; senão também `SEM_DADOS_NA_JANELA`. D19 — a estação da apólice liga-se ao local de observação pelo código (células) ou pelas coordenadas (±0,0005°).

**Testes:** `FluxoRealTests` (10: excesso em linha recta, limítrofe, inválido, prémio 18 200 com níveis e taxa sem eles, leitura da janela com confirmação e evidência, pêntada incompleta, janela fora das pêntadas) e `FluxoRealEndpointTests` (API de ponta a ponta: excesso aprovado e pago, recálculo igual, explicação "manual", `SEM_DADOS_NA_JANELA`, explicação da cotação 18 457,60 AOA, 400 sem parcela). `NoiteFluxoEndpointTests` passa a esperar `Pago` no excesso.

**Estado:** `dotnet build` 0 erros, 1 aviso (MSB3277, já existia). `dotnet test` (.NET 8): **582 aprovados, 0 falhados, 7 ignorados (589)**. Uma primeira execução completa teve 1 falha em `PacotesEndpointTests.Pacote_FicheiroInconsistente…`, que passa sozinha e passou na segunda execução completa (intermitente, não relacionada).

**Migração gerada, não aplicada:** `20261216121107_FluxoReal` (aditiva: `produtos_seguro.Risco` por omissão `Seca`, `produtos_seguro.Campanha` por omissão `''`, `eventos_sinistro.OrigemDados` por omissão `manual`).

## Cobertura por zona — feature/cobertura-zonas (2026-12-16)

Branch `feature/cobertura-zonas` criada a partir da `dev` actualizada (3fd76c9). Objectivo: mostrar que províncias têm dados e impedir a venda onde não há cobertura suficiente. Só nível província.

**Feito:**
1. **Enum Provincia.** Já existia: as 21 da Lei 14/24, com o catálogo (capital, província antiga, região). Comparado com `Backend/dados/provincias-lei-14-24.txt`: estão todas. Não faltou nenhuma, por isso não houve migração para este ponto.
2. **ZonaGeografica.** Já existia: `IGeoService` (Polygon/MultiPolygon, "está dentro?", haversine) e as capitais em `CatalogoProvincias`. Feito: entidade `ZonaGeografica` (tabela `zonas_geograficas`) e `ZonasGeograficasSeed`, idempotente, que lê os nomes do `.txt` e as geometrias do `.geojson` em tempo de execução (`aplicaA`). Resultado: 17 polígonos (Luanda e Moxico com `limiteAnterior2024`); Cuando, Cubango, Icolo e Bengo e Moxico Leste ficam sem geometria. Centroide = capital do catálogo. O `Dockerfile` copia `dados/`.
3. **Estado calculado.** Já existia: `LocalObservacao` (província declarada, estado PorValidar/Validado/Suspensa/Fundida), `EstacaoNossaService` (qualidade, Suspeito fora das pêntadas) e uma célula CHIRPS por província no seed. Feito: `CoberturaCalculator` (puro) e `IConsultasCobertura` (uma consulta agrupada por estação: primeiro e último dia, dias com valor, suspeitos; regiões com calibração e margem Homologadas). Mínimos em 5 `ParametroActuarial` Provisórios `COBERTURA_*`, "por confirmar com a NOSSA".
4. **Endpoints.** `GET /cobertura/resumo`, `GET /cobertura/mapa` (GeoJSON com `atribuicao`, ETag, 304, cache 60 s) e `GET /cobertura/zonas/{codigo}` (porquê, o que falta, alertas, avisos do polígono). Mais `GET /enums/estadocobertura` e `GET /enums/nivelzona`.
5. **Elegibilidade.** Já existia: o TODO(P1g) na proposta; o `FonteChuvaService` calculava a distância à estação. Feito: a proposta verifica a cobertura (`ZONA_SEM_COBERTURA`, `ZONA_SO_GRELHA`, `ESTACAO_FORA_DO_RAIO`, com uma linha `Falta: …` por cada coisa que falta). A cotação só junta um aviso em `avisos[]`. A distância reutiliza `FonteChuvaService.PontoDaLavra` e `MaisProxima` (extraídos de `EscolherAsync`). Nenhuma resposta mudou de forma.
6. **Testes.** `CoberturaCalculatorTests` (4 cenários: nada, só grelha, estação validada, série curta; completude baixa, PorValidar, Suspensa, suspeitos, Calibrada; fora do raio) e `CoberturaZonasEndpointTests`:
   - mapa com 21 zonas, 17 polígonos e 4 pontos, atribuição, ETag/304, nível inválido e 401;
   - uma estação nova faz Huíla subir de SoGrelha para EstacaoParcial; aviso de estação fora do polígono;
   - proposta bloqueada com `ZONA_SO_GRELHA` e depois `ESTACAO_FORA_DO_RAIO`, cotação com aviso, e depois o fluxo passa;
   - aceitação com o pacote real (`[FactDatasetsNossa]`). Corri-a localmente com `NOSSA_DATASETS` a apontar para os 13 ficheiros da NOSSA e passou em 7 min 33 s: importados e validados, **Cuanza Sul, Huíla e Icolo e Bengo ficam EstacaoParcial**.

**Parcial:** Calibrada só se calcula: não há calibrações nem margens Homologadas, por isso hoje nenhuma província lá chega (TODO(P11b)). Municípios, `RecursoDados`, lacunas e o painel de recursos ficam para o TODO(P1g).

**Decisões sem perguntar:**
- D20 — o código da zona é o nome do enum (`Huila`, `IcoloEBengo`); `/zonas/{codigo}` também aceita o nome com acentos.
- D21 — conta qualquer estação (`LocalObservacao` do tipo Estação) **Validada** com série diária suficiente, venha de que fonte vier. Hoje só as da NOSSA têm série; as INAMET do seed não têm observações e não contam.
- D22 — `SoGrelha` = há células da grelha na província. Estações que não cumprem os mínimos e nenhuma célula → `SemDados`, com o porquê.
- D23 — a cobertura mínima é um parâmetro **global** `COBERTURA_MINIMA_PRODUTO` (o código é único; um mínimo por produto fica TODO(P3)). No mapa, `produtoId` só junta "produto activo e da região".
- D24 — o raio vem de `COBERTURA_RAIO_ESTACAO_KM` (50), não do `RaioMaximoEstacaoKm` do produto (que continua a escolher a fonte de chuva). Só se verifica quando o mínimo pede estação.
- D25 — `FONTES.md` não existe em `Backend/dados/`: a atribuição foi copiada do campo `atribuicao` do próprio `.geojson`. O `provincias-lei-14-24.txt` estava em `Backend/` e foi movido para `Backend/dados/`.
- D26 — os testes de API que correm o fluxo demo em Huíla (`NoiteFluxoEndpointTests`, `FluxoRealEndpointTests`) passam a semear uma estação validada com 12 anos de série (`CoberturaTeste.EstacaoHuilaAsync`).

**Atenção à demonstração.** Com o mínimo em EstacaoParcial, uma base nova só vende em Cuanza Sul, Huíla e Icolo e Bengo depois de importar o pacote da NOSSA e validar as estações (`docs/cobertura.md`, passo a passo). Sem isso, o fluxo demo dá `ZONA_SO_GRELHA`. Para vender já com só grelha: `PUT /parametros/COBERTURA_MINIMA_PRODUTO` com o valor 2.

**Estado:** `dotnet build` 0 erros, 1 aviso (MSB3277, já existia). `dotnet test` (.NET 8): **591 aprovados, 0 falhados, 8 ignorados (599)**. O 8.º ignorado é a aceitação com o pacote real, que precisa de `NOSSA_DATASETS`.

**Migração gerada, não aplicada:** `20261216140532_CoberturaZonas` (cria `zonas_geograficas`; aditiva).
