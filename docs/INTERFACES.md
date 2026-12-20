# Especificação das interfaces

Este documento descreve as duas faces da plataforma:

- **Parte A: ecrãs.** O que cada perfil vê e pode fazer, e que endpoints cada ecrã usa.
- **Parte B: ligações entre sistemas.** A API, as fontes de dados (INAMET, GGPN, CHIRPS, ERA5) e o que está simulado.

O contrato completo da API (campos, tipos e respostas) está em [`openapi.json`](openapi.json), que prevalece sobre este documento. Em desenvolvimento, pode explorar-se em `http://localhost:5003/swagger`.

## Visão geral

```mermaid
flowchart LR
  A[Agricultor] --> F[Frontend React]
  N[NOSSA: Gestor e Operador] --> F
  I[Inspector] --> F
  F -->|HTTPS + JSON| API[API .NET 8]
  API --> BD[(PostgreSQL)]
  INAMET[INAMET: séries e leituras diárias] --> API
  GGPN[GGPN: aptidão, NDVI, SPI-3] --> API
  CHIRPS[CHIRPS: grelha mensal] --> API
  ERA5[ERA5 via Open-Meteo] --> API
  API -.->|simulado| PAG[Pagamentos]
```

| Fonte | Papel |
|---|---|
| INAMET | Decide o índice de chuva e o pagamento |
| GGPN | Confirma o evento e o terreno. Nunca altera o valor |
| CHIRPS | Comparação histórica e contingência |
| ERA5 | Leitura automática complementar. Não decide pagamentos |

---

# Parte A: ecrãs

## A.1 Regras comuns

- **Acesso:** o perfil da conta define a área. Cliente entra em `/agricultor`, Gestor e Operador em `/nossa`, Inspector em `/inspector`. As acções sem permissão não aparecem, e a API recusa-as com 403 se forem pedidas.
- **Navegação:** menu lateral em ecrã largo; em ecrã estreito, atalhos em baixo e o resto em "Menu".
- **Estados:** cada ecrã distingue a carregar, vazio, erro e com dados. Um erro diz o que aconteceu e deixa repetir.
- **Formulários:** o erro aparece junto ao campo, incluindo os que vêm da API.
- **Confirmação:** só em acções com efeito real, como pagar, publicar, autorizar ou gravar regras.
- **Listas longas:** paginadas, com pesquisa e filtros.
- **Formatos:** dinheiro em kwanzas (`27 686,40`), datas `dd/mm/aaaa`, chuva em mm e hora de Luanda.
- **Dinheiro simulado:** a faixa "PAGAMENTO SIMULADO" identifica os pagamentos que não são reais.
- **Acessibilidade:** objectivo WCAG 2.2 AA, com alvos de 44 px, foco visível e cor nunca como única pista. O estilo está em [`DESIGN_FRONT.md`](DESIGN_FRONT.md).

## A.2 Páginas públicas

| Rota | Ecrã | O que faz | API |
|---|---|---|---|
| `/` | Apresentação | Explica o produto e os passos | — |
| `/entrar` | Entrar | Email e palavra-passe | `POST /auth/entrar` |
| `/criar-conta` | Criar conta | Registo do agricultor | `POST /auth/registar` |

## A.3 Agricultor

| Código | Rota | Ecrã | O que faz | API principal |
|---|---|---|---|---|
| A01 | `/agricultor` | Início | Resumo do seguro, chuva dia a dia e atalhos | `GET /ecras/inicio-agricultor` |
| A02 | `/agricultor/fazendas` | Fazendas e parcelas | Lista, cria e edita. A parcela marca-se no mapa, por ponto ou contorno, e o mapa mede a área | `/fazendas`, `/parcelas` |
| A03 | `/agricultor/localizacao` | Zona e localização | Zona de risco e fonte de chuva de cada parcela | `GET /parcelas/{id}/zona` |
| A04 | `/agricultor/clima` | Clima | Chuva medida no período da apólice | `GET /apolices/{id}/clima` |
| A05 | `/agricultor/simular` | Simular seguro | Prémio, capital, limites, chuva por mês, datas de sementeira e alternativas mais baratas | `POST /cotacoes`, `GET /parcelas/{id}/chuva-mensal` |
| A06 | `/agricultor/propostas` | Propostas e contratação | Aceita as condições e acompanha a vistoria | `/propostas`, `POST /propostas/{id}/aceitar` |
| A07 | `/agricultor/pagamento` | Pagamento do prémio | Inicia o pagamento (simulado) | `POST /propostas/{id}/pagamento` |
| A08 | `/agricultor/apolices` | Apólices | Condições, índice da campanha, conta de pagamento e endossos | `GET /ecras/apolice/{id}`, `GET /apolices/{id}/indice`, `PUT /agricultores/{id}/conta-pagamento` |
| A09 | `/agricultor/indemnizacoes` | Eventos e pagamentos | Eventos da apólice e estado das indemnizações | `GET /apolices/{id}/eventos`, `GET /apolices/{id}/pagamentos` |
| A10 | `/agricultor/problema` | Reportar problema | Abre um pedido, com fotografias | `POST /casos`, `POST /casos/{id}/anexos`, `POST /casos/{id}/submeter` |
| A11 | `/agricultor/pedidos` | Pedidos e visitas | Acompanha pedidos e responde às propostas de visita | `GET /casos`, `GET /visitas`, `POST /missoes/{id}/visita/responder` |
| A12 | `/agricultor/ajuda` | Ajuda e conta | Perguntas frequentes e palavra-passe | `POST /auth/alterar-palavra-passe` |
| — | `/agricultor/notificacoes` | Notificações | Todos os avisos, abertos pelo sino | `GET /notificacoes` |

**Percurso principal:** registar a parcela → simular → pedir proposta → aceitar → vistoria do Inspector → pagar o prémio → apólice emitida → acompanhar a chuva → receber a indemnização, se houver.

## A.4 NOSSA (Gestor e Operador)

| Código | Rota | Ecrã | O que faz | API principal |
|---|---|---|---|---|
| N01 | `/nossa` | Visão geral | Números da carteira, prémios por mês e o que pede atenção | `GET /painel/resumo`, `GET /painel/evolucao`, `GET /fila-trabalho` |
| N02 | `/nossa/agricultores` | Agricultores | Pesquisa, detalhe e registo | `/agricultores` |
| N03 | `/nossa/provincias` | Distribuição | Apólices por província e fazendas por cultura | `GET /painel/distribuicao` |
| N04 | `/nossa/produtos` | Produtos | Produtos à venda | `GET /produtos` |
| N05 | `/nossa/parametros` | Regras e aprovações | Ver A.4.1 | `/parametros`, `/parametros/seguro`, `POST /produtos/{id}/versoes` |
| N06 | `/nossa/apolices` | Propostas e apólices | Envia o Inspector, revê o relatório, recusa ou emite | `POST /propostas/{id}/vistoria`, `POST /propostas/{id}/emitir` |
| N07 | `/nossa/cobrancas` | Cobranças | Prémios por receber e confirmação simulada | `GET /cobrancas`, `POST /pagamentos-premio/{id}/simular-confirmacao` |
| N08 | `/nossa/clima` | Dados climáticos | Fontes de dados, cobertura, qualidade, backtest e calibração | `GET /dados/fontes`, `GET /cobertura/resumo`, `/qualidade/conflitos`, `/backtest`, `/calibracao` |
| N09 | `/nossa/eventos` | Eventos | Fila do Operador, todos os eventos, duplicados e risco de base. Mostra a evidência e recalcula | `GET /eventos/sinistros`, `POST /eventos/{id}/decisao`, `GET /eventos/{id}/reproduzir` |
| N10 | `/nossa/casos` | Casos e triagem | Classifica, responde e decide pedidos | `/casos`, `POST /casos/{id}/triagem`, `POST /casos/{id}/decisao` |
| N11 | `/nossa/pagamentos` | Pagamentos | Autoriza ou rejeita indemnizações | `/pagamentos`, `POST /pagamentos/{id}/autorizar` |
| N13 | `/nossa/missoes` | Missões | Cria, acompanha e cancela visitas | `/missoes` |
| N14 | `/nossa/relatorios` | Relatórios e equipa | Auditoria, equipa e segurança. A exportação em CSV e PDF ainda não existe | `GET /auditoria`, `/utilizadores`, `GET /auditoria/seguranca` |
| N15 | `/nossa/risco` | Risco e acumulação | Indicadores por localização e capital exposto | `GET /risco/localizacoes`, `GET /risco/acumulacao` |
| D01 | `/nossa/demo` | Demonstração | Só para o Gestor. Sete casos preparados e passo a passo. Em produção só com `DEMO_ENABLED=true`. Ver [`DEMO.md`](DEMO.md) | `/demo/…` |

### A.4.1 Regras e aprovações (N05)

- **Preço e cobertura:** regras comerciais em quatro temas (Prémio, Indemnização, Capital, Geral), com os valores em vigor já escritos. Só o Gestor altera. Grava tudo ou nada, com motivo, e **só vale para os seguros seguintes**.
- **Lista técnica de parâmetros:** todos os parâmetros, com origem, estado e versões.
- **Versões de produto:** histórico e publicação de uma nova versão.

### A.4.2 Quem pode fazer o quê

| Acção | Gestor | Operador |
|---|---|---|
| Ver a carteira, criar missões, carregar dados | sim | sim |
| Alterar regras, parâmetros e produtos | sim | não |
| Gerir contas e ver a auditoria de segurança | sim | não |
| Autorizar ou rejeitar pagamentos de indemnização | sim | não |
| Decidir eventos, casos e leituras em quarentena | não | sim |

Quem decide o evento não autoriza o pagamento: são pessoas diferentes.

## A.5 Inspector

| Código | Rota | Ecrã | O que faz | API principal |
|---|---|---|---|---|
| I01 | `/inspector` | O meu trabalho | Próximas tarefas | `GET /ecras/inspector-inicio` |
| — | `/inspector/missoes` | Missões | Missões atribuídas e etapa de cada uma | `GET /missoes` |
| I02 | `/inspector/missoes/:id` | Detalhe da missão | Motivo, local e contacto | `GET /missoes/{id}`, `GET /missoes/{id}/contacto` |
| I03 | `…/preparacao` | Preparação da visita | Propõe a data e confirma a preparação | `POST /missoes/{id}/proposta-visita`, `POST /missoes/{id}/preparacao` |
| I04 | `…/visita` | Visita de campo | Regista a chegada com GPS ou um impedimento | `POST /missoes/{id}/check-in`, `POST /missoes/{id}/impedimento` |
| I05 | `…/evidencias` | Evidências | Fotografias | `/missoes/{id}/evidencias` |
| I06 | `…/relatorio` | Relatório | Conclusão técnica, nunca financeira | `PUT /missoes/{id}/relatorio`, `POST /missoes/{id}/relatorio/enviar` |
| I07 | `…/complementos` | Complementos | Responde a pedidos da NOSSA | `GET /missoes/{id}/complementos` |
| I08 | `/inspector/sincronizacao` | Sincronização | O que falta enviar e o que o servidor já recebeu | `GET /sincronizacao/estado` |

**Sem rede:** as escritas ficam numa fila no aparelho e seguem quando a ligação volta. Cada envio leva uma chave própria, por isso repetir não duplica. As etapas abrem por ordem.

---

# Parte B: ligações entre sistemas

## B.1 API: convenções

| Assunto | Regra |
|---|---|
| Base | `/api/v1`. As rotas deste documento são relativas a ela, salvo `/health` e `/ready` |
| Formato | JSON em UTF-8, nomes em camelCase, listas de valores em texto (`"Milho"`) |
| Datas e horas | `aaaa-mm-dd`; horas em UTC (ISO 8601) |
| Unidades | Dinheiro em AOA, chuva em mm, área em hectares, coordenadas em graus decimais (WGS 84) |
| Valor em falta | `null`, nunca 0 |
| Paginação | `?pagina=1&tamanho=20`, no máximo 100. Resposta: `{ itens, pagina, tamanho, total }`. Sem estes parâmetros, algumas rotas devolvem a lista simples |
| Repetição segura | Cabeçalho `Idempotency-Key` (8 a 200 caracteres) nas rotas que o aceitam: pagamento do prémio, casos e trabalho de campo. O mesmo pedido devolve a resposta guardada com `Idempotent-Replay: true`; outro corpo com a mesma chave dá 409 |

### Autenticação

```http
POST /api/v1/auth/entrar
Content-Type: application/json

{ "email": "gestor@exemplo.ao", "palavraPasse": "…" }
```

A resposta traz `accessToken`, `expiraEm`, `perfil`, `refreshToken` e `refreshExpiraEm`. Os pedidos seguintes levam `Authorization: Bearer <accessToken>`.

- O token de acesso dura 15 minutos. Renova-se em `POST /auth/renovar`, e o token de renovação, válido 7 dias, muda a cada uso.
- `POST /auth/sair` termina a sessão.
- Há limites de tentativas por conta e por IP. Os detalhes estão em [`seguranca.md`](seguranca.md).

### Erros

As respostas usam `application/problem+json`, com `status`, `detail` em português e, quando existe, um `codigo` estável. Os erros de validação trazem também `errors`, por campo:

```json
{
  "title": "Pedido inválido",
  "status": 400,
  "detail": "Nada foi gravado. A soma de gestão, distribuição e margem tem de ficar abaixo de 100 %.",
  "errors": { "encargos": ["A soma de gestão, distribuição e margem tem de ficar abaixo de 100 %."] },
  "codigo": "REGRAS_SEGURO_INVALIDAS"
}
```

| Código | Significado |
|---|---|
| 400 | Pedido inválido |
| 401 | Sem sessão ou sessão expirada |
| 403 | O perfil não pode fazer esta acção |
| 404 | Não existe |
| 409 | Conflito com o estado actual (por exemplo, já emitida ou alterada por outra pessoa) |
| 413 | Ficheiro demasiado grande |
| 422 | Recusado pelas regras do produto, ou formato não reconhecido |
| 429 | Demasiados pedidos; esperar o tempo de `Retry-After` |
| 503 | A API está a arrancar (`A_INICIAR`); repetir |

### Saúde do serviço

| Rota | Para que serve |
|---|---|
| `GET /health` | O processo está vivo. Não toca na base |
| `GET /ready` | A base responde |
| `GET /health/ready` | Arranque concluído, base e trabalhos em segundo plano a funcionar |

## B.2 INAMET: chuva que decide

**Histórico, por ficheiro.** 13 estações em `data/INAMET/<província>/<estação>.csv`, importadas no arranque da API:

```csv
Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation,
MAPUNDA,-14.905756,13.448329,AGO,1896,1991-01-01,0.0,
```

**Leituras novas, por API.** Gestor ou Operador:

```http
POST /api/v1/eventos/inamet/chuva
Authorization: Bearer …

{ "fonteTipo": "ESTACAO", "fonteId": "<código da estação>", "data": "2026-12-19", "milimetros": 12.4, "idExterno": "leitura-000123" }
```

- Em vez de `fonteTipo` e `fonteId`, pode enviar-se `estacaoId`.
- Repetir a mesma estação e data actualiza a leitura. Com `idExterno`, repetir o mesmo valor não duplica, e outro valor dá 409 `ID_EXTERNO_CONFLITO`.
- Valores negativos ou acima do máximo diário ficam em quarentena até um Operador decidir: `GET /eventos/inamet/quarentena` e `POST /eventos/inamet/quarentena/{id}/decisao`.

## B.3 GGPN/GGPEN: confirmação do evento e do terreno

**Camadas, por ficheiro.** A API lê as versões preparadas em `Backend/dados`. Os originais, a cobertura e as limitações estão em [`DADOS_GGPN.md`](DADOS_GGPN.md).

| Dado | Uso |
|---|---|
| Aptidão do solo por cultura | Vender ou recusar |
| NDVI anual (só Huíla) | Recusar terreno que não parece de cultivo |
| SPI-3, chuva em % da normal e NDVI do mês | Confirmar o evento do INAMET, onde existem |

**Por API.** Gestor ou Operador:

| Rota | Conteúdo | Efeito |
|---|---|---|
| `POST /fontes/ggpen/indices` | `itens[]`: `idExterno`, `indice` (só `NDVI`), `data`, `valor` (−1 a 1), `anomalia`, `resolucaoMetros`, `provincia`, `parcelaId` | Evidência. Não activa nem bloqueia pagamentos |
| `POST /fontes/ggpen/areas-agricolas` | `itens[]`: `idExterno`, `nome`, `provincia`, `usoSolo` e os limites em latitude e longitude | Contexto |
| `POST /eventos/ggpen/alerta` | `provincia`, `descricao`, `data` | Avisa quem tem apólice activa na província. Não paga nada |

## B.4 CHIRPS e ERA5

- **CHIRPS:** acumulados mensais por célula em `Backend/dados/chirps_mensal_celulas.bin.gz`, gerados por `tools/chirps_celulas.py`. Não há ligação em tempo real.
- **ERA5:** a API consulta `https://archive-api.open-meteo.com/v1/archive` (chuva diária, sem chave, até 366 dias por pedido). Liga-se com `FontesExternas__Era5Activo`. O uso gratuito da Open-Meteo é só para fins não comerciais: é preciso um plano antes de produção.

## B.5 Contrato comum das observações

As fontes ligadas por adaptador são convertidas para [`observacao_v1`](../Backend/docs/contratos/observacao_v1.json), também disponível em `GET /contratos/{nome}`. Campos obrigatórios: `fonte`, `versaoConjunto`, `local`, `inicio`, `fim`, `granularidade`, `milimetros`, `qualidade` e `hashBruto`. Uma mudança incompatível cria uma nova versão. Para trocar uma fonte, ver [`substituir-fonte.md`](substituir-fonte.md).

## B.6 Mapas

O frontend vai buscar as imagens de satélite à Esri World Imagery e as ruas ao OpenStreetMap. Mudam-se com `VITE_MAPA_SATELITE` e `VITE_MAPA_RUAS`. As condições de uso têm de ser confirmadas antes de produção.

## B.7 O que está simulado ou por ligar

| Interface | Estado |
|---|---|
| Pagamento do prémio e da indemnização | Simulado. Não há ligação a banco, EMIS ou Multicaixa |
| Notificações | Só dentro da aplicação; não há envio por SMS nem email |
| Contas da NOSSA (OIDC, SAML) | Por ligar; falta a especificação da NOSSA |
| INAMET em tempo real | A rota existe; falta o INAMET enviar, ou um adaptador que vá buscar |
| NDVI mensal da Huíla e camadas do Cuanza-Sul | Não recebidos do GGPN |
