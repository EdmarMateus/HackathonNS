# Painéis, referências e campo — contrato para o front

Prefixo de todas as rotas: `/api/v1`. Dinheiro em `decimal` com `"moeda": "AOA"`; datas ISO 8601 UTC; listas paginadas
`{ itens, pagina, tamanho, total }` (tamanho máximo 100); erros no formato ProblemDetails já usado, com `codigo` UPPER_SNAKE.

## P0. Inventário (antes de implementar)

Rotas existentes encontradas nos controladores (resumo): `agricultores` (GET, GET {id}, POST), `apolices` (GET, GET {id}, POST,
explicacao, pagamentos simulados), `propostas` (POST, GET, GET {id}, aceitar, pagamento, emitir), `pagamentos-premio/{id}/simular-confirmacao`,
`eventos/sinistros` (GET com apoliceId, estado, limit), `eventos/{id}` e `/{id}/evidencia`, `eventos/{id}/decisao`, `/pagamento-simulado`,
`indemnizacoes` (motor por fases, autorizar pelo Operador), `casos` (POST, GET, GET {id}, mensagens, decisao), `missoes` (POST, GET, GET {id},
iniciar, relatorio, cancelar), `painel/resumo` e `painel/indicadores`, `ecras/apolice/{id}` e `ecras/painel-gestor`, `dados/estado`,
`qualidade/resumo`, `catalogos`, `utilizadores` (Gestor), `notificacoes`, `auth/eu`, `demo/fluxo/{cenario}`.

| Item | Situação | Endpoint(s) |
|---|---|---|
| A1 Referências legíveis | Criar (campo `referencia` em Proposta, Apólice, Evento, Caso, Pagamento, Missão; tabela de sequências) + Estender respostas | todas as respostas destes recursos; `GET /referencias/{referencia}` (novo, resolve a referência para tipo e id) |
| A2 Painel Gestor/Operador | Estender `GET /painel/resumo` (campos novos opcionais, filtros); Criar `evolucao`, `distribuicao` | `GET /painel/resumo`, `GET /painel/evolucao`, `GET /painel/distribuicao` |
| A3 Fila de trabalho | Criar | `GET /fila-trabalho`, `GET /fila-trabalho/contagem` |
| A4 Agricultores (staff) | Estender `GET /agricultores` (paginação, filtros, colunas) e `GET /agricultores/{id}` (ficha) | idem |
| A5 Subscrição (staff) | Estender `GET /propostas` e `GET /apolices` (paginação, filtros, etapas, estadoCobertura) | idem |
| A6 Cobrança do prémio | Criar `GET /cobrancas`, `GET /propostas/{id}/pagamento`, `POST /propostas/{id}/pagamento/simular`; Estender `PagamentoPremio` (referência de 9 dígitos, método) | idem |
| A7 Pagamentos de indemnização | Criar (entidade nova `PagamentoIndemnizacao`, separação de funções) | `GET /pagamentos`, `GET /pagamentos/{id}`, `POST /pagamentos/{id}/autorizar`, `POST /pagamentos/{id}/rejeitar` |
| A8 Eventos | Estender `GET /eventos/sinistros` (consenso, produto, provincia, janela, paginação); o detalhe e a evidência já existem (`GET /eventos/{id}`, `GET /eventos/{id}/evidencia`) | idem |
| A9 Casos | Estender (prazo, assunto do catálogo, rascunho, triagem, etapas, atribuir missão) | `POST /casos` (`rascunho`), `PUT /casos/{id}`, `POST /casos/{id}/submeter`, `POST /casos/{id}/triagem`, `POST /casos/{id}/atribuir-missao`; catálogo `assuntoCaso` em `/catalogos` |
| A10 Ecrãs compostos | Criar | `GET /ecras/inicio-agricultor`, `GET /apolices/{id}/clima`, `GET /ecras/inspector-inicio` |
| A11 Dados climáticos | Estender `GET /dados/estado` (fontes activas, atrasadas, períodos em falta, qualidade média e por província) | idem |
| B1 Missão v2 | Estender `Missao` (referência, objectivo, visita, passos) + Criar | `POST /missoes/{id}/proposta-visita`, `POST /missoes/{id}/visita/responder` |
| B2 Preparação e check-in | Criar | `POST /missoes/{id}/preparacao`, `POST /missoes/{id}/check-in` |
| B3 Evidências | Criar (tabela `anexos`, bytea) | `POST/GET /missoes/{id}/evidencias`, `GET .../evidencias/{eid}/conteudo`, `DELETE .../evidencias/{eid}`, `POST/GET /casos/{id}/anexos` |
| B4 Relatório v2 | Criar (versões) mantendo `POST /missoes/{id}/relatorio` | `PUT /missoes/{id}/relatorio`, `POST .../relatorio/enviar`, `GET .../relatorio/versoes`, `POST .../relatorio/revisao`, `GET /missoes/{id}/complementos` |
| B5 Idempotência e sincronização | Criar (filtro `Idempotency-Key`, tabela `chaves_idempotencia`); o lote ficou **adiado** (cada escrita já é idempotente) | todos os POST/PUT de campo; `GET /sincronizacao/estado` |
| B6 Contacto autorizado | Criar | `GET /missoes/{id}/contacto` |
| C1 Escopo regional | Adiado | — |
| C2 Preferências da conta | Adiado | — |
| C3 Exportação CSV | Adiado | — |

## Contrato

Os exemplos de GET são respostas reais de uma base local de teste (listas cortadas a 1–2 itens). Os de escrita são ilustrativos.
Perfis: **G** Gestor, **O** Operador, **C** Cliente, **I** Inspector. Recurso de outra pessoa → 404 (nunca 403, para não revelar que existe).

### Convenções novas

- **Referências legíveis** (`referencia`): `PROP-AAAA-NNNN` (proposta), `AGP-AAAA-NNNNN` (apólice), `EVT-NNN` (evento), `PR-NNNN` (caso),
  `PAY-NNN` (pagamento de indemnização), `MS-NNN` (missão). Únicas, atribuídas pelo servidor ao criar; as pesquisas `q=` aceitam-nas.
- **Listas antigas mantêm o formato**: `GET /agricultores`, `/propostas`, `/apolices` e `/eventos/sinistros` sem os parâmetros novos devolvem
  o array de sempre; com qualquer parâmetro novo (`pagina`, `tamanho`, `q`, `estado`, `provincia`, …) devolvem a página `{itens, pagina, tamanho, total}`.
- **Idempotency-Key** (escritas de campo, `PUT /casos/{id}`, `POST /casos/{id}/submeter`, `POST /propostas/{id}/pagamento/simular`):
  8–200 caracteres `[A-Za-z0-9-_:.]`. Repetir com o mesmo corpo devolve a mesma resposta com `Idempotent-Replay: true`; outro corpo com a
  mesma chave → 409 `IDEMPOTENCY_CONFLICT`; chave inválida → 400 `IDEMPOTENCY_KEY_INVALIDA`. Guardada 7 dias (`Campo:IdempotenciaDias`).
- **Telefone** sempre mascarado em listas; completo só em `GET /missoes/{id}/contacto` (B6). O NIF nunca sai nestas rotas.

### A1 — `GET /referencias/{referencia}` (G, O)
Prefixo desconhecido → 400 `REFERENCIA_INVALIDA`; não existe → 404.
```json
{
 "referencia": "EVT-002",
 "tipo": "EventoSinistro",
 "id": "7f2ba360-fa56-41bd-8145-09b2aa4370fc",
 "rota": {
  "recurso": "eventos",
  "id": "7f2ba360-fa56-41bd-8145-09b2aa4370fc",
  "caminho": "/api/v1/eventos/7f2ba360-fa56-41bd-8145-09b2aa4370fc"
 }
}
```

### A2 — Painel (G, O) · `Cache-Control: private, max-age=30`
Filtros opcionais em todos: `campanha` (ex. `2026/2027`), `provincia`, `cultura`. Semântica: *emitido* = prémio das apólices
AguardaPagamento/Activa/Encerrada; *recebido* = Activa/Encerrada; *indemnizações* = pagamentos `Recebida`; *pedidos pendentes* = casos
Aberto/EmAnalise/AguardaInformacao (prioritários = Alta). Os campos antigos do resumo continuam.

`GET /painel/resumo`
```json
{
 "apolicesPorEstado": {
  "Cotada": 0,
  "AguardaPagamento": 0,
  "Activa": 6,
  "Recusada": 3,
  "Encerrada": 6
 },
 "totalApolices": 15,
 "ultimosEventos": [],
 "ultimasDecisoes": [
  {
   "apoliceId": "e0d91abf-97be-45ce-ba93-b1bfc194d7a8",
   "numeroApolice": "NS-2026-8C9BA583",
   "estado": "Sem direito",
   "valor": 0.0,
   "explicacao": "Choveu o suficiente em todas as fases. Fase 1 · Estabelecimento: choveu 62 mm (62 litros por metro quadrado), acima de 60 mm → 0 AOA. Fase 2 · Floração: choveu 95 mm (95 litros por metro quadrado), acima de 90 mm → 0 AOA. O seguro só paga quando a chuva fica abaixo do gatilho, por isso não há indemnização.",
   "calculadaEm": "2026-12-17T11:55:36.199125Z"
  }
 ],
 "totalCalculado": 2850000.0,
 "totalPagoSimulado": 150000.0,
 "agricultores": {
  "total": 21,
  "variacaoPct": null
 },
 "fazendas": {
  "total": 21,
  "provincias": 5
 },
 "apolicesActivas": {
  "total": 6,
  "pctCarteira": 40
 },
 "premios": {
  "emitido": 442982.4,
  "recebido": 442982.4,
  "pctConfirmado": 100,
  "moeda": "AOA"
 },
 "indemnizacoes": {
  "total": 0,
  "pagamentos": 0,
  "moeda": "AOA"
 },
 "pedidosPendentes": {
  "total": 23,
  "prioritarios": 1
 },
 "filtros": {
  "campanha": null,
  "provincia": null,
  "cultura": null
 },
 "geradoEm": "2026-12-17T12:11:32.0478234Z"
}
```

`GET /painel/evolucao?meses=6` (1 a 24; fora → 400 `MESES_INVALIDOS`)
```json
{
 "meses": 6,
 "serie": [
  {
   "mes": "2026-07",
   "premiosEmitidos": 48451.2,
   "premiosRecebidos": 48451.2
  }
 ],
 "totalEmitidos": 346080.0,
 "totalRecebidos": 346080.0,
 "filtros": {
  "campanha": null,
  "provincia": null,
  "cultura": null
 },
 "geradoEm": "2026-12-17T12:11:32.0569202Z",
 "moeda": "AOA"
}
```

`GET /painel/distribuicao` — sempre as 21 províncias (com zeros) e as culturas.
```json
{
 "porProvincia": [
  {
   "codigo": "Bengo",
   "nome": "Bengo",
   "agricultores": 0,
   "fazendas": 0,
   "areaHa": 0,
   "apolicesActivas": 0,
   "capitalSegurado": 0,
   "premios": 0,
   "indemnizacoes": 0,
   "sinistralidadePct": null
  }
 ],
 "porCultura": [
  {
   "cultura": "Milho",
   "nome": "Milho",
   "fazendas": 19,
   "pct": 90.5
  }
 ],
 "filtros": {
  "campanha": null,
  "provincia": null,
  "cultura": null
 },
 "geradoEm": "2026-12-17T12:11:32.1209034Z",
 "moeda": "AOA"
}
```

### A3 — Fila de trabalho (G, O)
`GET /fila-trabalho?tipo=&prioridade=&estado=&provincia=&pagina=&tamanho=` — `tipo`: Proposta (pronta a emitir), Pagamento (a autorizar
ou em excepção), Caso (por triar), Evento (em revisão ou confirmado), Fonte (atrasada), Relatorio (por rever). Prioridade: Alta se urgente
ou prazo vencido; Media se o prazo é nos próximos 2 dias; Normal no resto. Ordem: prioridade, prazo, criação.
```json
{
 "itens": [
  {
   "referencia": "ERA5",
   "tipo": "Fonte",
   "clienteOuAmbito": "Copernicus ERA5 (via Open-Meteo)",
   "assunto": "Fonte atrasada: 6 dias sem dados",
   "prazo": "2026-12-17",
   "prioridade": "Alta",
   "prioridadeNome": "Alta",
   "estado": "Atrasada",
   "rota": {
    "recurso": "fontes",
    "id": "f998149e-fe19-489b-bfe3-a68e8105229c",
    "caminho": "/api/v1/dados/estado"
   },
   "criadoEm": "2026-12-17T11:55:58.012308Z"
  }
 ],
 "pagina": 1,
 "tamanho": 1,
 "total": 30
}
```

`GET /fila-trabalho/contagem` (`casosETriagem` = Caso + Evento, para o contador do menu)
```json
{
 "total": 30,
 "porTipo": {
  "Proposta": 1,
  "Pagamento": 0,
  "Caso": 23,
  "Evento": 5,
  "Fonte": 1,
  "Relatorio": 0
 },
 "porPrioridade": {
  "Alta": 2,
  "Media": 5,
  "Normal": 23
 },
 "casosETriagem": 28,
 "geradoEm": "2026-12-17T12:11:32.4324055Z"
}
```

### A4 — Agricultores (G, O)
`GET /agricultores?q=&provincia=&estado=Activo|Inactivo&pagina=&tamanho=` (Activo = tem apólice activa; contacto mascarado)
```json
{
 "itens": [
  {
   "id": "85dccec6-1df3-41de-b479-81ff6a2b829e",
   "nome": "[DEMO] Carteira · Ana Mbala",
   "contacto": "******100",
   "provincia": "Huila",
   "provinciaNome": "Huíla",
   "municipio": "Lubango",
   "fazendas": 1,
   "areaHa": 5.0,
   "apolicesActivas": 0,
   "ultimaActividade": "2026-12-17T11:58:03.355803Z",
   "estado": "Inactivo"
  }
 ],
 "pagina": 1,
 "tamanho": 1,
 "total": 21
}
```

`GET /agricultores/{id}` — a resposta de sempre e, a mais, `fazendas` (com parcelas), `apolices`, `eventos` e `casos`.

### A5 — Propostas e apólices (G, O; C só as suas)
`GET /propostas?estado=&produtoId=&provincia=&q=&pagina=&tamanho=`
```json
{
 "itens": [
  {
   "id": "1280170e-4bb3-433f-948d-b71704ae25c8",
   "referencia": "PROP-2026-0006",
   "agricultor": {
    "id": "1ef93cc3-a749-4008-a127-7a3f07170724",
    "nome": "[DEMO] Carteira · Marta Chilombo"
   },
   "fazenda": {
    "id": "9d78ab2e-c996-4d59-a8fa-2212d3c8010f",
    "nome": "Lavra 05"
   },
   "parcela": {
    "id": "f2e00da8-bea0-42ce-a8bf-de6ecc2abc6a",
    "nome": "Parcela 05"
   },
   "provincia": "Huambo",
   "produto": {
    "id": "64635297-0226-494d-9e32-ec904cc335c7",
    "nome": "Seguro Milho Sequeiro · v2",
    "versao": 1
   },
   "capital": 100000.0,
   "premio": 6200.0,
   "vigencia": {
    "inicio": "2026-05-31",
    "fim": "2026-07-29"
   },
   "estado": "PremioPendente",
   "estadoNome": "Prémio pendente",
   "etapas": [
    {
     "codigo": "PropostaAceite",
     "nome": "Proposta aceite",
     "estado": "Pendente",
     "em": null,
     "textoCliente": null,
     "textoStaff": null
    }
   ],
   "criadaEm": "2026-12-17T12:03:52.009479Z",
   "moeda": "AOA"
  }
 ],
 "pagina": 1,
 "tamanho": 1,
 "total": 8
}
```

`GET /apolices?estado=&produtoId=&provincia=&q=&pagina=&tamanho=` — `estadoCobertura` calculado no servidor: `Activa` (prémio confirmado e
vigência começada), `AguardaPremio`, `AguardaInicio`, `Expirada`. Vigência = sementeira + fases do produto (sem fases: +180 dias).
```json
{
 "itens": [
  {
   "id": "3d57fd98-03d8-47b0-8244-4ee9814e65a4",
   "referencia": "AGP-2026-00015",
   "numero": "NS-2026-152206C1",
   "agricultor": {
    "id": "335d39e8-bc67-4cd2-8b2c-366392c05e9a",
    "nome": "[DEMO] Joana Kalandula · Cenário C"
   },
   "fazenda": {
    "id": "c49528aa-464f-45e0-b43f-aa184c93961f",
    "nome": "Lavra Demo C"
   },
   "parcela": {
    "id": "c2211713-d234-4a5d-9c6e-ff2b2f745ff6",
    "nome": "Parcela de milho"
   },
   "provincia": "Huila",
   "produto": {
    "id": "64635297-0226-494d-9e32-ec904cc335c7",
    "nome": "Seguro Milho Sequeiro · v2",
    "versao": 2
   },
   "capital": 500000.0,
   "premio": 27686.4,
   "vigencia": {
    "inicio": "2026-08-19",
    "fim": "2026-10-17"
   },
   "estado": "Activa",
   "estadoNome": "Activa",
   "estadoCobertura": "Expirada",
   "estadoCoberturaNome": "Expirada",
   "etapas": [
    {
     "codigo": "PropostaAceite",
     "nome": "Proposta aceite",
     "estado": "Concluida",
     "em": "2026-08-22T08:00:00Z",
     "textoCliente": null,
     "textoStaff": null
    }
   ],
   "criadaEm": "2026-12-17T11:55:37.641225Z",
   "moeda": "AOA"
  }
 ],
 "pagina": 1,
 "tamanho": 1,
 "total": 15
}
```

### A6 — Cobrança do prémio
`GET /cobrancas?estado=Pendente|Paga|Expirada|Excepcao&provincia=&q=&pagina=&tamanho=` (G, O)
```json
{
 "itens": [
  {
   "id": "1e33c3b1-fc0d-4065-89ff-35212cff34ac",
   "propostaId": "44df59ab-5c2a-4d15-933c-7dfd854a0336",
   "propostaReferencia": "PROP-2026-0004",
   "agricultor": {
    "id": "b28b1a1c-aa64-4fad-bbb4-19d99f3d8de6",
    "nome": "[DEMO] Carteira · Rosa Kalunga"
   },
   "provincia": "CuanzaSul",
   "valor": 6200.0,
   "referenciaPagamento": "500000006",
   "estado": "Pendente",
   "estadoNome": "Pendente",
   "metodo": null,
   "pedidoEm": "2026-12-17T11:55:52.016643Z",
   "confirmadoEm": null,
   "expiraEm": "2027-01-16",
   "moeda": "AOA"
  }
 ],
 "pagina": 1,
 "tamanho": 1,
 "total": 8
}
```

`GET /propostas/{id}/pagamento` (G, O, C dono) — `estado`: PorPedir, Pendente, Paga, Expirada, Excepcao; `referenciaPagamento` de 9 dígitos.
```json
{
 "propostaId": "1280170e-4bb3-433f-948d-b71704ae25c8",
 "propostaReferencia": "PROP-2026-0006",
 "pagamentoId": "90537fd6-9cd7-442d-9dcc-f13d00561cbe",
 "valor": 6200.0,
 "referenciaPagamento": "500000008",
 "metodosDisponiveis": [
  "MulticaixaExpress"
 ],
 "estado": "Pendente",
 "metodo": null,
 "pagoEm": null,
 "simulado": true,
 "moeda": "AOA"
}
```

`POST /propostas/{id}/pagamento/simular` (G, O, C dono; só Development/Staging/Testing) com `Idempotency-Key` — corpo
`{ "metodo": "MulticaixaExpress" | "ReferenciaBancaria" }`; devolve o mesmo formato com `estado: "Paga"`. Nunca cobra duas vezes.

### A7 — Pagamentos de indemnização (`PAY-…`)
Nascem quando um evento fica Aprovado (`AAutorizar`) ou Suspenso com valor (`Excepcao`). Etapas: Calculada → Reservada → Enviada → Recebida.
- `GET /pagamentos?estado=&provincia=&q=&pagina=&tamanho=` (G, O)
- `GET /pagamentos/{id}` (G, O) — com `calculo` (valor observado, limite, regra, versão do produto), `etapas`, `criadoPor`, `decididoPor`,
  `autorizadoPor`, `separacaoFuncoesActiva`, `podeAutorizar` e `motivoNaoPodeAutorizar`.
- `POST /pagamentos/{id}/autorizar` (só G) — quem criou o pagamento (gerou o evento) ou decidiu o evento recebe 403
  `SEPARACAO_DE_FUNCOES` (fica na auditoria). Estado ≠ AAutorizar → 409 `PAGAMENTO_ESTADO_INVALIDO`. Desligável com `Pagamentos:SeparacaoDeFuncoes=false`.
- `POST /pagamentos/{id}/rejeitar` (só G) — `{ "motivo": "…" }` com 5 a 500 caracteres, senão 400 `MOTIVO_OBRIGATORIO`.

```json
{ "id": "…", "referencia": "PAY-004", "agricultor": { "id": "…", "nome": "Rosa Campo" }, "provincia": "Huila",
  "apoliceReferencia": "AGP-2026-00003", "eventoReferencia": "EVT-005", "valor": 250000.0, "estado": "AAutorizar", "estadoNome": "A autorizar",
  "calculo": { "valorObservado": 72, "limite": 90, "unidade": "mm", "valorCalculado": 250000.0,
               "regraAplicada": "Seca, nível 2: chuva até 50 % da normal paga 50 % do capital.", "versaoProduto": 2, "moeda": "AOA" },
  "etapas": [ { "codigo": "Calculada", "estado": "Concluida" }, { "codigo": "Reservada", "estado": "Actual" },
              { "codigo": "Enviada", "estado": "Pendente" }, { "codigo": "Recebida", "estado": "Pendente" } ],
  "criadoPor": "Ana Gestora", "decididoPor": null, "autorizadoPor": null, "separacaoFuncoesActiva": true,
  "podeAutorizar": false, "motivoNaoPodeAutorizar": "Foi quem criou este pagamento: outra pessoa tem de o autorizar.", "moeda": "AOA" }
```

### A8 — Eventos (G, O)
`GET /eventos/sinistros?estado=&consenso=Concordante|Divergente|Preliminar&produtoId=&provincia=&janelaDe=&janelaAte=&q=&pagina=&tamanho=`.
O detalhe e a evidência continuam em `GET /eventos/{id}` e `GET /eventos/{id}/evidencia`.
```json
{
 "itens": [
  {
   "id": "d608fca6-fde3-4f6f-ab82-3d5d3a454373",
   "referencia": "EVT-005",
   "apoliceId": "3b1ad624-7ea2-4dce-9a3d-9c8bb271065d",
   "apoliceReferencia": "AGP-2026-00011",
   "apoliceNumero": "NS-2026-6C3874E5",
   "agricultor": {
    "id": "7aa893ed-5ac4-4450-87b1-1b8add8efa18",
    "nome": "[DEMO] Carteira · Teresa Mussungo"
   },
   "provincia": "Malanje",
   "produto": {
    "id": "64635297-0226-494d-9e32-ec904cc335c7",
    "nome": "Seguro Milho Sequeiro · v2",
    "versao": 2
   },
   "janelaInicio": "2026-11-17",
   "janelaFim": "2026-12-12",
   "chuvaMm": 72.0,
   "normalMm": 180.0,
   "nivel": null,
   "valorCalculado": 1000.0,
   "estado": "EmRevisao",
   "estadoNome": "Em revisão",
   "consenso": null,
   "criadoEm": "2026-12-17T11:55:57.020357Z",
   "moeda": "AOA"
  }
 ],
 "pagina": 1,
 "tamanho": 1,
 "total": 5
}
```

### A9 — Casos
- `POST /casos` com `"rascunho": true` (só C) e `"assuntoCodigo"` (catálogo `assuntoCaso`): fica `Rascunho`, invisível ao staff (404).
- `PUT /casos/{id}` (C dono; só em rascunho, senão 409 `CASO_NAO_E_RASCUNHO`) · `POST /casos/{id}/submeter` (C dono; incompleto → 400 `CASO_INCOMPLETO`).
- `POST /casos/{id}/triagem` (G, O) `{ "classificacao": "…", "prioridade": "Alta" }` → EmAnalise; prazo = submissão + 2/5/10 dias (Alta/Normal/Baixa).
- `POST /casos/{id}/atribuir-missao` (G, O) `{ "inspectorId", "objectivo", "prazo": "AAAA-MM-DD", "parcelaId"? }` → a missão (`MS-…`).
- O detalhe ganha `prazoResposta`, `assuntoCodigo`, `classificacao`, `triadoEm`, `missaoId` e `etapas` (PedidoRecebido, TriagemConcluida,
  MissaoCampo, RelatorioDecisao), cada uma com `textoCliente` e `textoStaff`.

### A10 — Ecrãs compostos
`GET /apolices/{id}/clima?dias=30` (G, O, C dono) — a fonte é sempre a **Principal** da zona (estação; INAMET em empate), nunca uma grelha
(CHIRPS). Dias sem valor válido têm `mm: null` (em falta não é zero). Sem fonte principal: `fonte: null` e `aviso` `SEM_FONTE_PRINCIPAL`.
```json
{
 "apoliceId": "3d57fd98-03d8-47b0-8244-4ee9814e65a4",
 "serie": [
  {
   "data": "2026-12-10",
   "mm": null
  },
  {
   "data": "2026-12-11",
   "mm": null
  }
 ],
 "limite": {
  "valor": 60.0,
  "unidade": "mm",
  "direccao": "abaixo",
  "janelaDias": 30
 },
 "acumulado": 0,
 "diasComDados": 0,
 "diasJanela": 7,
 "fonte": null,
 "ultimaActualizacao": null,
 "aviso": "SEM_FONTE_PRINCIPAL: não há leituras diárias de estação activas nesta província. O índice da campanha usa a referência escrita na apólice."
}
```

`GET /ecras/inicio-agricultor` (C; o staff passa `?agricultorId=`): `saudacao`, `fazenda`, `campanha`, `apolice` (com `estadoCobertura` e vigência),
`proximaAccao` (ConfirmarVisita, PagarPremio, AceitarCondicoes ou SubmeterPedido, com a rota), `chuva30Dias`, `indemnizacao`, `serie`,
`notificacoesPorLer`.

`GET /ecras/inspector-inicio` (I; o staff passa `?inspectorId=`): `missoesAtribuidas`, `atribuidas`, `prioritarias` (prazo nos próximos 2 dias),
`visitasAgendadas`, `proximaVisita`, `rascunhosPorEnviar`, `proximasTarefas`.

### A11 — `GET /dados/estado` (G, O)
Campos novos: `fontesActivas {activas, total, atrasadas[{codigo, nome, atrasoHoras}]}`, `periodosEmFalta`, `qualidadeMediaPct`,
`qualidadePorProvincia` (21, com `abaixoDoLimiar`), `limiarQualidadeMinimoPct` (`Paineis:LimiarQualidadeProvinciaPct`, 80) e `janelaQualidadeDias` (30).
```json
{
 "geradoEm": "2026-12-17T12:11:32.9884674Z",
 "pipeline": [
  "1. receber (lote, pacote, ficheiro, importação em massa, adaptador)"
 ],
 "observacoesPorEstado": {
  "Valida": 300,
  "Suspeita": 0,
  "Rejeitada": 0
 },
 "conflitosPendentes": 0,
 "ultimaCalibracao": null,
 "fontes": [
  {
   "fonteDadosId": "e6cfeeb3-e4a7-428e-8bd3-51cc863b6f93",
   "codigo": "CHIRPS",
   "nome": "CHIRPS v3",
   "papel": "Principal",
   "papelNome": "Principal",
   "estado": "Provisoria",
   "activa": true,
   "ultimaIngestao": null,
   "diasSemDados": null,
   "frescura": "SemDados",
   "saude": "SemDados",
   "saudeNome": "Sem dados",
   "completudePct": 0,
   "locaisComDados": 0,
   "estadoCalibracao": "NuncaCalibrada",
   "motivos": [
    "Sem nenhum valor recebido."
   ]
  }
 ],
 "fontesActivas": {
  "activas": 5,
  "total": 11,
  "atrasadas": [
   {
    "codigo": "CHIRPS",
    "nome": "CHIRPS v3",
    "atrasoHoras": 720
   }
  ]
 },
 "periodosEmFalta": 25,
 "qualidadeMediaPct": 83.3,
 "qualidadePorProvincia": [
  {
   "codigo": "Bengo",
   "nome": "Bengo",
   "pct": null,
   "limiarMinimoPct": 80,
   "abaixoDoLimiar": false
  }
 ],
 "limiarQualidadeMinimoPct": 80,
 "janelaQualidadeDias": 30
}
```

### B — Trabalho de campo (Inspector da missão; outro Inspector → 404)
A `MissaoResponse` ganha `referencia`, `casoId`, `objectivo`, `dataProposta`, `estadoVisita`, `motivoVisita`, `preparadaEm`, `checkIn`,
`estadoRelatorio`, `evidencias` e `passos` (DetalheMissao, PreparacaoVisita, VisitaCampo, Evidencias, Relatorio, Complementos —
cada um PorIniciar, EmCurso ou Concluido).

| Rota | Quem | Corpo / notas |
|---|---|---|
| `POST /missoes/{id}/proposta-visita` | I | `{ "data": "2026-12-20T09:00:00Z", "motivo"? }`; reenviar a data pedida pelo agricultor confirma-a. Notifica o agricultor. |
| `POST /missoes/{id}/visita/responder` | C dono, G, O | `{ "aceitar": true }` → Confirmada · `{ "aceitar": false, "novaData" }` → Reagendada · `{ "aceitar": false, "motivo" }` → Recusada |
| `POST /missoes/{id}/preparacao` | I | `{ "checklist": ["GPS", "Câmara"], "notas"? }` |
| `POST /missoes/{id}/check-in` | I | `{ "latitude", "longitude", "precisaoM"? }` → `{ distanciaM, raioM, foraDoRaio, aviso }`. Fora do raio (500 m, `Campo:RaioCheckInMetros`) é aviso, não bloqueio. Inicia a missão. |
| `POST /missoes/{id}/evidencias` | I | multipart: `ficheiro` (+ `legenda`, `capturadoEm`, `latitude`, `longitude`). JPG/PNG/WebP pelo conteúdo (SVG nunca) → 400 `TIPO_FICHEIRO_INVALIDO`; > 2 MB → 413 `FICHEIRO_DEMASIADO_GRANDE`; 7.º → 409 `LIMITE_ANEXOS`; mesmo ficheiro → 200 com `duplicado: true`; depois do relatório enviado → 409 `ANEXOS_FECHADOS`. |
| `GET /missoes/{id}/evidencias` · `GET …/{anexoId}/conteudo` | I, G, O | bytes com `X-Content-Type-Options: nosniff` e CSP `sandbox` |
| `DELETE /missoes/{id}/evidencias/{anexoId}` | I | até o relatório ser enviado |
| `PUT /missoes/{id}/relatorio` | I | `{ "faseCultura", "extensaoDanosPct" (0–100), "causaProvavel", "observacoes", "recomendacao" }` — rascunho |
| `POST /missoes/{id}/relatorio/enviar` | I | nova versão (1, 2, …); falta causa, extensão ou observações (≥ 20) → 400 `RELATORIO_INCOMPLETO`; conclui a missão |
| `GET /missoes/{id}/relatorio` · `/relatorio/versoes` · `/complementos` | I, G, O | o rascunho só aparece ao Inspector |
| `POST /missoes/{id}/relatorio/revisao` | G, O | `{ "decisao": "Aprovar" }` ou `{ "decisao": "PedirComplemento", "texto": "…" }` |
| `GET /missoes/{id}/contacto` | I | telefone completo só com a missão Atribuida ou EmCurso (senão 403 `CONTACTO_INDISPONIVEL`); fica na auditoria; `Cache-Control: no-store` |
| `GET /sincronizacao/estado` | I | `{ agoraServidor, missoesActivas, rascunhosPorEnviar, operacoesRegistadas, operacoesConcluidas, ultimaOperacao, idempotenciaDias, anexoMaxBytes, anexosMaxPorRecurso, tiposAnexoAceites }` |
| `POST/GET /casos/{id}/anexos` · `GET …/{anexoId}/conteudo` · `DELETE …/{anexoId}` | C dono, G, O | mesmas regras; o agricultor só remove o que carregou; fechado depois de decidido |

Exemplo de `POST /missoes/{id}/check-in`:
```json
{ "em": "2026-12-17T10:00:00Z", "latitude": -14.899, "longitude": 13.5, "precisaoM": 8, "distanciaM": 111, "raioM": 500,
  "foraDoRaio": false, "aviso": null }
```

Exemplo de `GET /missoes/{id}/relatorio` (Gestor, depois de um complemento):
```json
{ "missaoId": "…", "missaoReferencia": "MS-007", "estado": "Enviado", "estadoNome": "Enviado", "rascunho": null,
  "versoes": [ { "versao": 1, "causaProvavel": "Seca prolongada", "extensaoDanosPct": 60, "enviadoEm": "…", "enviadoPor": "Inspector …" },
               { "versao": 2, "complementoId": "…", "enviadoEm": "…" } ],
  "complementos": [ { "versaoRevista": 1, "aprovado": false, "texto": "Falta a área afectada em hectares.", "respondidoEm": "…", "versaoResposta": 2 } ],
  "aprovadoEm": null, "aprovadoPor": null }
```

### C — Área do agricultor e listas de dados (aditivos, I0b)
Todos paginados com `pagina` e `tamanho` (máx. 100) e resposta `{ itens, pagina, tamanho, total }`. Nenhum devolve campos internos
(chaves de idempotência, quem criou/decidiu, notas internas, instruções da missão, NIF, telefone completo).

| Endpoint | Política | Notas |
|---|---|---|
| `GET /parcelas/{id}/zona` | PodeGerirPropriaCarteira (C, G, O) | Zona de cobertura, `podeContratar`, `oQueFalta`, distância à estação e a fonte **Principal** (nunca Grelha nem CHIRPS). Parcela de outro agricultor → 404. Inspector → 403. |
| `GET /apolices/{id}/eventos` | PodeVerDadosProprios | Eventos da apólice com chuva medida, limite (`LimiteEvento`), nível, valor e o pagamento associado. Apólice alheia → 404. |
| `GET /apolices/{id}/pagamentos` | PodeVerDadosProprios | Pagamentos de indemnização da apólice (`PAY-…`): valor, estado, regra aplicada, valor observado e limite; `recebidoEm` só com estado `Recebida`. |
| `GET /visitas?agricultorId=` | PodeVerDadosProprios | Visitas/missões nas parcelas do agricultor: data proposta, estado da visita, `podeResponder` e `responderHref`. O Cliente usa o seu; staff tem de indicar `agricultorId` (sem ele: 400 `AGRICULTOR_OBRIGATORIO`). Cliente com `agricultorId` alheio → 403 `SEM_PERMISSAO`. |
| `GET /backtest` | PodeVerCarteira (G, O) | Trabalhos de backtest, mais recentes primeiro. |
| `GET /calibracao` | PodeVerCarteira (G, O) | Trabalhos de calibração. |
| `GET /ficheiros-dados` | PodeCarregarDados (G, O) | Ficheiros recebidos (hash, nome, contrato, quem, quando, tamanho, uso permitido), sem o conteúdo. |

CORS: `appsettings.json` permite `https://cadelabs-dev.vercel.app` e `https://cadelabs.vercel.app` (preflight testado em `AreaFrontTests`).
No Render a variável `Cors__AllowedOrigins__N` sobrepõe-se: confirmar os dois serviços.

### Adiado
- **B5 `POST /sincronizacao/lote`**: cada escrita de campo já aceita `Idempotency-Key`, por isso o front pode reenviar a fila sem rede uma a uma.
- **C1 escopo regional, C2 preferências da conta, C3 exportação CSV**: não pedidos pelos ecrãs obrigatórios; ficam para depois.

