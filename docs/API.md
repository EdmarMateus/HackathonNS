# API — CADE Labs × NOSSA Seguros

Base: `/api/v1`. JSON em camelCase; os enums vão em texto. Os valores monetários estão em AOA. As datas vêm como `yyyy-MM-dd` e as horas em UTC (ISO 8601). Os exemplos abaixo são **respostas reais** obtidas na validação local (reduzidas a 2–3 itens por lista).

> **Motor único do Anexo A (2026-12-19).** A cotação, a proposta, a apólice e a indemnização seguem `docs/Anexo_A.pdf`. Deixaram de existir o motor por fases/mm, o prémio por níveis, `POST /produtos/{id}/simular-impacto` e `/demo/cenarios/*`. Os exemplos mais abaixo com `fases`, `taxaPremio` ou `niveisIndemnizacao` são históricos. **O contrato em vigor é `docs/openapi.json`**; os pressupostos estão em `docs/PRESSUPOSTOS.md`. Rotas novas: `PUT /parcelas/{id}/geometria` (GeoJSON, ponto ou polígono), `GET /risco/localizacoes`, `GET /risco/acumulacao`, `GET|POST /apolices/{id}/endossos`.

## Cabeçalhos de demonstração

| Cabeçalho | Valores | Efeito |
|---|---|---|
| `X-Demo-Perfil` | `Agricultor` · `FuncionarioNossa` · `Inspector` | Perfil de quem age. Se faltar ou for desconhecido, vale **Sistema**. |
| `X-Demo-Utilizador` | nome, codificado para URL (`Ana%20Lu%C3%ADsa`) | Nome gravado na auditoria, nos casos e em `criadoPor`/`autorizadoPor`. |

**Não é autenticação.** Serve só para registar quem agiu e para demonstrar as regras. As acções de funcionário (publicar uma versão, decidir um caso, autorizar e pagar) devolvem **403** aos perfis `Agricultor` e `Inspector`. O CORS aceita estes cabeçalhos (o preflight foi verificado).

> **Desde o P13:** estes cabeçalhos só funcionam em Development e Testing. Nos outros ambientes, a API exige `Authorization: Bearer <token>`, obtido em `POST /auth/entrar` e renovado em `POST /auth/renovar`. A matriz de acessos por endpoint, os cabeçalhos de segurança, o mascaramento de telefone e NIF e a auditoria de segurança (`GET /auditoria/seguranca`) estão em [`docs/seguranca.md`](seguranca.md).

## Erros

`{"status": <código>, "detail": "<mensagem em português>"}`:
- **400**: regra de negócio ou validação;
- **403**: perfil sem permissão;
- **404**: não encontrado;
- **500**: erro inesperado (registado no log).

## Endpoints

| Método | Rota | Notas |
|---|---|---|
| GET | `/provincias`, `/culturas`, `/estacoes` | Dados de referência |
| GET | `/estacoes/{id}/observacoes?de&ate` | Por omissão, os últimos 60 dias (máximo 366) |
| GET/POST | `/agricultores`, `/agricultores/{id}` | |
| GET/POST | `/fazendas`, `/fazendas/{id}` · `/parcelas`, `/parcelas/{id}` | |
| POST | `/cotacoes` | Prémio, estação mais próxima, distância e aviso de risco de base |
| GET/POST | `/apolices`, `/apolices/{id}` | |
| POST | `/apolices/{id}/pagamento-simulado` | Pagamento do prémio → apólice Activa |
| GET | `/apolices/{id}/explicacao` | `acompanhamento` do período (acumulado, índice, limites, `serieDiaria`), decisão e `indemnizacao` |
| POST | `/apolices/{id}/indemnizacao/pagamento-simulado` | Antigo (P2); segue as mesmas regras de `/indemnizacoes/{id}/confirmar-pagamento-simulado` |
| GET | `/produtos?incluirInactivas=false` | Por omissão, só as versões activas |
| GET | `/produtos/{id}/versoes` | Todas as versões do produto (a mais recente primeiro) |
| POST | `/produtos/{id}/versoes` | Corpo = parâmetros + `motivo` → **201**. Funcionário. Só a partir da versão activa |
| GET | `/casos?estado&tipo&prioridade&agricultorId` | |
| POST | `/casos` | `{agricultorId, apoliceId?, assunto, descricao}`. Agricultor → `Reclamacao`; Funcionário → `Outro`; Inspector → 403 |
| GET | `/casos/{id}` | `contexto` (apólice, avaliações, indemnização, eventos da província) + `linhaDoTempo` + `decisoesPossiveis`. O Agricultor não vê notas internas nem decisões |
| POST | `/casos/{id}/mensagens` | `{texto, visivelAgricultor}` (o Agricultor escreve sempre visível) |
| POST | `/casos/{id}/decisao` | `{tipo, motivo?}`; tipo ∈ `AutorizarPagamento`, `SuspenderPagamento`, `RetomarPagamento`, `ReprocessarAvaliacao`, `PedirInformacao`, `Encerrar`. O motivo é obrigatório em Suspender, PedirInformacao e Encerrar. Funcionário |
| GET | `/indemnizacoes?estado&apoliceId&agricultorId` | |
| POST | `/indemnizacoes/{id}/autorizar` | De `AguardaAutorizacao` → `Autorizada`. Funcionário |
| POST | `/indemnizacoes/{id}/confirmar-pagamento-simulado` | De `Autorizada` → `PagaSimulada`. Idempotente. Funcionário |
| POST | `/indemnizacoes/{id}/suspender` | `{motivo}` (mínimo 5 caracteres; vai na notificação ao agricultor). De `Autorizada`/`AguardaAutorizacao` → `Suspensa`. Funcionário |
| POST | `/indemnizacoes/{id}/retomar` | `Suspensa` → `Autorizada` (se já tinha sido autorizada) ou `AguardaAutorizacao`. Funcionário |
| GET | `/painel/resumo` · `/painel/indicadores?provincia=` | Ver INDICADORES.md |
| GET | `/auditoria?entidade&actor&limit=100` | `actor` pesquisa parte do nome, sem distinguir maiúsculas; `entidade` ∈ Apolice, Produto, Caso, Indemnizacao, Demo |
| GET | `/notificacoes?agricultorId&desde` · POST `/notificacoes/{id}/lida` | |
| GET | `/eventos` · POST `/eventos/inamet/chuva` · POST `/eventos/ggpen/alerta` | Os eventos recalculam as apólices afectadas |
| POST | `/demo/fluxo/{cenario}` · `/demo/carteira` | Cria dados `[DEMO]`. Cenários: `seca`, `excessochuva`, `divergencia`, `semactivacao`, `eventoduplicado`, `falhadedados` |
| DELETE | `/demo` | Apaga **só** os agricultores `[DEMO]` e tudo o que deles depende |

### Estados

- **Indemnização:**
  - `SemDireito`.
  - `Autorizada` (até ao limite automático, por "Sistema, regra automática", ou por um funcionário).
  - `AguardaAutorizacao` (acima do limite; abre um caso `IndemnizacaoAcimaDoLimite` com prioridade Alta).
  - `Suspensa`. Ao retomar, volta a `Autorizada` se já tinha sido autorizada; senão, a `AguardaAutorizacao`.
  - `PagaSimulada`.
  - `Calculada` é um estado legado, tratado como `AguardaAutorizacao`.
- **Caso:**
  - estados `Aberto`, `EmAnalise`, `AguardaInformacao`, `Decidido`, `Concluido`;
  - tipos `DadosInsuficientes` (aberto pelo motor quando uma fase fica suspensa), `IndemnizacaoAcimaDoLimite`, `Reclamacao`, `Outro`.

## Exemplos reais

### GET /produtos (1 de 3)

```json
{
  "id": "b735341a-f35d-4daf-8aba-e100249cc37d",
  "produtoRaizId": "b735341a-f35d-4daf-8aba-e100249cc37d",
  "versao": 1,
  "activo": true,
  "nome": "Seguro Milho Sequeiro",
  "cultura": "Milho",
  "culturaNome": "Milho",
  "taxaPremio": 0.042,
  "margemPercentual": 0.28,
  "impostoPercentual": 0.03,
  "capitalPorHectare": 250000.0,
  "prazoAdesaoDiasAposSementeira": 15,
  "minimoCoberturaDadosPercentual": 0.8,
  "limiteAutorizacaoAutomatica": 1000000.0,
  "motivoAlteracao": null,
  "criadoPor": "Sistema (dados de referência)",
  "criadoEm": "2026-12-12T01:55:19.94001Z",
  "apolicesEmVigor": 5,
  "fases": [
    {
      "id": "e60ca628-aaf6-4af4-975a-c874839ca721",
      "nome": "Fase 1 · Estabelecimento",
      "diaInicio": 0,
      "diaFim": 29,
      "pesoCapital": 0.4,
      "gatilhoMm": 60.0,
      "saidaMm": 20.0
    },
    {
      "id": "aee11ff6-c0e2-488c-bcd0-b943ea672bdf",
      "nome": "Fase 2 · Floração",
      "diaInicio": 30,
      "diaFim": 59,
      "pesoCapital": 0.6,
      "gatilhoMm": 90.0,
      "saidaMm": 30.0
    }
  ]
}
```

### POST /produtos/{id}/simular-impacto

```json
{
  "valido": true,
  "erros": [],
  "premioExemplo": {
    "hectares": 2,
    "capital": 500000.0,
    "actual": {
      "puro": 21000.0,
      "margem": 5880.0,
      "imposto": 806.4,
      "total": 27686.4
    },
    "proposto": {
      "puro": 21000.0,
      "margem": 5880.0,
      "imposto": 806.4,
      "total": 27686.4
    },
    "capitalProposto": 500000
  },
  "impactoApolices": [
    {
      "apoliceId": "432d58e9-e4c5-42dc-98a4-409da1c2360b",
      "numero": "NS-2026-ACA65B90",
      "agricultor": "[DEMO] Mateus Kandimba · Cenário A",
      "estadoApolice": "Encerrada",
      "acumuladoPorFase": [
        {
          "fase": "Fase 1 · Estabelecimento",
          "acumuladoMm": 74.0,
          "diasComDados": 30,
          "diasJanela": 30,
          "estadoActual": "Fechada",
          "estadoProposto": "Fechada"
        },
        {
          "fase": "Fase 2 · Floração",
          "acumuladoMm": 44.0,
          "diasComDados": 30,
          "diasJanela": 30,
          "estadoActual": "Fechada",
          "estadoProposto": "Fechada"
        }
      ],
      "valorActual": 230000.0,
      "valorProposto": 195000.0,
      "variacao": -35000.0
    },
    {
      "apoliceId": "38f3c845-18aa-4ae4-bae9-cd41421b299a",
      "numero": "NS-2026-A272D73C",
      "agricultor": "[DEMO] Carteira · Fazenda Cooperativa Ngola",
      "estadoApolice": "Encerrada",
      "acumuladoPorFase": [
        {
          "fase": "Fase 1 · Estabelecimento",
          "acumuladoMm": 15.0,
          "diasComDados": 30,
          "diasJanela": 30,
          "estadoActual": "Fechada",
          "estadoProposto": "Fechada"
        },
        {
          "fase": "Fase 2 · Floração",
          "acumuladoMm": 40.0,
          "diasComDados": 30,
          "diasJanela": 30,
          "estadoActual": "Fechada",
          "estadoProposto": "Fechada"
        }
      ],
      "valorActual": 2250000.0,
      "valorProposto": 2125000.0,
      "variacao": -125000.0
    }
  ],
  "resumo": {
    "apolices": 12,
    "totalActual": 3080000.0,
    "totalProposto": 2770000.0,
    "variacao": -310000.0
  },
  "aviso": "Simulação: nada foi gravado. As apólices existentes mantêm as condições da versão que contrataram; os novos parâmetros só se aplicam a novas adesões. Os valores usam a chuva real já recebida e só contam fases já decididas (fases abertas ou suspensas valem 0 nos dois lados). O capital de cada apólice não muda."
}
```

### POST /produtos/{id}/simular-impacto (inválido)

```json
{
  "valido": false,
  "erros": [
    "A taxa do prémio tem de estar entre 0 e 0,5 (0% a 50% do capital).",
    "A: o gatilho (20 mm) tem de ser maior que a saída (30 mm).",
    "A soma dos pesos das fases tem de ser 1 (100%). Agora é 0,5."
  ],
  "premioExemplo": null,
  "impactoApolices": [],
  "resumo": null,
  "aviso": "Corrija os erros para ver o impacto. Nada foi gravado."
}
```

### POST /produtos/{id}/versoes → 201

```json
{
  "id": "f2229685-bcb4-44db-a742-4cecb4146843",
  "produtoRaizId": "b735341a-f35d-4daf-8aba-e100249cc37d",
  "versao": 2,
  "activo": true,
  "nome": "Seguro Milho Sequeiro · v2",
  "cultura": "Milho",
  "culturaNome": "Milho",
  "taxaPremio": 0.042,
  "margemPercentual": 0.28,
  "impostoPercentual": 0.03,
  "capitalPorHectare": 250000,
  "prazoAdesaoDiasAposSementeira": 15,
  "minimoCoberturaDadosPercentual": 0.8,
  "limiteAutorizacaoAutomatica": 1000000,
  "motivoAlteracao": "Calibração: gatilho da floração de 90 para 70 mm",
  "criadoPor": "Ana Luísa (NOSSA)",
  "criadoEm": "2026-12-12T01:55:34.4671076Z",
  "apolicesEmVigor": 0,
  "fases": [
    {
      "id": "822d1d91-fb7f-4f78-bc57-cd476bb2c299",
      "nome": "Fase 1 · Estabelecimento",
      "diaInicio": 0,
      "diaFim": 29,
      "pesoCapital": 0.4,
      "gatilhoMm": 60,
      "saidaMm": 20
    },
    {
      "id": "77c2b4ee-6c87-4912-82d5-967297b3c4eb",
      "nome": "Fase 2 · Floração",
      "diaInicio": 30,
      "diaFim": 59,
      "pesoCapital": 0.6,
      "gatilhoMm": 70,
      "saidaMm": 30
    }
  ]
}
```

### GET /casos

```json
[
  {
    "id": "7ee15a2f-0e08-45dc-8246-e3b407d68d64",
    "numero": "PR-0002",
    "tipo": "IndemnizacaoAcimaDoLimite",
    "tipoNome": "Indemnização acima do limite",
    "estado": "Aberto",
    "estadoNome": "Aberto",
    "prioridade": "Alta",
    "origem": "Sistema",
    "assunto": "Autorizar 2 250 000 AOA · apólice NS-2026-A272D73C",
    "agricultor": {
      "id": "a4e62c08-4f31-45ed-be6a-98b6f8ae75b2",
      "nome": "[DEMO] Carteira · Fazenda Cooperativa Ngola"
    },
    "apoliceId": "38f3c845-18aa-4ae4-bae9-cd41421b299a",
    "apoliceNumero": "NS-2026-A272D73C",
    "criadoEm": "2026-12-12T01:55:31.37899Z"
  },
  {
    "id": "3133a4c9-bae8-40f5-9a0e-47ade2ce70d9",
    "numero": "PR-0001",
    "tipo": "DadosInsuficientes",
    "tipoNome": "Dados insuficientes",
    "estado": "Aberto",
    "estadoNome": "Aberto",
    "prioridade": "Normal",
    "origem": "Sistema",
    "assunto": "Dados de chuva insuficientes · Fase 2 · Floração",
    "agricultor": {
      "id": "3f840182-5415-4c36-b7f9-0498141bd901",
      "nome": "[DEMO] Joana Kalandula · Cenário C"
    },
    "apoliceId": "df1b2764-f3cb-4752-a705-4654280259f8",
    "apoliceNumero": "NS-2026-DFC4269B",
    "criadoEm": "2026-12-12T01:55:27.558036Z"
  }
]
```

### GET /casos/{id} (acima do limite, antes da decisão)

```json
{
  "id": "7ee15a2f-0e08-45dc-8246-e3b407d68d64",
  "numero": "PR-0002",
  "tipo": "IndemnizacaoAcimaDoLimite",
  "tipoNome": "Indemnização acima do limite",
  "estado": "Aberto",
  "estadoNome": "Aberto",
  "prioridade": "Alta",
  "origem": "Sistema",
  "assunto": "Autorizar 2 250 000 AOA · apólice NS-2026-A272D73C",
  "descricao": "A indemnização calculada (2 250 000 AOA) é maior que o limite de autorização automática do produto (1 000 000 AOA). Um funcionário tem de autorizar ou suspender o pagamento. O valor vem do índice de chuva e não pode ser alterado. Fase 1 · Estabelecimento: choveu 15 mm (15 litros por metro quadrado), abaixo de 60 mm → 1 000 000 AOA. Fase 2 · Floração: choveu 40 mm (40 litros por metro quadrado), abaixo de 90 mm → 1 250 000 AOA. Total a receber: 2 250 000 AOA.",
  "agricultor": {
    "id": "a4e62c08-4f31-45ed-be6a-98b6f8ae75b2",
    "nome": "[DEMO] Carteira · Fazenda Cooperativa Ngola"
  },
  "apoliceId": "38f3c845-18aa-4ae4-bae9-cd41421b299a",
  "apoliceNumero": "NS-2026-A272D73C",
  "criadoEm": "2026-12-12T01:55:31.37899Z",
  "contexto": {
    "apolice": {
      "id": "38f3c845-18aa-4ae4-bae9-cd41421b299a",
      "numero": "NS-2026-A272D73C",
      "parcelaId": "490513a6-d819-4f04-9dc0-2bbc971897cc",
      "produtoId": "b735341a-f35d-4daf-8aba-e100249cc37d",
      "estacaoId": "77de4262-49b0-484d-a0e7-24f42cf0a0ba",
      "capital": 2500000.0,
      "dataSementeira": "2026-08-04",
      "estado": "Encerrada",
      "estadoNome": "Encerrada",
      "motivoRecusa": null,
      "premioPuro": 105000.0,
      "margem": 29400.0,
      "imposto": 4032.0,
      "premioTotal": 138432.0,
      "dataAdesao": "2026-08-07",
      "dataActivacao": "2026-08-07"
    },
    "avaliacoes": [
      {
        "faseId": "e60ca628-aaf6-4af4-975a-c874839ca721",
        "nome": "Fase 1 · Estabelecimento",
        "dataInicio": "2026-08-04",
        "dataFim": "2026-09-02",
        "pesoCapital": 0.4,
        "valorMaximo": 1000000.0,
        "gatilhoMm": 60.0,
        "saidaMm": 20.0,
        "acumuladoMm": 15.0,
        "diasComDados": 30,
        "diasJanela": 30,
        "estado": "Fechada",
        "estadoNome": "Fechada",
        "severidade": 1.0,
        "valorCalculado": 1000000.0,
        "explicacao": "Choveu só 15 mm (15 litros por metro quadrado), igual ou abaixo de 20 mm: seca grave. Recebe o máximo da fase: 1 000 000 AOA.",
        "mensagemSimples": "Choveu 15 mm em 30 dias — 15 litros por metro quadrado. Para esta fase precisávamos de pelo menos 60 mm: choveu muito pouco, foi seca grave. Por isso recebe 1 000 000 AOA desta fase.",
        "passoResumo": "Fase 1 · Estabelecimento: choveu 15 mm; saída 20 → severidade 1 → 2 500 000 × 40% × 1 = 1 000 000 AOA",
        "passos": [
          "Janela: 04/08/2026 a 02/09/2026 (30 dias). Dias com dados: 30 de 30.",
          "Chuva acumulada na estação INAMET Huambo: 15 mm = 15 litros por metro quadrado."
        ],
        "leituras": [
          {
            "data": "2026-08-04",
            "milimetros": 0.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-08-05",
            "milimetros": 2.0,
            "fonte": "Simulada"
          }
        ],
        "serieDiaria": [
          {
            "data": "2026-08-04",
            "mm": 0.0,
            "acumuladoMm": 0.0
          },
          {
            "data": "2026-08-05",
            "mm": 2.0,
            "acumuladoMm": 2.0
          }
        ]
      },
      {
        "faseId": "aee11ff6-c0e2-488c-bcd0-b943ea672bdf",
        "nome": "Fase 2 · Floração",
        "dataInicio": "2026-09-03",
        "dataFim": "2026-10-02",
        "pesoCapital": 0.6,
        "valorMaximo": 1500000.0,
        "gatilhoMm": 90.0,
        "saidaMm": 30.0,
        "acumuladoMm": 40.0,
        "diasComDados": 30,
        "diasJanela": 30,
        "estado": "Fechada",
        "estadoNome": "Fechada",
        "severidade": 0.8333,
        "valorCalculado": 1250000.0,
        "explicacao": "Choveu 40 mm (40 litros por metro quadrado), abaixo do gatilho de 90 mm. Recebe 1 250 000 AOA.",
        "mensagemSimples": "Choveu 40 mm em 30 dias — 40 litros por metro quadrado. Para esta fase precisávamos de pelo menos 90 mm: choveu menos de metade. Por isso recebe 1 250 000 AOA desta fase.",
        "passoResumo": "Fase 2 · Floração: choveu 40 mm; gatilho 90, saída 30 → severidade (90−40)/(90−30)=0,83 → 2 500 000 × 60% × 0,83 = 1 250 000 AOA",
        "passos": [
          "Janela: 03/09/2026 a 02/10/2026 (30 dias). Dias com dados: 30 de 30.",
          "Chuva acumulada na estação INAMET Huambo: 40 mm = 40 litros por metro quadrado."
        ],
        "leituras": [
          {
            "data": "2026-09-03",
            "milimetros": 0.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-09-04",
            "milimetros": 4.0,
            "fonte": "Simulada"
          }
        ],
        "serieDiaria": [
          {
            "data": "2026-09-03",
            "mm": 0.0,
            "acumuladoMm": 0.0
          },
          {
            "data": "2026-09-04",
            "mm": 4.0,
            "acumuladoMm": 4.0
          }
        ]
      }
    ],
    "indemnizacao": {
      "id": "802e78e8-bf8e-4970-ab2a-2e313da30cbe",
      "valorCalculado": 2250000.0,
      "estado": "AguardaAutorizacao",
      "estadoNome": "A aguardar autorização",
      "explicacao": "Fase 1 · Estabelecimento: choveu 15 mm (15 litros por metro quadrado), abaixo de 60 mm → 1 000 000 AOA. Fase 2 · Floração: choveu 40 mm (40 litros por metro quadrado), abaixo de 90 mm → 1 250 000 AOA. Total a receber: 2 250 000 AOA.",
      "calculadaEm": "2026-12-12T01:55:31.348559Z",
      "autorizadoPor": null,
      "autorizadoEm": null,
      "pagoEm": null
    },
    "eventosRelacionados": []
  },
  "linhaDoTempo": [
    {
      "id": "bffbac4e-a92f-4083-8470-10f760e05ea4",
      "autor": "Motor paramétrico",
      "perfil": "Sistema",
      "texto": "Processo PR-0002 aberto: Autorizar 2 250 000 AOA · apólice NS-2026-A272D73C",
      "visivelAgricultor": true,
      "tipo": "Criacao",
      "em": "2026-12-12T01:55:31.379209Z"
    }
  ],
  "decisoesPossiveis": [
    {
      "tipo": "AutorizarPagamento",
      "rotulo": "Autorizar pagamento",
      "exigeMotivo": false
    },
    {
      "tipo": "SuspenderPagamento",
      "rotulo": "Suspender pagamento",
      "exigeMotivo": true
    }
  ]
}
```

### POST /casos/{id}/decisao (AutorizarPagamento)

```json
{
  "id": "7ee15a2f-0e08-45dc-8246-e3b407d68d64",
  "numero": "PR-0002",
  "tipo": "IndemnizacaoAcimaDoLimite",
  "tipoNome": "Indemnização acima do limite",
  "estado": "Decidido",
  "estadoNome": "Decidido",
  "prioridade": "Alta",
  "origem": "Sistema",
  "assunto": "Autorizar 2 250 000 AOA · apólice NS-2026-A272D73C",
  "descricao": "A indemnização calculada (2 250 000 AOA) é maior que o limite de autorização automática do produto (1 000 000 AOA). Um funcionário tem de autorizar ou suspender o pagamento. O valor vem do índice de chuva e não pode ser alterado. Fase 1 · Estabelecimento: choveu 15 mm (15 litros por metro quadrado), abaixo de 60 mm → 1 000 000 AOA. Fase 2 · Floração: choveu 40 mm (40 litros por metro quadrado), abaixo de 90 mm → 1 250 000 AOA. Total a receber: 2 250 000 AOA.",
  "agricultor": {
    "id": "a4e62c08-4f31-45ed-be6a-98b6f8ae75b2",
    "nome": "[DEMO] Carteira · Fazenda Cooperativa Ngola"
  },
  "apoliceId": "38f3c845-18aa-4ae4-bae9-cd41421b299a",
  "apoliceNumero": "NS-2026-A272D73C",
  "criadoEm": "2026-12-12T01:55:31.37899Z",
  "contexto": {
    "apolice": {
      "id": "38f3c845-18aa-4ae4-bae9-cd41421b299a",
      "numero": "NS-2026-A272D73C",
      "parcelaId": "490513a6-d819-4f04-9dc0-2bbc971897cc",
      "produtoId": "b735341a-f35d-4daf-8aba-e100249cc37d",
      "estacaoId": "77de4262-49b0-484d-a0e7-24f42cf0a0ba",
      "capital": 2500000.0,
      "dataSementeira": "2026-08-04",
      "estado": "Encerrada",
      "estadoNome": "Encerrada",
      "motivoRecusa": null,
      "premioPuro": 105000.0,
      "margem": 29400.0,
      "imposto": 4032.0,
      "premioTotal": 138432.0,
      "dataAdesao": "2026-08-07",
      "dataActivacao": "2026-08-07"
    },
    "avaliacoes": [
      {
        "faseId": "e60ca628-aaf6-4af4-975a-c874839ca721",
        "nome": "Fase 1 · Estabelecimento",
        "dataInicio": "2026-08-04",
        "dataFim": "2026-09-02",
        "pesoCapital": 0.4,
        "valorMaximo": 1000000.0,
        "gatilhoMm": 60.0,
        "saidaMm": 20.0,
        "acumuladoMm": 15.0,
        "diasComDados": 30,
        "diasJanela": 30,
        "estado": "Fechada",
        "estadoNome": "Fechada",
        "severidade": 1.0,
        "valorCalculado": 1000000.0,
        "explicacao": "Choveu só 15 mm (15 litros por metro quadrado), igual ou abaixo de 20 mm: seca grave. Recebe o máximo da fase: 1 000 000 AOA.",
        "mensagemSimples": "Choveu 15 mm em 30 dias — 15 litros por metro quadrado. Para esta fase precisávamos de pelo menos 60 mm: choveu muito pouco, foi seca grave. Por isso recebe 1 000 000 AOA desta fase.",
        "passoResumo": "Fase 1 · Estabelecimento: choveu 15 mm; saída 20 → severidade 1 → 2 500 000 × 40% × 1 = 1 000 000 AOA",
        "passos": [
          "Janela: 04/08/2026 a 02/09/2026 (30 dias). Dias com dados: 30 de 30.",
          "Chuva acumulada na estação INAMET Huambo: 15 mm = 15 litros por metro quadrado.",
          "Gatilho 60 mm (abaixo disto começa a pagar); saída 20 mm (igual ou abaixo disto paga o máximo).",
          "15 ≤ 20 → severidade 100%",
          "Valor = capital 2 500 000 × peso 40% × severidade 100% = 1 000 000 AOA"
        ],
        "leituras": [
          {
            "data": "2026-08-04",
            "milimetros": 0.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-08-05",
            "milimetros": 2.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-08-06",
            "milimetros": 0.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-08-07",
            "milimetros": 0.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-08-08",
            "milimetros": 2.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-08-09",
            "milimetros": 0.0,
            "fonte": "Simulada"
          }
        ],
        "serieDiaria": [
          {
            "data": "2026-08-04",
            "mm": 0.0,
            "acumuladoMm": 0.0
          },
          {
            "data": "2026-08-05",
            "mm": 2.0,
            "acumuladoMm": 2.0
          },
          {
            "data": "2026-08-06",
            "mm": 0.0,
            "acumuladoMm": 2.0
          },
          {
            "data": "2026-08-07",
            "mm": 0.0,
            "acumuladoMm": 2.0
          },
          {
            "data": "2026-08-08",
            "mm": 2.0,
            "acumuladoMm": 4.0
          },
          {
            "data": "2026-08-09",
            "mm": 0.0,
            "acumuladoMm": 4.0
          }
        ]
      },
      {
        "faseId": "aee11ff6-c0e2-488c-bcd0-b943ea672bdf",
        "nome": "Fase 2 · Floração",
        "dataInicio": "2026-09-03",
        "dataFim": "2026-10-02",
        "pesoCapital": 0.6,
        "valorMaximo": 1500000.0,
        "gatilhoMm": 90.0,
        "saidaMm": 30.0,
        "acumuladoMm": 40.0,
        "diasComDados": 30,
        "diasJanela": 30,
        "estado": "Fechada",
        "estadoNome": "Fechada",
        "severidade": 0.8333,
        "valorCalculado": 1250000.0,
        "explicacao": "Choveu 40 mm (40 litros por metro quadrado), abaixo do gatilho de 90 mm. Recebe 1 250 000 AOA.",
        "mensagemSimples": "Choveu 40 mm em 30 dias — 40 litros por metro quadrado. Para esta fase precisávamos de pelo menos 90 mm: choveu menos de metade. Por isso recebe 1 250 000 AOA desta fase.",
        "passoResumo": "Fase 2 · Floração: choveu 40 mm; gatilho 90, saída 30 → severidade (90−40)/(90−30)=0,83 → 2 500 000 × 60% × 0,83 = 1 250 000 AOA",
        "passos": [
          "Janela: 03/09/2026 a 02/10/2026 (30 dias). Dias com dados: 30 de 30.",
          "Chuva acumulada na estação INAMET Huambo: 40 mm = 40 litros por metro quadrado.",
          "Gatilho 90 mm (abaixo disto começa a pagar); saída 30 mm (igual ou abaixo disto paga o máximo).",
          "Severidade = (90 − 40) ÷ (90 − 30) = 50 ÷ 60 = 83,33%",
          "Valor = capital 2 500 000 × peso 60% × severidade 83,33% = 1 250 000 AOA"
        ],
        "leituras": [
          {
            "data": "2026-09-03",
            "milimetros": 0.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-09-04",
            "milimetros": 4.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-09-05",
            "milimetros": 0.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-09-06",
            "milimetros": 0.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-09-07",
            "milimetros": 4.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-09-08",
            "milimetros": 0.0,
            "fonte": "Simulada"
          }
        ],
        "serieDiaria": [
          {
            "data": "2026-09-03",
            "mm": 0.0,
            "acumuladoMm": 0.0
          },
          {
            "data": "2026-09-04",
            "mm": 4.0,
            "acumuladoMm": 4.0
          },
          {
            "data": "2026-09-05",
            "mm": 0.0,
            "acumuladoMm": 4.0
          },
          {
            "data": "2026-09-06",
            "mm": 0.0,
            "acumuladoMm": 4.0
          },
          {
            "data": "2026-09-07",
            "mm": 4.0,
            "acumuladoMm": 8.0
          },
          {
            "data": "2026-09-08",
            "mm": 0.0,
            "acumuladoMm": 8.0
          }
        ]
      }
    ],
    "indemnizacao": {
      "id": "802e78e8-bf8e-4970-ab2a-2e313da30cbe",
      "valorCalculado": 2250000.0,
      "estado": "Autorizada",
      "estadoNome": "Autorizada",
      "explicacao": "Fase 1 · Estabelecimento: choveu 15 mm (15 litros por metro quadrado), abaixo de 60 mm → 1 000 000 AOA. Fase 2 · Floração: choveu 40 mm (40 litros por metro quadrado), abaixo de 90 mm → 1 250 000 AOA. Total a receber: 2 250 000 AOA.",
      "calculadaEm": "2026-12-12T01:55:31.348559Z",
      "autorizadoPor": "Ana Luísa (NOSSA)",
      "autorizadoEm": "2026-12-12T01:55:35.6463865Z",
      "pagoEm": null
    },
    "eventosRelacionados": []
  },
  "linhaDoTempo": [
    {
      "id": "bffbac4e-a92f-4083-8470-10f760e05ea4",
      "autor": "Motor paramétrico",
      "perfil": "Sistema",
      "texto": "Processo PR-0002 aberto: Autorizar 2 250 000 AOA · apólice NS-2026-A272D73C",
      "visivelAgricultor": true,
      "tipo": "Criacao",
      "em": "2026-12-12T01:55:31.379209Z"
    },
    {
      "id": "e937b697-f428-41b1-8844-a47afa516904",
      "autor": "Ana Luísa (NOSSA)",
      "perfil": "FuncionarioNossa",
      "texto": "Suspender pagamento. Pagamento suspenso. Motivo: Confirmar o NIB da cooperativa.",
      "visivelAgricultor": true,
      "tipo": "Decisao",
      "em": "2026-12-12T01:55:35.453718Z"
    },
    {
      "id": "305d8e10-ccd4-4d87-bc9a-cd74f30c47c1",
      "autor": "Ana Luísa (NOSSA)",
      "perfil": "FuncionarioNossa",
      "texto": "Retomar pagamento. Pagamento retomado.",
      "visivelAgricultor": true,
      "tipo": "Decisao",
      "em": "2026-12-12T01:55:35.580729Z"
    },
    {
      "id": "21df7aae-c431-4b8a-ab15-7963cabe8228",
      "autor": "Motor paramétrico",
      "perfil": "Sistema",
      "texto": "Pagamento de 2 250 000 AOA autorizado por Ana Luísa (NOSSA).",
      "visivelAgricultor": true,
      "tipo": "Sistema",
      "em": "2026-12-12T01:55:35.649198Z"
    },
    {
      "id": "3bc31104-91c0-4ace-8d44-fec60f265e7c",
      "autor": "Ana Luísa (NOSSA)",
      "perfil": "FuncionarioNossa",
      "texto": "Autorizar pagamento. Pagamento de 2 250 000 AOA autorizado.",
      "visivelAgricultor": true,
      "tipo": "Decisao",
      "em": "2026-12-12T01:55:35.692826Z"
    }
  ],
  "decisoesPossiveis": [
    {
      "tipo": "SuspenderPagamento",
      "rotulo": "Suspender pagamento",
      "exigeMotivo": true
    },
    {
      "tipo": "PedirInformacao",
      "rotulo": "Pedir informação ao agricultor",
      "exigeMotivo": true
    },
    {
      "tipo": "Encerrar",
      "rotulo": "Encerrar caso",
      "exigeMotivo": true
    }
  ]
}
```

### 403

```json
{
  "status": 403,
  "detail": "Só um funcionário da NOSSA pode decidir processos."
}
```

### 400

```json
{
  "status": 400,
  "detail": "A decisão \"Suspender pagamento\" exige um motivo."
}
```

### POST /indemnizacoes/{id}/confirmar-pagamento-simulado

```json
{
  "id": "802e78e8-bf8e-4970-ab2a-2e313da30cbe",
  "apolice": {
    "id": "38f3c845-18aa-4ae4-bae9-cd41421b299a",
    "numero": "NS-2026-A272D73C"
  },
  "agricultor": {
    "id": "a4e62c08-4f31-45ed-be6a-98b6f8ae75b2",
    "nome": "[DEMO] Carteira · Fazenda Cooperativa Ngola"
  },
  "valorCalculado": 2250000.0,
  "estado": "PagaSimulada",
  "estadoNome": "Paga (simulação)",
  "autorizadoPor": "Ana Luísa (NOSSA)",
  "autorizadoEm": "2026-12-12T01:55:35.646386Z",
  "pagoEm": "2026-12-12T01:55:35.8663686Z",
  "explicacao": "Fase 1 · Estabelecimento: choveu 15 mm (15 litros por metro quadrado), abaixo de 60 mm → 1 000 000 AOA. Fase 2 · Floração: choveu 40 mm (40 litros por metro quadrado), abaixo de 90 mm → 1 250 000 AOA. Total a receber: 2 250 000 AOA.",
  "calculadaEm": "2026-12-12T01:55:31.348559Z"
}
```

### GET /indemnizacoes

```json
[
  {
    "id": "c3e5f56b-fb02-48f9-b3fe-31a63490608c",
    "apolice": {
      "id": "6f4d6214-35e0-4608-b189-296d40a9e3d6",
      "numero": "NS-2026-7FB9663F"
    },
    "agricultor": {
      "id": "38f96f3f-84ab-451d-85ed-017b989ddeca",
      "nome": "[DEMO] Carteira · António Kiala"
    },
    "valorCalculado": 0.0,
    "estado": "SemDireito",
    "estadoNome": "Sem direito",
    "autorizadoPor": null,
    "autorizadoEm": null,
    "pagoEm": null,
    "explicacao": "Choveu o suficiente em todas as fases. Fase 1 · Estabelecimento: choveu 62 mm (62 litros por metro quadrado), acima de 60 mm → 0 AOA. Fase 2 · Floração: choveu 95 mm (95 litros por metro quadrado), acima de 90 mm → 0 AOA. O seguro só paga quando a chuva fica abaixo do gatilho, por isso não há indemnização.",
    "calculadaEm": "2026-12-12T01:55:33.288793Z"
  },
  {
    "id": "b183a026-bc17-44e8-9478-3ea3c8fab95c",
    "apolice": {
      "id": "0928b8cd-eea7-4a32-a7f9-a3146e9c03f5",
      "numero": "NS-2026-3F8423C0"
    },
    "agricultor": {
      "id": "9e1cbef4-a9ef-4b49-9bde-66cd3f8092cf",
      "nome": "[DEMO] Carteira · Pedro Muachissengue"
    },
    "valorCalculado": 0.0,
    "estado": "SemDireito",
    "estadoNome": "Sem direito",
    "autorizadoPor": null,
    "autorizadoEm": null,
    "pagoEm": null,
    "explicacao": "Choveu o suficiente em todas as fases. Fase 1 · Estabelecimento: choveu 70 mm (70 litros por metro quadrado), acima de 60 mm → 0 AOA. Fase 2 · Floração: choveu 100 mm (100 litros por metro quadrado), acima de 90 mm → 0 AOA. O seguro só paga quando a chuva fica abaixo do gatilho, por isso não há indemnização.",
    "calculadaEm": "2026-12-12T01:55:32.483625Z"
  }
]
```

### GET /painel/indicadores

```json
{
  "referencia": {
    "data": "2026-12-12",
    "provincia": null,
    "provinciaNome": null,
    "janelaClimaDe": "2026-11-12",
    "janelaClimaAte": "2026-12-11",
    "nota": "Valores em AOA. Prémios recebidos e indemnizações pagas são simulados. Prémios e indemnizações nunca se somam."
  },
  "carteira": {
    "agricultoresUnicos": 13,
    "fazendas": 13,
    "parcelas": 13,
    "apolicesPorEstado": {
      "Cotada": 0,
      "AguardaPagamento": 1,
      "Activa": 5,
      "Recusada": 1,
      "Encerrada": 7
    },
    "capitalSegurado": 2375000.0,
    "premiosEmitidos": 456825.6,
    "premiosRecebidosSimulados": 442982.4
  },
  "sinistros": {
    "apolicesAvaliadas": 7,
    "apolicesComIndemnizacao": 4,
    "taxaIndemnizacao": 0.5714,
    "indemnizacoesCalculadas": 3080000.0,
    "autorizadas": 680000.0,
    "pagasSimuladas": 150000.0,
    "aguardaAutorizacao": 2250000.0,
    "suspensas": 0,
    "sinistralidade": 6.7422
  },
  "clima": {
    "estacoes": [
      {
        "id": "11ac9438-8ae5-433c-ab7d-bf022e8966d1",
        "nome": "INAMET Benguela",
        "provincia": "Benguela",
        "ultimaLeitura": "2026-12-11",
        "diasComDadosJanelaActual": 30,
        "diasJanela": 30,
        "qualidade": "Boa"
      },
      {
        "id": "77de4262-49b0-484d-a0e7-24f42cf0a0ba",
        "nome": "INAMET Huambo",
        "provincia": "Huambo",
        "ultimaLeitura": "2026-12-11",
        "diasComDadosJanelaActual": 25,
        "diasJanela": 30,
        "qualidade": "Boa"
      },
      {
        "id": "a05219b7-e44e-4443-8cb3-1010a5a455e5",
        "nome": "INAMET Lubango",
        "provincia": "Huila",
        "ultimaLeitura": "2026-12-11",
        "diasComDadosJanelaActual": 30,
        "diasJanela": 30,
        "qualidade": "Boa"
      }
    ],
    "alertasGgpenActivos": 0
  },
  "casos": {
    "abertos": 2,
    "porTipo": {
      "DadosInsuficientes": 1,
      "IndemnizacaoAcimaDoLimite": 1,
      "Reclamacao": 0,
      "Outro": 0
    }
  },
  "porProvincia": [
    {
      "provincia": "Huila",
      "provinciaNome": "Huíla",
      "agricultores": 4,
      "apolices": 4,
      "capital": 500000.0,
      "indemnizacoes": 680000.0
    },
    {
      "provincia": "Huambo",
      "provinciaNome": "Huambo",
      "agricultores": 3,
      "apolices": 3,
      "capital": 500000.0,
      "indemnizacoes": 2250000.0
    },
    {
      "provincia": "Benguela",
      "provinciaNome": "Benguela",
      "agricultores": 2,
      "apolices": 2,
      "capital": 500000.0,
      "indemnizacoes": 150000.0
    }
  ],
  "formulas": {
    "sinistralidade": "Sinistralidade = indemnizações calculadas (AOA, todas as que têm valor > 0) ÷ prémios emitidos (AOA, com imposto).",
    "taxaIndemnizacao": "Taxa de indemnização = apólices com indemnização > 0 ÷ apólices avaliadas (encerradas).",
    "capitalSegurado": "Capital segurado = soma do capital das apólices activas (exposição em vigor).",
    "qualidadeDados": "Qualidade de dados = dias com leitura nos últimos 30 dias ÷ 30: Boa ≥ 80%, Fraca ≥ 50%, Insuficiente < 50%."
  }
}
```

### GET /estacoes/{id}/observacoes

```json
[
  {
    "data": "2026-12-02",
    "milimetros": 0.0,
    "fonte": "Simulada"
  },
  {
    "data": "2026-12-03",
    "milimetros": 4.0,
    "fonte": "Simulada"
  },
  {
    "data": "2026-12-04",
    "milimetros": 0.0,
    "fonte": "Simulada"
  }
]
```

### GET /auditoria

```json
[
  {
    "id": "29cd3650-1417-4934-9f9d-dd939a313c9f",
    "em": "2026-12-12T01:55:37.514251Z",
    "perfil": "Agricultor",
    "actor": "Mateus Kandimba",
    "accao": "CriarCaso",
    "entidade": "Caso",
    "entidadeId": "9e99eb10-607b-480e-ae84-18822eacee74",
    "detalhe": "PR-0003 (Reclamacao) aberto: Quando recebo o dinheiro?"
  },
  {
    "id": "55a32b73-9c88-4151-bdfe-9515ea925a49",
    "em": "2026-12-12T01:55:37.273635Z",
    "perfil": "FuncionarioNossa",
    "actor": "Ana Luísa (NOSSA)",
    "accao": "DecisaoCaso",
    "entidade": "Caso",
    "entidadeId": "3133a4c9-bae8-40f5-9a0e-47ade2ce70d9",
    "detalhe": "PR-0001: Encerrar caso. Processo encerrado. Motivo: Dados completos; decisão emitida pelo motor."
  },
  {
    "id": "1ba18afc-7200-4700-908a-e41070cc4ba6",
    "em": "2026-12-12T01:55:36.884016Z",
    "perfil": "Sistema",
    "actor": "Sistema, regra automática",
    "accao": "CalcularIndemnizacao",
    "entidade": "Indemnizacao",
    "entidadeId": "6b5f0cca-9ade-4e47-9647-dc4376333985",
    "detalhe": "Apólice NS-2026-DFC4269B: 35 000 AOA → Autorizada (≤ limite de 1 000 000 AOA, regra automática)."
  }
]
```

### GET /apolices/{id}/explicacao (só a fase 2, 3 últimos pontos da série)

```json
{
  "apolice": {
    "id": "432d58e9-e4c5-42dc-98a4-409da1c2360b",
    "numero": "NS-2026-ACA65B90",
    "parcelaId": "33049d38-0bff-48b9-b3c3-5f5ef584621f",
    "produtoId": "b735341a-f35d-4daf-8aba-e100249cc37d",
    "estacaoId": "a05219b7-e44e-4443-8cb3-1010a5a455e5",
    "capital": 500000.0,
    "dataSementeira": "2026-10-13",
    "estado": "Encerrada",
    "estadoNome": "Encerrada",
    "motivoRecusa": null,
    "premioPuro": 21000.0,
    "margem": 5880.0,
    "imposto": 806.4,
    "premioTotal": 27686.4,
    "dataAdesao": "2026-10-16",
    "dataActivacao": "2026-10-16"
  },
  "produto": {
    "id": "b735341a-f35d-4daf-8aba-e100249cc37d",
    "nome": "Seguro Milho Sequeiro",
    "taxaPremio": 0.042,
    "capitalPorHectare": 250000.0
  },
  "estacao": {
    "id": "a05219b7-e44e-4443-8cb3-1010a5a455e5",
    "nome": "INAMET Lubango",
    "provincia": "Huila",
    "provinciaNome": "Huíla",
    "latitude": -14.9177,
    "longitude": 13.4925,
    "fonte": "Inamet"
  },
  "premio": {
    "puro": 21000.0,
    "margem": 5880.0,
    "imposto": 806.4,
    "total": 27686.4,
    "passos": [
      "Prémio puro: capital 500 000 × 4,2% = 21 000 AOA",
      "Margem: 21 000 × 28% = 5 880 AOA",
      "Imposto: (21 000 + 5 880) × 3% = 806,40 AOA"
    ]
  },
  "fases": [
    {
      "faseId": "aee11ff6-c0e2-488c-bcd0-b943ea672bdf",
      "nome": "Fase 2 · Floração",
      "dataInicio": "2026-11-12",
      "dataFim": "2026-12-11",
      "pesoCapital": 0.6,
      "valorMaximo": 300000.0,
      "gatilhoMm": 90.0,
      "saidaMm": 30.0,
      "acumuladoMm": 44.0,
      "diasComDados": 30,
      "diasJanela": 30,
      "estado": "Fechada",
      "estadoNome": "Fechada",
      "severidade": 0.7667,
      "valorCalculado": 230000.0,
      "explicacao": "Choveu 44 mm (44 litros por metro quadrado), abaixo do gatilho de 90 mm. Recebe 230 000 AOA.",
      "mensagemSimples": "Choveu 44 mm em 30 dias — 44 litros por metro quadrado. Para esta fase precisávamos de pelo menos 90 mm: choveu menos de metade. Por isso recebe 230 000 AOA desta fase.",
      "passoResumo": "Fase 2 · Floração: choveu 44 mm; gatilho 90, saída 30 → severidade (90−44)/(90−30)=0,77 → 500 000 × 60% × 0,77 = 230 000 AOA",
      "passos": [
        "Janela: 12/11/2026 a 11/12/2026 (30 dias). Dias com dados: 30 de 30.",
        "Chuva acumulada na estação INAMET Lubango: 44 mm = 44 litros por metro quadrado.",
        "Gatilho 90 mm (abaixo disto começa a pagar); saída 30 mm (igual ou abaixo disto paga o máximo)."
      ],
      "leituras": [
        {
          "data": "2026-11-12",
          "milimetros": 0.0,
          "fonte": "Simulada"
        },
        {
          "data": "2026-11-13",
          "milimetros": 0.0,
          "fonte": "Simulada"
        },
        {
          "data": "2026-11-14",
          "milimetros": 0.0,
          "fonte": "Simulada"
        }
      ],
      "serieDiaria": [
        {
          "data": "2026-12-09",
          "mm": 0.0,
          "acumuladoMm": 36.0
        },
        {
          "data": "2026-12-10",
          "mm": 8.0,
          "acumuladoMm": 44.0
        },
        {
          "data": "2026-12-11",
          "mm": 0.0,
          "acumuladoMm": 44.0
        }
      ]
    }
  ],
  "decisao": {
    "estado": "ComIndemnizacao",
    "titulo": "Vai receber 230 000 AOA",
    "valor": 230000.0,
    "mensagem": "Fase 1 · Estabelecimento: choveu 74 mm (74 litros por metro quadrado), acima de 60 mm → 0 AOA. Fase 2 · Floração: choveu 44 mm (44 litros por metro quadrado), abaixo de 90 mm → 230 000 AOA. Total a receber: 230 000 AOA. Pagamento autorizado automaticamente (valor até 1 000 000 AOA).",
    "passos": [
      "Fase 1 · Estabelecimento: choveu 74 mm; gatilho 60 → choveu o suficiente, severidade 0 → 0 AOA",
      "Fase 2 · Floração: choveu 44 mm; gatilho 90, saída 30 → severidade (90−44)/(90−30)=0,77 → 500 000 × 60% × 0,77 = 230 000 AOA",
      "Total: 0 + 230 000 = 230 000 AOA"
    ],
    "indemnizacao": {
      "id": "4c0c7177-3e36-4e36-9dbf-46119210b18b",
      "valorCalculado": 230000.0,
      "estado": "Autorizada",
      "estadoNome": "Autorizada",
      "explicacao": "Fase 1 · Estabelecimento: choveu 74 mm (74 litros por metro quadrado), acima de 60 mm → 0 AOA. Fase 2 · Floração: choveu 44 mm (44 litros por metro quadrado), abaixo de 90 mm → 230 000 AOA. Total a receber: 230 000 AOA.",
      "calculadaEm": "2026-12-12T01:55:27.142035Z",
      "autorizadoPor": "Sistema, regra automática",
      "autorizadoEm": "2026-12-12T01:55:27.142149Z",
      "pagoEm": null
    }
  },
  "fontes": [
    {
      "fonte": "Simulada",
      "papel": "Decide o pagamento",
      "quantidade": 60,
      "descricao": "60 leituras diárias de chuva da estação INAMET Lubango (simuladas para a demonstração, no lugar do INAMET)."
    },
    {
      "fonte": "GGPEN",
      "papel": "Só aviso",
      "quantidade": 0,
      "descricao": "0 alertas de seca para Huíla. Não mudam o pagamento."
    }
  ],
  "linhaTempo": [
    {
      "quando": "2026-10-13T17:00:00Z",
      "tipo": "Chuva",
      "fonte": "Simulada",
      "descricao": "13/10/2026: 0 mm (0 litros por metro quadrado)."
    },
    {
      "quando": "2026-10-14T17:00:00Z",
      "tipo": "Chuva",
      "fonte": "Simulada",
      "descricao": "14/10/2026: 0 mm (0 litros por metro quadrado)."
    },
    {
      "quando": "2026-10-15T17:00:00Z",
      "tipo": "Chuva",
      "fonte": "Simulada",
      "descricao": "15/10/2026: 5 mm (5 litros por metro quadrado)."
    }
  ],
  "indemnizacao": {
    "id": "4c0c7177-3e36-4e36-9dbf-46119210b18b",
    "valorCalculado": 230000.0,
    "estado": "Autorizada",
    "estadoNome": "Autorizada",
    "explicacao": "Fase 1 · Estabelecimento: choveu 74 mm (74 litros por metro quadrado), acima de 60 mm → 0 AOA. Fase 2 · Floração: choveu 44 mm (44 litros por metro quadrado), abaixo de 90 mm → 230 000 AOA. Total a receber: 230 000 AOA.",
    "calculadaEm": "2026-12-12T01:55:27.142035Z",
    "autorizadoPor": "Sistema, regra automática",
    "autorizadoEm": "2026-12-12T01:55:27.142149Z",
    "pagoEm": null
  }
}
```

### POST /demo/carteira

```json
{
  "apolices": 12,
  "mensagem": "Carteira [DEMO] recriada. Veja GET /api/v1/painel/indicadores, GET /api/v1/indemnizacoes e GET /api/v1/casos.",
  "itens": [
    {
      "codigo": "01",
      "agricultor": "[DEMO] Carteira · Ana Mbala",
      "provincia": "Huíla",
      "apoliceId": "b652abe8-b530-4ef7-bea3-c53c8c7a5542",
      "numero": "NS-2026-0FF67C48",
      "estado": "Encerrada",
      "capital": 750000.0,
      "indemnizacao": 450000.0,
      "estadoIndemnizacao": "Autorizada",
      "nota": "Campanha anterior com seca nas duas fases → 450 000 AOA, autorizada automaticamente (abaixo do limite)."
    },
    {
      "codigo": "02",
      "agricultor": "[DEMO] Carteira · Domingos Kassoma",
      "provincia": "Huíla",
      "apoliceId": "8b9b5b87-4812-43f5-9495-f3ad5dab1277",
      "numero": "NS-2026-B67526B4",
      "estado": "Recusada",
      "capital": 0,
      "indemnizacao": null,
      "estadoIndemnizacao": null,
      "nota": "Mandioca: sem produto de seguro → pedido recusado."
    },
    {
      "codigo": "03",
      "agricultor": "[DEMO] Carteira · Luísa Tchikanha",
      "provincia": "Huíla",
      "apoliceId": "484e4cf3-8e44-4445-81c6-2dbf7754ed24",
      "numero": "NS-2026-23A174D8",
      "estado": "AguardaPagamento",
      "capital": 250000.0,
      "indemnizacao": null,
      "estadoIndemnizacao": null,
      "nota": "Pedido aceite, a aguardar o pagamento do prémio."
    }
  ]
}
```

### POST /casos (Agricultor)

```json
{
  "id": "9e99eb10-607b-480e-ae84-18822eacee74",
  "numero": "PR-0003",
  "tipo": "Reclamacao",
  "tipoNome": "Reclamação",
  "estado": "Aberto",
  "estadoNome": "Aberto",
  "prioridade": "Normal",
  "origem": "Agricultor",
  "assunto": "Quando recebo o dinheiro?",
  "descricao": "A aplicação diz que vou receber 230 000 AOA. Quando chega?",
  "agricultor": {
    "id": "2f862199-0a80-4974-a259-097f14c12dbc",
    "nome": "[DEMO] Mateus Kandimba · Cenário A"
  },
  "apoliceId": "432d58e9-e4c5-42dc-98a4-409da1c2360b",
  "apoliceNumero": "NS-2026-ACA65B90",
  "criadoEm": "2026-12-12T01:55:37.513971Z",
  "contexto": {
    "apolice": {
      "id": "432d58e9-e4c5-42dc-98a4-409da1c2360b",
      "numero": "NS-2026-ACA65B90",
      "parcelaId": "33049d38-0bff-48b9-b3c3-5f5ef584621f",
      "produtoId": "b735341a-f35d-4daf-8aba-e100249cc37d",
      "estacaoId": "a05219b7-e44e-4443-8cb3-1010a5a455e5",
      "capital": 500000.0,
      "dataSementeira": "2026-10-13",
      "estado": "Encerrada",
      "estadoNome": "Encerrada",
      "motivoRecusa": null,
      "premioPuro": 21000.0,
      "margem": 5880.0,
      "imposto": 806.4,
      "premioTotal": 27686.4,
      "dataAdesao": "2026-10-16",
      "dataActivacao": "2026-10-16"
    },
    "avaliacoes": [
      {
        "faseId": "e60ca628-aaf6-4af4-975a-c874839ca721",
        "nome": "Fase 1 · Estabelecimento",
        "dataInicio": "2026-10-13",
        "dataFim": "2026-11-11",
        "pesoCapital": 0.4,
        "valorMaximo": 200000.0,
        "gatilhoMm": 60.0,
        "saidaMm": 20.0,
        "acumuladoMm": 74.0,
        "diasComDados": 30,
        "diasJanela": 30,
        "estado": "Fechada",
        "estadoNome": "Fechada",
        "severidade": 0.0,
        "valorCalculado": 0.0,
        "explicacao": "Choveu 74 mm (74 litros por metro quadrado), acima do gatilho de 60 mm, sem perda indemnizável.",
        "mensagemSimples": "Choveu 74 mm em 30 dias — 74 litros por metro quadrado. Para esta fase precisávamos de pelo menos 60 mm: choveu o suficiente, por isso esta fase não paga.",
        "passoResumo": "Fase 1 · Estabelecimento: choveu 74 mm; gatilho 60 → choveu o suficiente, severidade 0 → 0 AOA",
        "passos": [
          "Janela: 13/10/2026 a 11/11/2026 (30 dias). Dias com dados: 30 de 30.",
          "Chuva acumulada na estação INAMET Lubango: 74 mm = 74 litros por metro quadrado."
        ],
        "leituras": [
          {
            "data": "2026-10-13",
            "milimetros": 0.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-10-14",
            "milimetros": 0.0,
            "fonte": "Simulada"
          }
        ],
        "serieDiaria": [
          {
            "data": "2026-10-13",
            "mm": 0.0,
            "acumuladoMm": 0.0
          },
          {
            "data": "2026-10-14",
            "mm": 0.0,
            "acumuladoMm": 0.0
          }
        ]
      },
      {
        "faseId": "aee11ff6-c0e2-488c-bcd0-b943ea672bdf",
        "nome": "Fase 2 · Floração",
        "dataInicio": "2026-11-12",
        "dataFim": "2026-12-11",
        "pesoCapital": 0.6,
        "valorMaximo": 300000.0,
        "gatilhoMm": 90.0,
        "saidaMm": 30.0,
        "acumuladoMm": 44.0,
        "diasComDados": 30,
        "diasJanela": 30,
        "estado": "Fechada",
        "estadoNome": "Fechada",
        "severidade": 0.7667,
        "valorCalculado": 230000.0,
        "explicacao": "Choveu 44 mm (44 litros por metro quadrado), abaixo do gatilho de 90 mm. Recebe 230 000 AOA.",
        "mensagemSimples": "Choveu 44 mm em 30 dias — 44 litros por metro quadrado. Para esta fase precisávamos de pelo menos 90 mm: choveu menos de metade. Por isso recebe 230 000 AOA desta fase.",
        "passoResumo": "Fase 2 · Floração: choveu 44 mm; gatilho 90, saída 30 → severidade (90−44)/(90−30)=0,77 → 500 000 × 60% × 0,77 = 230 000 AOA",
        "passos": [
          "Janela: 12/11/2026 a 11/12/2026 (30 dias). Dias com dados: 30 de 30.",
          "Chuva acumulada na estação INAMET Lubango: 44 mm = 44 litros por metro quadrado."
        ],
        "leituras": [
          {
            "data": "2026-11-12",
            "milimetros": 0.0,
            "fonte": "Simulada"
          },
          {
            "data": "2026-11-13",
            "milimetros": 0.0,
            "fonte": "Simulada"
          }
        ],
        "serieDiaria": [
          {
            "data": "2026-11-12",
            "mm": 0.0,
            "acumuladoMm": 0.0
          },
          {
            "data": "2026-11-13",
            "mm": 0.0,
            "acumuladoMm": 0.0
          }
        ]
      }
    ],
    "indemnizacao": {
      "id": "4c0c7177-3e36-4e36-9dbf-46119210b18b",
      "valorCalculado": 230000.0,
      "estado": "Autorizada",
      "estadoNome": "Autorizada",
      "explicacao": "Fase 1 · Estabelecimento: choveu 74 mm (74 litros por metro quadrado), acima de 60 mm → 0 AOA. Fase 2 · Floração: choveu 44 mm (44 litros por metro quadrado), abaixo de 90 mm → 230 000 AOA. Total a receber: 230 000 AOA.",
      "calculadaEm": "2026-12-12T01:55:27.142035Z",
      "autorizadoPor": "Sistema, regra automática",
      "autorizadoEm": "2026-12-12T01:55:27.142149Z",
      "pagoEm": null
    },
    "eventosRelacionados": [
      {
        "id": "9d2908ed-0056-4a13-afb2-6a5408ac9fcb",
        "fonte": "Inamet",
        "tipo": "ChuvaDiaria",
        "provincia": "Huila",
        "descricao": "Chuva diária · INAMET Lubango · 2026-10-11",
        "payloadJson": "{\"estacaoId\":\"a05219b7-e44e-4443-8cb3-1010a5a455e5\",\"estacao\":\"INAMET Lubango\",\"data\":\"2026-10-11\",\"milimetros\":1,\"fonte\":\"Inamet\"}",
        "recebidoEm": "2026-12-12T01:55:37.098228Z"
      },
      {
        "id": "40f802c3-a532-4697-85ca-066d322bdaba",
        "fonte": "Inamet",
        "tipo": "ChuvaDiaria",
        "provincia": "Huila",
        "descricao": "Chuva diária · INAMET Lubango · 2026-10-10",
        "payloadJson": "{\"estacaoId\":\"a05219b7-e44e-4443-8cb3-1010a5a455e5\",\"estacao\":\"INAMET Lubango\",\"data\":\"2026-10-10\",\"milimetros\":1,\"fonte\":\"Inamet\"}",
        "recebidoEm": "2026-12-12T01:55:37.050441Z"
      }
    ]
  },
  "linhaDoTempo": [
    {
      "id": "e0d6baab-f472-4c63-83f2-ebaa0923483a",
      "autor": "Mateus Kandimba",
      "perfil": "Agricultor",
      "texto": "Processo PR-0003 aberto: Quando recebo o dinheiro?",
      "visivelAgricultor": true,
      "tipo": "Criacao",
      "em": "2026-12-12T01:55:37.514146Z"
    },
    {
      "id": "68bd1f1f-fcbe-4afa-a41c-a9cb54021349",
      "autor": "Mateus Kandimba",
      "perfil": "Agricultor",
      "texto": "A aplicação diz que vou receber 230 000 AOA. Quando chega?",
      "visivelAgricultor": true,
      "tipo": "Mensagem",
      "em": "2026-12-12T01:55:37.514332Z"
    }
  ],
  "decisoesPossiveis": []
}
```


## P5 · Área com unidade, culturas por parcela, fonte de chuva e catálogos

Todos os campos novos são **opcionais nos pedidos**; os clientes antigos (`areaHectares`, `cultura`) continuam a funcionar.

### Área

Pedido (fazenda e parcela, POST e PUT): `"area": { "valor": 2.5, "unidade": "km2" }` (`ha`, `m2`, `km2`; também aceita "m²", "km²", "hectares"). Sem `area`, usa `areaHectares` (= ha).

Resposta: `areaHectares` (como antes, agora com 4 casas), `areaHa` (igual) e
```json
"areaOriginal": { "valor": 0.05, "unidade": "km2", "sigla": "km²", "hectares": 5, "texto": "0,05 km² = 5 ha" }
```
Erros 400: "A área deve ser maior que zero.", "A área é demasiado pequena: … dá menos de 0,0001 ha (1 m²).", "A área não pode passar 100000 ha (1000 km²). Confirme o valor e a unidade."

### Fazendas e parcelas

| Método | Rota | Notas |
|---|---|---|
| PUT | `/fazendas/{id}` | nome, área, localização. A área não pode ficar abaixo da soma das parcelas ("A área nova (… ha) é menor que a soma das parcelas (… ha).") |
| POST | `/parcelas` | `{ fazendaId, nome, area, culturas: [{cultura, percentagemArea}], campanha? }`. Sem `culturas`, usa `cultura` = 100%. |
| PUT | `/parcelas/{id}` | nome e área |
| GET | `/parcelas/{id}/culturas?campanha=2026/2027` | culturas da campanha |
| PUT | `/parcelas/{id}/culturas` | `{ campanha?, culturas: [...] }` substitui a lista; não deixa retirar uma cultura que já tenha apólice |

`ParcelaResponse` ganha `campanha`, `percentagemLivre` e `culturas[]`: `{ id, cultura, culturaNome, campanha, percentagemArea, areaHa, areaOriginal, temApolice }`.

Erros 400 (texto exacto): "A soma das percentagens é 110%: não pode passar 100% da parcela.", "Feijão aparece mais de uma vez. Cada cultura só pode estar uma vez por campanha.", "Esta parcela já tem 3 culturas nesta campanha (o máximo é 3).", "Feijão: a percentagem da área tem de estar entre 0 e 100.", "Feijão já tem apólice nesta campanha e não pode ser retirada da parcela."

Exemplo real (P5, API local):
```
POST /parcelas {"area":{"valor":3,"unidade":"ha"},"culturas":[{"cultura":"Milho","percentagemArea":60},{"cultura":"Feijao","percentagemArea":40}]}
→ 201 culturas: Milho 60% (1,8 ha) · Feijão 40% (1,2 ha) · campanha 2026/2027
```

### Cotação e apólice

Pedido: `{ parcelaId, dataSementeira, capital?, parcelaCulturaId?, cultura? }`. Sem cultura, usa a de maior área da campanha.

`CotacaoResponse` ganha:
```json
"fonteChuva": { "tipo": "ESTACAO", "id": "…", "codigo": "…", "nome": "INAMET Lubango", "distanciaKm": 7.5,
                "precisao": "exacta", "descricao": "estação INAMET Lubango, a 7 km", "demo": false,
                "regiaoCodigo": "R6", "regiaoNome": "Centro-Sul" },
"regiao": { "codigo": "R6", "nome": "Centro-Sul", "inicioEpoca": "16/09", "fimEpoca": "13/05", "nota": "a confirmar com o INAMET" },
"cultura": "Feijao", "culturaNome": "Feijão", "parcelaCulturaId": "…", "percentagemArea": 40,
"areaSeguradaHa": 1.2, "areaSegurada": { … }, "campanha": "2026/2027"
```
`tipo` = `ESTACAO` ou `CHIRPS_GRADE` (célula de 0,05°; `descricao` "grelha de satélite CHIRPS, célula de cerca de 5 km (centro da célula a 4 km)"). `precisao: "aproximada"` quando a lavra não tem GPS (usa-se o centro da província). `estacao`/`distanciaEstacaoKm` continuam a vir (a célula vem como `estacao`).

As fases (`fases[]` da cotação, do produto e da explicação) ganham `indice` (`AcumuladaMm`/`Cdd`/`Spi`), `indiceNome`, `unidadeIndice` e, na explicação, `valorIndice`. **Em CDD, `gatilhoMm` e `saidaMm` são dias.**

`ApoliceResponse` ganha `parcelaCulturaId`, `cultura`, `culturaNome`, `fonteTipo`, `distanciaFonteKm`, `localizacaoAproximada`, `regiaoCodigo`.

Novos motivos de recusa:
- "Não conseguimos medir a chuva da sua lavra (…)": só quando não há estação no raio **e** a grelha está desligada.
- "A sementeira a 20/06/2027 está fora da época chuvosa da região Sudeste (R7), que vai de 20/09/2027 a 12/05/2028 (aceitamos até 15 dias antes ou depois). …"

### Estações e chuva

| Método | Rota | Notas |
|---|---|---|
| GET | `/estacoes?provincia=Cuando&tipo=CHIRPS_GRADE` | `EstacaoResponse` ganha `codigo`, `tipo`, `demo`, `simulada`, `regiaoCodigo`, `regiaoNome` |
| POST | `/estacoes/importar` | `text/csv` (ou JSON `{ "csv": "…" }`), cabeçalho `codigo,nome,provincia,latitude,longitude,fonte`; `,` ou `;`; linhas `#` ignoradas. Modelo em `docs/estacoes-template.csv`. Só funcionários (403 para Agricultor/Inspector). Resposta `{ lidas, criadas, actualizadas, erros: [{linha, motivo}], nota }`. |
| POST | `/eventos/inamet/chuva` | aceita também `{ "fonteTipo": "CHIRPS_GRADE", "fonteId": "CHIRPS:-15.175:19.625", "data", "milimetros" }` (ou `fonteTipo: "ESTACAO"` com o código ou o id). Idempotente por (fonte, data): repetir actualiza e devolve `eventoNovo: false`, sem segunda notificação. |

Exemplo real do importador:
```
lidas 3, criadas 1, erros: [{linha 3, "Província desconhecida: \"Atlantida\". Use uma das 21 (ex.: Huíla, Cuando, Moxico Leste)."},
                             {linha 4, "Coordenadas fora de Angola."}]
```

### GGPEN e casos

`POST /eventos/ggpen/alerta` não muda nenhum valor. Os casos das apólices cuja cobertura contém a data do alerta recebem a evidência e sobem a prioridade. `CasoDetalhe` ganha `motivoPrioridade` (ex.: "Alerta GGPEN de 03/09/2026 em Huíla"), `evidenciasGgpen[]` e `notaGgpen`.

### Catálogos (`/referencias/catalogos/…`)

`provincias` (21, com capital, coordenadas aproximadas, província antiga e região; versão "AO-2024-21"), `regioes` (R1–R7 com janelas "a confirmar"), `culturas` (com o produto activo, se houver), `unidades-area`, `indices`. `GET /provincias` devolve agora as 21.

## P2 · Fontes substituíveis (contrato, adaptadores, papéis, calibração)

Guia completo: [`substituir-fonte.md`](substituir-fonte.md). Esquema: `Backend/docs/contratos/observacao_v1.json`.

| Método | Rota | Notas |
|---|---|---|
| POST | `/observacoes/importar` | CSV ou JSON `observacao_v1` (multipart `ficheiro`, `text/csv` ou `application/json`). Validação por esquema e depois pelas regras; tudo ou nada; idempotente |
| GET | `/observacoes?localId&inicio&fim` | Inclui `milimetrosCalibrados` e `hashBruto` |
| POST | `/fontes/{id}/ingerir?localId&inicio&fim` | Ingestão pelo adaptador da fonte (`TipoAdapter`), ex.: `FonteSimulada` |
| GET | `/fontes/{id}/comparacao?contra&regiao&inicio&fim` | Por pêntada: mm A, mm B, diferença; resumo com viés médio, correlação e pêntadas em falta |
| PUT | `/atribuicoes/{id}/papel` | `{ "papel": "Principal\|Confirmacao\|Contingencia\|Sombra\|Desactivada", "motivo": "…" }`; auditado |
| GET | `/consenso?provincia&localId&inicio&fim` | Valor por pêntada, a fonte que decidiu e as outras (confirmação/sombra) com a diferença |
| GET | `/contratos/{nome}` | Esquema JSON do contrato (`application/schema+json`) |

Códigos novos: `ESQUEMA_INVALIDO`, `DATA_INVALIDA`, `CONTRATO_DESCONHECIDO`, `CONTRATO_EM_FALTA`, `COLUNAS_EM_FALTA`, `ADAPTADOR_DESCONHECIDO`, `ADAPTADOR_EM_FALTA`, `LOCAL_DIFERENTE`, `LOCAL_FORA_DE_ANGOLA`, `GRANULARIDADE_DIFERENTE_DA_FONTE`, `PAPEL_INVALIDO`, `ATRIBUICAO_DUPLICADA`, `MESMA_FONTE`, `PERIODO_LONGO_DEMAIS`, `REGIAO_INVALIDA`.

## P1d · Onboarding de uma fonte nova (lotes, mapeamentos, gate)

Guia do dia: [`fonte-no-dia.md`](fonte-no-dia.md). Nenhuma rota conhece o nome da fonte nem o formato: tudo vem do mapeamento.

| Método | Rota | Notas |
|---|---|---|
| POST | `/fontes` | `{ "codigo", "nome", "tipo": "Estacao\|Grelha\|Reanalise", "resolucaoTemporal"?, "licenca"? }` → 201, Quarentena, papel Sombra |
| POST | `/lotes?fonteId=&nome=` | Ficheiro bruto (multipart `ficheiro` + `fonteId`, ou corpo). Guarda o original com sha256; lote `EmQuarentena`. O mesmo ficheiro devolve o mesmo lote (200) |
| GET | `/lotes?fonteId=` · `/lotes/{id}` | Lista; um lote com o último relatório |
| POST | `/lotes/{id}/inspeccionar` | Formato, separador, colunas prováveis, datas (e se são ambíguas), locais, unidade provável, códigos de falta suspeitos, duplicados, saltos, negativos e acima do tecto; cria o mapeamento proposto (Rascunho) e a lista `porConfirmar` |
| GET | `/mapeamentos?fonteId=` · `/mapeamentos/{id}` | Versões do mapeamento |
| PUT | `/mapeamentos/{id}` | `{ "config": {…}, "formato"?, "estado"?, "motivo" }` → 201 com a versão seguinte (a anterior não muda) |
| POST | `/lotes/{id}/validar?mapeamentoId=` | Em seco: relatório (contagens, exemplos, completude por local) sem escrever observações. Sem erros → `Validado` |
| POST | `/lotes/{id}/aceitar?mapeamentoId=` | Escreve as observações `observacao_v1` ligadas ao lote; fonte em Sombra nas províncias dos locais; estações novas `PorValidar` |
| POST | `/lotes/{id}/reverter` | `{ "motivo" }`: apaga só as observações do lote; o original fica |
| POST | `/lotes/{id}/rejeitar` | `{ "motivo" }` (lotes não aceites) |
| GET | `/locais-observacao?estado=PorValidar` | Estações novas por confirmar |
| POST | `/locais-observacao/{id}/confirmar` | `{ "motivo", "latitude"?, "longitude"?, "provincia"? }` |
| POST | `/fontes/{id}/margens?contra&regiao&inicio&fim` | Corre a comparação e grava uma `MargemErroFonte` (Proposta): viés, EAM, RMSE, correlação, N, completude, método. Contra estações: erro; contra outra fonte estimada: discordância |
| GET | `/fontes/{id}/margens` | Margens gravadas |
| PUT | `/atribuicoes/{id}/papel` | Sair de Sombra para Principal/Contingencia/Confirmacao passa pelo **gate**: `margemErroFonteId` (ou a última da região) contra os 5 parâmetros `FONTE_GATE_*`. Guarda o Id da margem; fonte passa a Provisória |
| GET | `/parametros` · `/parametros/{codigo}` | Parâmetros actuariais (valor, estado Ilustrativo/Provisorio/Calibrado/Oficial, versão, validade) |
| PUT | `/parametros/{codigo}` | `{ "valor"?, "estado"?, …, "motivo" }`: sobe a versão; auditado |
| POST | `/camadas?nome=&origem=` | GeoJSON (Polygon/MultiPolygon, ordem `[lon, lat]`) guardado com hash |
| GET | `/camadas` · `/camadas/{id}/contem?latitude&longitude` | Ponto dentro? (fronteira conta como dentro; buraco é fora) |
| GET | `/parcelas/{id}/limites?camadaId=` | Valida o ponto da parcela (coordenadas da fazenda) contra a camada |

Enums novos (cada um com o seu GET em `/api/v1/{nome}`): `estadolote`, `formatomapeamento`, `estadomapeamento`, `estadolocalobservacao`, `escopoparametro`, `estadoparametro`, `referenciamargem`, `estadomargem`.

Códigos novos: `FICHEIRO_GRANDE_DEMAIS`, `MAPEAMENTO_INVALIDO`, `MAPEAMENTO_EM_FALTA`, `MAPEAMENTO_DE_OUTRA_FONTE`, `CODIFICACAO_INVALIDA`, `LOTE_NAO_VALIDADO`, `LOTE_COM_ERROS`, `LOTE_NAO_ACEITE`, `LOTE_ACEITE`, `LOTE_REJEITADO`, `FONTE_DUPLICADA`, `FONTE_INVALIDA`, `MOTIVO_OBRIGATORIO`, `MARGEM_EM_FALTA`, `MARGEM_DE_OUTRA_REGIAO`, `MARGEM_DE_OUTRA_FONTE`, `PARAMETRO_EM_FALTA`, `GATE_NAO_CUMPRIDO`, `GEOJSON_INVALIDO`, `GEOJSON_SEM_POLIGONOS`, `SEM_COORDENADAS`, `COORDENADAS_INCOMPLETAS`. No relatório (por linha, com exemplos): `VALOR_NEGATIVO`, `ACIMA_DO_TETO`, `VALOR_ILEGIVEL`, `DATA_ILEGIVEL`, `DIA_INEXISTENTE`, `DIA_REPETIDO`, `DIA_REPETIDO_COM_VALOR_DIFERENTE`, `ACUMULADO_DECRESCENTE`, `DIA_INCOMPLETO`, `ESTACAO_SEM_COORDENADAS`, `LOCAL_FORA_DE_ANGOLA`, `LOCAL_FORA_DA_PROVINCIA`, `LOCAIS_NO_MESMO_PONTO`, `ESTACAO_NOVA_POR_VALIDAR`, `SALTO_IMPROVAVEL`, `UNIDADE_SUSPEITA`, `LACUNAS`.

---

## Noite 2026-12-16 (feature/noite-fluxo) — endpoints novos ou alterados

Só o que mudou nesta noite. **Os exemplos foram montados a partir dos testes automáticos** (`Noite*Tests`): não são capturas de um servidor. Os ids estão encurtados. Erros em ProblemDetails; os 409 trazem `codigo`. Perfis: Cliente (só os seus dados), Gestor, Operador. Políticas em `Api/Seguranca/Politicas.cs`.

### Alterados (campo novo `avisos`)

| Endpoint | Perfil | O que muda |
|---|---|---|
| `POST /cotacoes` | Cliente, Gestor, Operador | `avisos: ["PARAMETRO_ILUSTRATIVO: CARREGAMENTO_TOTAL_PCT (…) é um valor ilustrativo, ainda não confirmado pela NOSSA.", …]` (não grava nada) |
| `POST /produtos/{id}/versoes` | Gestor | Pedido aceita `motivosParametros: { "CODIGO": "motivo" }` (opcional; sem ele vale o `motivo` da publicação). Resposta com `avisos`. Erro novo 400 `PARAMETRO_ILUSTRATIVO_SEM_MOTIVO` (só se o motivo ficar vazio) |
| `POST /apolices`, `GET /apolices`, `GET /apolices/{id}` | como antes | `avisos` vindos da fotografia das regras (`SnapshotRegrasJson`) |
| `POST /eventos/inamet/chuva` | Gestor, Operador | `avisos` dos parâmetros que decidem o evento |
| `GET /notificacoes…` | como antes | campo `preVisualizacao` (título + 1.ª frase, sem montantes) |

### POST /propostas — Cliente, Gestor, Operador
```json
{ "parcelaId": "7c1e…", "dataSementeira": "2026-11-01", "capital": 200000 }
```
201
```json
{ "id": "a41f…", "estado": "Cotada", "estadoNome": "Cotada", "campanha": "2026/2027", "produtoVersao": 1, "capital": 200000.00,
  "premioTotal": 18200.00, "premioPassos": ["…"], "cotadaEm": "2026-11-02", "expiraEm": "2026-11-17", "condicoesAceitesEm": null,
  "pagamento": null, "apoliceId": null, "condicoes": "Capital seguro 200 000,00 AOA; prémio 18 200,00 AOA; …",
  "avisos": ["PARAMETRO_ILUSTRATIVO: CAPITAL_MAX_AOA (v1) estava Ilustrativo na emissão, …"] }
```
Erros: 400 `PROPOSTA_NAO_ELEGIVEL` (motivos em `errors.elegibilidade`), 400 `CAPITAL_FORA_DOS_LIMITES`, 400 `PARAMETRO_EM_FALTA`, 409 `PRODUTO_NAO_PUBLICADO`, 409 `APOLICE_SOBREPOSTA` (mesma parcela, campanha e cultura), 404 parcela de outro cliente.

### GET /propostas · GET /propostas/{id} — Cliente (só as suas), Gestor, Operador
200: lista ou uma `PropostaResponse` (como acima). 404 se não existir ou não for do cliente.

### POST /propostas/{id}/aceitar — Cliente, Gestor, Operador
```json
{ "aceitoCondicoes": true }
```
200: `PropostaResponse` com `estado: "Aceite"` e `condicoesAceitesEm`. Não cobra nada. Repetir devolve o mesmo. Avisa a equipa da NOSSA (`GET /notificacoes-equipa` e fila de trabalho) para enviar um inspector.
Erros: 400 `CONDICOES_NAO_ACEITES`, 409 `COTACAO_EXPIRADA` (a proposta fica `Expirada`: peça nova proposta), 409 `PROPOSTA_ESTADO_INVALIDO`.

### POST /propostas/{id}/vistoria — Gestor, Operador
```json
{ "inspectorId": "5b0c…", "dataLimite": "2026-11-20", "instrucoes": "Opcional" }
```
Cria a missão do Inspector para validar a proposta aceite. 200: `PropostaResponse` com `vistoria: { estado, estadoNome, missaoId, missaoReferencia, inspectorNome, dataLimite, dataVisita, estadoVisita, visitadaEm, podeResponder }` (o Cliente não recebe `inspectorNome`).
`estado`: `PorAtribuir` → `PorMarcar` → `DataProposta` → `Marcada` → `EmCurso` → `EmAnalise` → `Aprovada`. O Inspector marca a visita em `POST /missoes/{id}/proposta-visita`; o agricultor responde em `/visita/responder`; o relatório (`PUT /missoes/{id}/relatorio`) leva `dadosConfirmados` e não pede danos nem causa provável.
- `POST /missoes/{id}/relatorio/enviar` com `dadosConfirmados: true`: a vistoria fica `Aprovada`, `expiraEm` é renovado, o agricultor e a equipa são avisados e o prémio pode ser pago.
- Com `false`: fica `EmAnalise`. A equipa pede complemento em `/relatorio/revisao` ou recusa a proposta; aprovar dá 409 `DADOS_NAO_CONFIRMADOS`.
- Sem chegada registada: 409 `VISITA_POR_FAZER`. Sem resposta: 400 `RELATORIO_INCOMPLETO`.

Erros: 409 `PROPOSTA_ESTADO_INVALIDO` (só `Aceite`), 409 `VISTORIA_JA_ATRIBUIDA`, 400 `INSPECTOR_INVALIDO`, 400 `MISSAO_INVALIDA`.

### POST /propostas/{id}/recusar — Gestor, Operador
`{ "motivo": "…" }` (5 a 500 caracteres, visível ao agricultor). Só em `Aceite`; cancela a vistoria em curso.

### GET /notificacoes-equipa?porLer= · POST /notificacoes-equipa/{id}/lida — Gestor, Operador
Avisos partilhados pela equipa (`id`, `titulo`, `mensagem`, `propostaId`, `missaoId`, `lida`, `criadaEm`), as 50 mais recentes.

### GET /notificacoes-inspector?porLer= · POST /notificacoes-inspector/{id}/lida — Inspector
Mesmo formato, só os avisos do próprio: missão atribuída ou cancelada, resposta do agricultor à visita, complemento pedido e relatório aprovado. De outro: 404.

### POST /missoes/{id}/impedimento — o Inspector atribuído
`{ "tipo": "Ausencia" | "Acesso" | "Seguranca" | "Outro", "descricao": "5 a 1000 caracteres" }` (aceita `Idempotency-Key`). A visita marcada deixa de contar e volta a precisar de data; avisa a equipa e o agricultor. 200: `MissaoResponse` com `impedimento`, que sai no check-in seguinte. Erros: 400 `IMPEDIMENTO_INVALIDO`, 409 `MISSAO_ESTADO_INVALIDO`.

### POST /propostas/{id}/pagamento — Cliente, Gestor, Operador
Sem corpo. 200:
```json
{ "id": "5d2b…", "propostaId": "a41f…", "valor": 18200.00, "estado": "Pendente", "estadoNome": "Pendente",
  "referencia": "SIM-3F9A0C1B2D4E", "simulado": true, "pedidoEm": "2026-11-02T09:00:00Z", "confirmadoEm": null }
```
Repetir devolve o **mesmo** pagamento (não cria outro). Erros: 409 `PROPOSTA_ESTADO_INVALIDO` (aceite primeiro), 409 `VISTORIA_POR_APROVAR`, 409 `COTACAO_EXPIRADA`.

### POST /pagamentos-premio/{id}/simular-confirmacao — Gestor, Operador · só Development, Staging (e Testing)
Sem corpo. 200: o pagamento com `estado: "Confirmado"`; a proposta passa a `ProntaAEmitir`. Repetir não muda nada. 404 noutros ambientes. 409 `PROPOSTA_ESTADO_INVALIDO` se o pagamento tiver falhado.

### POST /propostas/{id}/emitir — Gestor, Operador
Sem corpo. 200: `ApoliceResponse` com `numero: "NS-2026-000123"`, `estado: "Activa"`, `avisos`. Notifica "Apólice activa".
Erros: 409 `PREMIO_NAO_CONFIRMADO` (sem pagamento ou pagamento pendente), 409 `PROPOSTA_JA_EMITIDA` (segunda emissão), 409 `APOLICE_SOBREPOSTA` (a proposta fica `Recusada`).

### POST /eventos/gerar — Gestor, Operador

> Alterado pelo Anexo A.5 a A.7: ver a última secção.
```json
{ "apoliceId": "c9e0…", "janelaInicio": "2027-01-01", "janelaFim": "2027-01-25", "chuvaMm": 90, "normalMm": 180,
  "fonte": "CHIRPS", "fonteVersao": "v3.0", "consenso": "Concordante", "chuvaConfirmacaoMm": null, "medidoEm": "2027-01-26", "motivoSuspensao": null }
```
200:
```json
{ "id": "e77a…", "apoliceId": "c9e0…", "versaoRegra": 1, "chaveIdempotencia": "c9e0…:20270101-20270125:v1", "estado": "Aprovado",
  "chuvaMm": 90, "normalMm": 180, "nivel": 2, "valorCalculado": 100000.00, "limitrofe": false,
  "passos": ["Chuva acumulada 90,0 mm = 50,0 % da normal de 180,0 mm.", "Nível 2 (≤ 55 % da normal): 50 % × 200000,00 AOA = 100000,00 AOA.", "…"],
  "motivos": ["Confirmado e dentro do limite: aprovado automaticamente."], "decisoes": [], "pagoEm": null, "ordemPagamentoEm": null,
  "duplicado": false, "avisos": ["PARAMETRO_ILUSTRATIVO: …"] }
```
A mesma apólice + janela + versão da regra devolve o existente com `duplicado: true`. Estados: `Avaliacao` (janela aberta), `Rejeitado` (sem nível), `EmRevisao` (Divergente, Preliminar, Limítrofe, capital esgotado), `Confirmado` (acima de `APROVACAO_AUTOMATICA_LIMIAR_AOA`, vai ao Operador), `Aprovado`, `Suspenso` (com `motivoSuspensao`; sem ordem de pagamento).
Erros: 400 `JANELA_OBSERVACAO_INVALIDA` (dias não múltiplos de 5), 400 `CHUVA_INVALIDA`, 400 `PARAMETRO_EM_FALTA`, 409 `APOLICE_NAO_ACTIVA`, 404.

### GET /eventos/sinistros?apoliceId&estado&limit — Gestor, Operador
200: lista de `EventoSinistroResponse`. (`GET /eventos` continua a listar os **dados recebidos** INAMET/GGPEN.)

### GET /eventos/{id} — Gestor, Operador
200: `EventoSinistroResponse`. 404.

### GET /eventos/{id}/recalculo — Gestor, Operador
200:
```json
{ "eventoId": "e77a…", "valorGuardado": 100000.00, "valorRecalculado": 100000.00, "igual": true, "estadoRecalculado": "Aprovado", "passos": ["…"] }
```

### POST /eventos/{id}/decisao — só Operador
```json
{ "aprovar": true, "motivo": "Confirmado com a estação vizinha." }
```
200: evento `Aprovado` ou `Rejeitado`, com a decisão em `decisoes` (`estadoAntes`, `estadoDepois`, `operador`, `decididoEm`). Notifica "Evento de seca confirmado" se aprovar.
Erros: 400 `DECISAO_SEM_MOTIVO` (< 5 caracteres), 409 `EVENTO_ESTADO_INVALIDO` (só EmRevisao ou Confirmado), 403 para outros perfis.

### POST /eventos/{id}/pagamento-simulado — só Operador
Sem corpo. 200: evento ainda `Aprovado`, com `referenciaPagamento` e `ordemPagamentoEm` (ordem emitida, **ainda não recebido**). Repetir devolve a mesma. 409 `EVENTO_ESTADO_INVALIDO` se não estiver Aprovado (Suspenso nunca tem ordem).

### POST /eventos/{id}/pagamento-simulado/confirmar — só Operador · só Development, Staging (e Testing)
Sem corpo. 200: evento `Pago`, com `pagoEm`. Notifica "Pagamento recebido" (sem montante na pré-visualização). Repetir não muda nada. 409 `EVENTO_ESTADO_INVALIDO` sem ordem. 404 noutros ambientes.

### GET /eventos/monitorizacao — Gestor, Operador
200:
```json
{ "hoje": "2026-12-16",
  "janelas": [{ "apoliceId": "c9e0…", "numero": "NS-2026-000123", "janelaInicio": "2026-12-15", "janelaFim": "2027-02-13", "estadoJanela": "Aberta", "diasParaFechar": 59, "temEvento": false }],
  "pendentesPorEstado": { "Avaliacao": 0, "Confirmado": 0, "EmRevisao": 1, "Aprovado": 0, "Suspenso": 0 },
  "pendentes": [{ "id": "…", "estado": "EmRevisao", "…": "…" }] }
```

### GET /explicacao?tipo&id&formato — Cliente (só os seus), Gestor, Operador
`tipo` = `proposta` (ou `cotacao`/`simulacao`), `apolice` ou `evento`; `formato` = `json` (por omissão) ou `texto`.
200 (json): `{ tipo, id, medido{fonte, versao, data, chuvaMm, normalMm}, regra, parametros[{codigo, versao, estado, valor, unidade}], resultado{valor, unidade, descricao}, sensibilidade[{cenario: "−10 mm"|"+10 mm", chuvaMm, nivel, valor, estado}], margemErro{margemMm, limitrofe, distanciaAoLimiteMm, explicacao}, avisoRiscoBase, texto }`.
200 (texto, `text/plain`):
```
1. Medido: 90,0 mm de chuva acumulada (normal 180,0 mm), fonte CHIRPS versão v3.0, até 2027-01-25.
2. Regra: Pior nível atingido: …
3. Parâmetros usados: NIVEL_2_CAPITAL_PCT v1 = 50 % do capital (Ilustrativo); …
4. Resultado: 100000,00 AOA. Valor calculado (Aprovado); nível 2.
5. Com ±10 mm: −10 mm (80,0 mm) → 100000,00 AOA, Aprovado; +10 mm (100,0 mm) → 50000,00 AOA, Aprovado
6. Margem de erro: A chuva fica a 9,0 mm do limite mais próximo, mais do que a margem de erro de 5,0 mm.
7. Risco de base: Este seguro paga conforme a chuva medida em CHIRPS, …
```
Erros: 400 `EXPLICACAO_TIPO_INVALIDO`, 404. Verificação independente: `python3 tools/verificar_calculo.py evento.json` (compara ao cêntimo).

### POST /demo/fluxo/{cenario} — Gestor
`cenario` = `Seca` | `ExcessoChuva` | `Divergencia`. Sem corpo. 200:
```json
{ "cenario": "Seca", "proposta": { "estado": "Emitida", "…": "…" }, "apolice": { "numero": "NS-2026-000001", "…": "…" },
  "evento": { "estado": "Pago", "nivel": 2, "…": "…" }, "mensagem": "Cenário Seca: apólice NS-2026-000001 emitida; evento Pago (nível 2)." }
```
ExcessoChuva → evento `Rejeitado`; Divergencia → evento `EmRevisao`. Apaga e recria o agricultor `[DEMO] Fluxo …`. Erros: os da proposta (ex.: 400 `PROPOSTA_NAO_ELEGIVEL` fora da época).

### GET /estacoes/nossa?provincia&estado — Gestor, Operador
Estações dos pacotes da NOSSA (`LocalObservacao` tipo Estação). `estado` = `PorValidar` | `Validado` | `Suspensa` | `Fundida`. 200:
```json
[{ "id": "3b8d…", "codigo": "NOSSA-HUI-001", "latitude": -14.93, "longitude": 13.5, "altitude": 1760, "provincia": "Huila",
   "regiao": "CentroSul", "estado": "Validado", "estadoNome": "Validado", "fundidaEmId": null, "motivoEstado": null }]
```

### GET /estacoes/{id}/serie?de&ate — Gestor, Operador
200: `[{ "fonteDadosId": "…", "inicio": "2026-01-01", "fim": "2026-01-01", "granularidade": "Diaria", "milimetros": 3.0, "qualidade": "Actualizado" }]`. Por omissão, os últimos 365 dias. 404 se o id não for uma estação NOSSA; 400 se `de` > `ate`.

### GET /estacoes/{id}/qualidade?de&ate — Gestor, Operador
200:
```json
{ "id": "3b8d…", "de": "2026-01-01", "ate": "2026-01-10", "diasJanela": 10, "diasComValor": 2, "completudePct": 20.0,
  "porQualidade": { "Actualizado": 2, "Preliminar": 0, "Atrasado": 0, "EmFalta": 1, "Divergente": 0, "Suspeito": 1 }, "suspeitos": 1,
  "primeira": "2026-01-01", "ultima": "2026-01-04", "nota": "Observações Suspeito não entram nas pêntadas nem na normal (ficam em falta, nunca zero)." }
```

### PUT /estacoes/{id}/estado — só Gestor
```json
{ "estado": "Fundida", "motivo": "Duplicado da estação B", "fundirComId": "9a1c…" }
```
200: `EstacaoNossaResponse` com o novo estado. Auditoria "Estado: Validado → Fundida … Motivo: …".
Erros: 400 `ESTADO_ESTACAO_INVALIDO` (motivo < 5; `fundirComId` em falta, igual, não estação ou já fundida; `fundirComId` sem estado Fundida), 409 `ESTADO_ESTACAO_INVALIDO` (estação já fundida), 404, 403 para outros perfis.

### GET /enums/estadoproposta · estadopagamentopremio · estadoeventosinistro · estadoconsensojanela — público (`[AllowAnonymous]`, como os outros `/enums`)
200: `[{ "codigo": "Cotada", "nome": "Cotada" }, …]`.

## Fluxo real (feature/fluxo-real) — só o que mudou

### POST /cotacoes · POST /propostas — campo novo `produtoId` (opcional)
Sem `produtoId`: como antes (o produto de **seca** activo da cultura e da região). Com `produtoId`: esse produto, que tem de estar activo e ser da cultura segurada; senão 400 `PRODUTO_INVALIDO` (404 se não existir). Motivos de recusa novos na elegibilidade: produto de outra campanha (`Campanha` do produto ≠ campanha da sementeira) e produto de outra região (região da fonte de chuva ≠ `RegiaoCodigo` do produto).
```json
{ "parcelaId": "…", "dataSementeira": "2026-12-15", "capital": null, "produtoId": "<id do produto de excesso>" }
```
Prémio: se a versão publicada do produto tiver ligados (ao publicar) todos os `NIVEL_n_LIMITE_PCT_NORMAL`, `NIVEL_n_CAPITAL_PCT`, `NIVEL_n_PROBABILIDADE_PCT` e `CARREGAMENTO_TOTAL_PCT`, o prémio é o **prémio por níveis** com os valores dessas versões; senão, o cálculo de sempre (taxa do produto). A resposta não muda de forma: no prémio por níveis `puro` = perda esperada, `margem` = carregamento, `imposto` = 0, e o primeiro passo diz que versões foram usadas.

### Produto de excesso de chuva (seed)
`[DEMO] Seguro Milho Excesso de Chuva · Huíla 2026/2027`: milho, região R6 (Huíla), campanha 2026/2027, `risco` = `ExcessoChuva`, sem fases. A regra do evento lê `EXCESSO_GATILHO_PCT_NORMAL` (130) e `EXCESSO_SAIDA_PCT_NORMAL` (160), Ilustrativos, escopo Produto: abaixo do gatilho não paga; entre os dois paga em linha recta; na saída ou acima paga o capital todo. Só se escolhe com `produtoId`.

### POST /eventos/gerar — `chuvaMm`, `normalMm` e `fonte` passam a opcionais

> Substituído: estes campos deixaram de existir. Ver a última secção.
- **Sem `chuvaMm` e `normalMm`**: a chuva é a soma das pêntadas completas (`AcumuladoPentada`) do local de observação ligado à estação/célula da apólice, da fonte que decide em cada pêntada segundo o consenso; a normal é a soma do percentil `NORMAL_ESTATISTICA_PERCENTIL` da climatologia `NORMAL_PERIODO_ANO_INICIO`–`FIM`; o consenso fica `Preliminar` se decidiu a fonte de contingência; a confirmação é a soma da fonte de confirmação (se tiver todas as pêntadas). `consenso`, `chuvaConfirmacaoMm` e `fonte` do pedido são ignorados. A janela tem de coincidir com pêntadas inteiras.
- **Com as duas**: como antes (demonstração); o evento fica com `origemDados: "manual"`.
- Só uma das duas: 400 `CHUVA_INVALIDA`.
- Falta de dados (sem local, pêntada em falta ou incompleta, sem climatologia, janela fora das pêntadas): **400 `SEM_DADOS_NA_JANELA`** e nada é calculado nem gravado.
```json
{ "apoliceId": "…", "janelaInicio": "2027-01-01", "janelaFim": "2027-01-25" }
```
Resposta (`EventoSinistroResponse`), campo novo `origemDados`: `"manual"` | `"pentadas"`. Os primeiros `passos` são a evidência (local, fonte e chuva/normal de cada pêntada, ou "manual"). Produto de excesso: `nivel` = null e o valor é o da regra de excesso. A notificação do excesso diz "Excesso de chuva confirmado" (sem montantes).

### GET /explicacao?tipo=cotacao — sem id
`GET /explicacao?tipo=cotacao&parcelaId=…&produtoId=…&capital=400000&dataSementeira=2026-12-15[&formato=texto]` (`simulacao` é sinónimo). `produtoId`, `capital` e `dataSementeira` (por omissão hoje) são opcionais. Faz a cotação sem gravar nada e devolve a explicação em cadeia (`tipo: "cotacao"`, resultado = prémio total, parâmetros em vigor que entrariam na proposta). Com `id` continua a explicar a proposta. Sem `id` nem `parcelaId`: 400 `EXPLICACAO_TIPO_INVALIDO`.

### POST /demo/fluxo/ExcessoChuva
Usa o produto de excesso: 261 de 180 mm = 145 % → 50 % do capital → `Aprovado` e pago (simulação), evento `Pago`, `origemDados: "manual"`. (Antes: `Rejeitado`.)

### GET /enums/riscocoberto — público
200: `[{ "codigo": "Seca", "nome": "Seca" }, { "codigo": "ExcessoChuva", "nome": "Excesso de chuva" }]`.

## Cobertura por zona (feature/cobertura-zonas) — só o que mudou

Só nível província (21, Lei 14/24). Leitura: Gestor e Operador (`PodeVerCarteira`; alterado no fecho T6, antes qualquer autenticado; sem token: 401). O estado é sempre calculado; regra e mínimos em `docs/cobertura.md`.

### GET /cobertura/resumo
200 `CoberturaResumoResponse`: `minimoParaVender` (do parâmetro `COBERTURA_MINIMA_PRODUTO`), `porEstado` (`{"SemDados": 0, "SoGrelha": 18, "EstacaoParcial": 3, "Calibrada": 0}`, sempre os quatro), `provincias[]` (`codigo`, `nome`, `estado`, `estadoDescricao`, `corToken`, `vendavel`, `alertas[]`), `calculadoEm`.

### GET /cobertura/mapa?nivel=provincia&produtoId=…
200 `application/geo+json`: `FeatureCollection` com `atribuicao` no topo (obrigatória: geoBoundaries, CC BY 4.0) e uma `Feature` por província. A geometria é o `Polygon`/`MultiPolygon` da província ou, sem polígono próprio (Cuando, Cubango, Icolo e Bengo, Moxico Leste), um `Point` no centroide `[lon, lat]`. Propriedades: `codigo`, `nome`, `estado`, `corToken` (`sem_dados` | `so_grelha` | `parcial` | `calibrada`), `numeroEstacoes` (estações validadas declaradas na província), `anosDeSerie` (a maior série dessas estações, ou null), `distanciaEstacaoMaisProximaKm` (do centroide à estação que conta mais próxima, de qualquer província, ou null), `vendavel`, `limiteAnterior2024` (true em Luanda e Moxico), `ultimaActualizacao` (último dia de série das estações, `yyyy-MM-dd` ou null).
- `nivel`: só `provincia` (por omissão); outro valor dá 400 `COBERTURA_NIVEL_INVALIDO`.
- `produtoId` (opcional): `vendavel` exige também que o produto esteja activo e que a província seja da região dele (produtos regionais). Produto inexistente: 404.
- `ETag` e `Cache-Control: private, max-age=60`; com `If-None-Match` igual devolve 304.

### GET /cobertura/zonas/{codigo}
`codigo` é o código da zona (`Huila`, `IcoloEBengo`) ou o nome (`Huíla`). 200 `ZonaCoberturaResponse`: `estado`, `corToken`, `vendavel`, `porque[]`, `oQueFaltaParaSubir[]`, `alertas[]` (qualidade: estação suspensa ou com valores suspeitos acima do máximo), `avisos[]` (estação declarada na província mas fora do polígono; polígono anterior a 2024; zona sem polígono), `estacoes[]` (`codigo`, `estado`, `primeiraData`, `ultimaData`, `anosDeSerie`, `completudePct`, `suspeitosPct`, `conta`, `motivos[]`, `dentroDoPoligono` (null sem polígono)), `celulasGrelha`, centroide e a sua origem, `temPoligono`, `limiteAnterior2024`, `fonteLimites`, `licenca`, `minimos`. Zona desconhecida: 404.

### POST /propostas — novos motivos de recusa (422 desde o fecho T6; antes 400)
Depois da elegibilidade da cotação, a proposta verifica a cobertura da província da lavra contra `COBERTURA_MINIMA_PRODUTO` (por omissão 3 = EstacaoParcial):
- `ZONA_SO_GRELHA`: só há grelha de satélite e o mínimo pede uma estação;
- `ZONA_SEM_COBERTURA`: o estado está abaixo do mínimo (outros casos);
- `ESTACAO_FORA_DO_RAIO`: o estado chega, mas a estação que conta mais próxima da lavra está a mais de `COBERTURA_RAIO_ESTACAO_KM` (ou não há nenhuma). Sem GPS, mede-se do centro da província.

ProblemDetails com `codigo` e `errors.cobertura`: a mensagem e uma linha `Falta: …` por cada coisa que falta.
```json
{ "codigo": "ZONA_SO_GRELHA", "errors": { "cobertura": ["ZONA_SO_GRELHA: Ainda não vendemos em Huíla: só temos dados de satélite e é preciso pelo menos uma estação com série validada.", "Falta: Validar uma estação na província com pelo menos 10 anos de série e 80 % de completude."] } }
```

### POST /cotacoes — forma igual
Desde o fecho T6: onde não há cobertura a cotação responde 200 com `elegivel: false`, `premio: null` e o código em `motivosRecusa[]` (`ZONA_SO_GRELHA: …`, `ZONA_SEM_COBERTURA: …` ou `ESTACAO_FORA_DO_RAIO: …`, mais as linhas `Falta: …`). Antes juntava só um aviso.

### Parâmetros novos (Provisórios, Global)
`COBERTURA_SERIE_ANOS_MIN` 10, `COBERTURA_COMPLETUDE_MIN_PCT` 80, `COBERTURA_RAIO_ESTACAO_KM` 50, `COBERTURA_SUSPEITOS_MAX_PCT` 5, `COBERTURA_MINIMA_PRODUTO` 3. Alteram-se por `PUT /parametros/{codigo}`. Se algum faltar, os endpoints de cobertura, a proposta e a cotação dão 400 `PARAMETRO_EM_FALTA`.

### GET /enums/estadocobertura · GET /enums/nivelzona — públicos
`estadocobertura`: `SemDados`, `SoGrelha`, `EstacaoParcial`, `Calibrada`. `nivelzona`: `Provincia`.

## Fecho do backend (feature/cobertura-zonas, 2026-12-16) — endpoints novos ou alterados

Só o que é novo ou mudou. Perfis por política em `docs/seguranca.md`; integração do front em `docs/front/guia-integracao.md`; o contrato completo em `docs/openapi.json` (gerado por `tools/gerar-openapi.sh`).

### T1 · GET /utilizadores · GET /utilizadores/{id} — Gestor
`?perfil=Operador&estado=Activo&pesquisa=ana&pagina=1&tamanho=20` (tamanho 1–100, por omissão 20; pesquisa no nome ou no email, sem distinguir maiúsculas). Mais recentes primeiro.
```json
{ "itens": [ { "id": "…", "email": "ana@nossa.ao", "nomeCompleto": "Ana Operadora", "perfil": "Operador", "agricultorId": null,
               "estado": "Activo", "criadoEm": "2026-12-16T10:00:00Z", "ultimoLoginEm": null } ],
  "pagina": 1, "tamanho": 20, "total": 1 }
```
Nunca traz hash, tokens, telefone nem NIF. Filtro inválido: 400 `FILTRO_INVALIDO`. `{id}` inexistente: 404. Cliente, Operador e Inspector: 403.

### T2 · fazendas e parcelas — o Cliente gere a sua lavra
Política `PodeGerirPropriaCarteira` (Cliente, Gestor, Operador). O Cliente já fica ligado a um agricultor no registo (`/auth/registar`, `agricultorId` no token), por isso **não** há `POST /agricultores/eu` (D2).
- `POST /fazendas`: para o Cliente, o `agricultorId` do corpo é ignorado e vale o do token.
- `GET /fazendas`, `GET /parcelas`: o Cliente recebe só as suas. `GET /parcelas?fazendaId=` de outra fazenda: 404.
- `GET|PUT /fazendas/{id}`, `GET|PUT /parcelas/{id}`, `GET|PUT /parcelas/{id}/culturas`, `POST /parcelas` numa fazenda alheia: 404.
- Mantém-se a soma das áreas das parcelas ≤ área da fazenda (400). Inspector: 403.
- `POST /propostas/{id}/emitir` passa a `PodeEmitirApolice` (Cliente, Gestor, Operador): o Cliente emite só as suas (proposta alheia: 404). D3, a confirmar com a NOSSA.

### T3 · Missões do Inspector
| Pedido | Quem | Transição |
|---|---|---|
| `POST /missoes` | Gestor, Operador | → `Atribuida` |
| `GET /missoes?inspectorId=&estado=&tipo=&parcelaId=` | Gestor, Operador (todas); Inspector (só as suas) | — |
| `GET /missoes/{id}` | idem (de outro Inspector: 404) | — |
| `POST /missoes/{id}/iniciar` | o Inspector atribuído | `Atribuida` → `EmCurso` |
| `POST /missoes/{id}/relatorio` | o Inspector atribuído | `EmCurso` → `Concluida` |
| `POST /missoes/{id}/cancelar` | Gestor, Operador | `Atribuida`/`EmCurso` → `Cancelada` |

Transição inválida: 409 `MISSAO_ESTADO_INVALIDO`.
```json
POST /api/v1/missoes
{ "tipo": "VistoriaDeParcela", "parcelaId": "…", "inspectorId": "…", "dataLimite": "2027-01-31", "instrucoes": "Ver o milho." }
→ 201
{ "id": "…", "tipo": "VistoriaDeParcela", "estado": "Atribuida", "parcelaId": "…", "eventoSinistroId": null,
  "inspectorId": "…", "inspectorNome": "Inspector Teste", "criadaPorId": "…", "dataLimite": "2027-01-31",
  "instrucoes": "Ver o milho.", "relatorio": null, "relatorioLatitude": null, "relatorioLongitude": null,
  "motivoCancelamento": null, "criadoEm": "…", "iniciadaEm": null, "concluidaEm": null,
  "parcela": { "parcelaId": "…", "nomeParcela": "Talhão 1", "nomeFazenda": "Fazenda Kalima",
               "localizacao": { "provincia": "Huila", "municipio": "Lubango", "…": "…" }, "cultura": "Milho", "areaHectares": 5 },
  "proximasAccoes": [ { "accao": "cancelar", "rotulo": "Cancelar missão", "metodo": "POST", "href": "/api/v1/missoes/…/cancelar" } ] }
```
- Validação: `inspectorId` tem de ser um Inspector activo (400 `INSPECTOR_INVALIDO`); parcela inexistente 404; `VerificacaoDeEvento` exige `eventoSinistroId` (400 `MISSAO_INVALIDA`); `dataLimite` não pode ser no passado.
- `POST /missoes/{id}/relatorio` `{ "relatorio": "≥ 20 caracteres", "latitude": -14.91, "longitude": 13.49 }` (o ponto é opcional, os dois ou nenhum). Curto: 400 `RELATORIO_INVALIDO`. O relatório não altera decisões nem eventos.
- `POST /missoes/{id}/cancelar` `{ "motivo": "Parcela vendida." }` (3–500 caracteres; 400 `MOTIVO_OBRIGATORIO`).
- O Inspector vê da parcela só o nome da fazenda, a localização, a cultura e a área. Auditoria: `MissaoCriada`, `MissaoIniciada`, `MissaoConcluida`, `MissaoCancelada`.
- Enums novos: `GET /tipomissao`, `GET /estadomissao`.

### T4 · Parâmetros: importação por CSV, pendentes, versões e modelo
- `POST /parametros/importar?modo=previa|aplicar` (Gestor; multipart no campo `ficheiro`, `text/csv` no corpo ou JSON `{ "csv": "…" }`). `?gravar=true` continua a valer como `aplicar`. Modo inválido: 400 `MODO_INVALIDO`.
- Colunas: `codigo,valor,unidade,estado,origem,justificacao,referencia` e, opcionais, `fonte` (texto livre; por omissão a descrição da origem) e `vigencia` (`AAAA-MM-DD`, início da validade).
- Regras por linha: o CSV só define `Ilustrativo` ou `Provisorio` (`Calibrado`/`Oficial`: erro `PARAMETRO_ESTADO_SO_POR_HOMOLOGACAO`, use `PUT /parametros/{codigo}`); `Provisorio` sem justificação: `PARAMETRO_SEM_JUSTIFICACAO`; código desconhecido, unidade diferente e valor fora do intervalo como antes.
- Defesas: até 2 MiB, até 2000 linhas de dados (400 `CSV_LINHAS_DEMAIS`), zip e binários recusados pelo conteúdo, texto começado por `=`, `+`, `-`, `@` guardado com apóstrofo à frente e aviso `FORMULA_NEUTRALIZADA`.
```json
POST /api/v1/parametros/importar?modo=previa
codigo,valor,unidade,estado,origem,justificacao,referencia,fonte,vigencia
COTACAO_VALIDADE_DIAS,21,dias,Provisorio,NOSSA,Proposta comercial,Ref 1,Tabela NOSSA 2027,2027-01-01
→ 200
{ "gravado": false, "valida": true, "linhas": 1, "alteradas": 1, "modo": "previa",
  "resultado": [ { "linha": 2, "codigo": "COTACAO_VALIDADE_DIAS", "antes": "15 dias, ilustrativo, …", "depois": "21 dias, provisório, …",
                   "alterada": true, "erros": [], "ok": true, "valorActual": 15, "valorNovo": 21, "avisos": [] } ] }
```
`modo=aplicar` é tudo ou nada: com qualquer linha com erro devolve 400 `IMPORTACAO_PARAMETROS_INVALIDA` e não grava nada; senão cria uma versão nova por parâmetro alterado (auditoria `ImportarParametrosActuariais`).
- `GET /parametros/pendentes` (forma igual): agora inclui também os confirmados sem justificação ou sem fonte.
- `GET /parametros/pendentes/resumo` (novo): `{ "total": 42, "porEstado": { "Ilustrativo": 36, "Provisorio": 6, "Calibrado": 0, "Oficial": 0 }, "semJustificacao": 0, "semFonte": 0 }`.
- `GET /parametros/{codigo}/versoes`: já existia (histórico, mais recente primeiro).
- `GET /parametros/modelo.csv` (novo, Gestor): `text/csv` com o cabeçalho completo e os parâmetros por confirmar com os valores em vigor.

### T5 · Prémio por níveis nos produtos semeados
Sem endpoints novos. No arranque, o semeador publica uma versão nova de cada produto de seca activo sem os `NIVEL_n_*` e `CARREGAMENTO_TOTAL_PCT` ligados (ex.: `[DEMO] Seguro Milho Huíla · v2`), e ajusta as probabilidades ilustrativas dos níveis (30/15/5 % → 8/3/1 %, D8). As cotações novas desses produtos calculam por níveis:
```json
"premio": { "puro": 22500.00, "margem": 6300.00, "imposto": 0, "total": 28800.00,
            "passos": [ "Prémio por níveis da versão 2 do produto (parâmetros: NIVEL_1_LIMITE_PCT_NORMAL v1, …)", "Nível 1: 8 % × 25 % × 500000 AOA = 10000.00 AOA", "…" ] },
"avisos": [ "PARAMETRO_ILUSTRATIVO: …", "IMPOSTO_POR_DEFINIR: o imposto ainda não está definido pela NOSSA; o prémio por níveis não o inclui." ]
```
Propostas e apólices já emitidas não mudam (usam a fotografia das regras).

### T6 · Cobertura: o que mudou
- Leitura de `/cobertura/*`: Gestor e Operador (Cliente e Inspector: 403).
- `POST /propostas`: recusa por cobertura com **422** (antes 400), mesmos códigos.
- `POST /cotacoes`: sem cobertura, `elegivel: false` com o código em `motivosRecusa`. Avisos que não bloqueiam em `avisos[]`: `ZONA_LIMITE_ANTERIOR_2024` (Luanda, Moxico) e `ZONA_LIMITROFE` (Cuando, Cubango, Icolo e Bengo, Moxico Leste, sem polígono próprio).
- Parâmetro novo `COBERTURA_ACEITA_SO_GRELHA` (0 por omissão; 1 = vender também com só grelha).
- `GET /cobertura/mapa`: propriedade nova `nEstacoes` (igual a `numeroEstacoes`).
- `GET /cobertura/zonas/{codigo}`: campo novo `recursosEmFalta[]` e `minimos.aceitaSoGrelha`:
```json
"recursosEmFalta": [
  { "codigo": "serie_estacao", "descricao": "Série diária de uma estação da NOSSA (um ficheiro de cada vez, por província).", "metodo": "POST", "endpoint": "/api/v1/ficheiros-dados", "desbloqueia": "EstacaoParcial" },
  { "codigo": "validar_estacao", "descricao": "Validar a estação importada (coordenadas e qualidade), com motivo.", "metodo": "PUT", "endpoint": "/api/v1/estacoes/{id}/estado", "desbloqueia": "EstacaoParcial" } ]
```

### T7 · Contrato do front
**GET /catalogos** — público, `ETag` e `Cache-Control: public, max-age=3600` (304 com `If-None-Match`). Todos os enums do domínio, chave em camelCase:
```json
{ "versao": "3f0c…", "catalogos": {
    "estadoMissao": [ { "codigo": "Atribuida", "rotulo": "Atribuída", "descricao": "Atribuída a um Inspector; ainda não começou.", "corToken": "info", "ordem": 1 }, "…" ],
    "estadoCobertura": [ { "codigo": "SoGrelha", "rotulo": "Só grelha", "descricao": "Só dados de satélite: resultado preliminar.", "corToken": "so_grelha", "ordem": 2 }, "…" ] } }
```
`corToken`: `sucesso`, `info`, `aviso`, `erro`, `neutro` (cobertura: `sem_dados`, `so_grelha`, `parcial`, `calibrada`).

**proximasAccoes** — campo novo em proposta, apólice, evento de sinistro, processo (caso) e missão: `[{ "accao", "rotulo", "metodo", "href" }]`, só com o que o utilizador actual pode fazer naquele estado.
| Recurso | Acções |
|---|---|
| Proposta | `aceitar` (Cotada), `pagamento` (Aceite), `emitir` (ProntaAEmitir com prémio confirmado) |
| Apólice | `explicacao`; `criarMissao` (Activa, Gestor e Operador) |
| Evento de sinistro (Operador) | `decidir` (EmRevisao, Confirmado), `pagamentoSimulado` e `confirmarPagamento` (Aprovado) |
| Processo | `mensagem` (não concluído), `decidir` (Operador, não decidido) |
| Missão | `iniciar`, `relatorio` (Inspector atribuído); `cancelar` (Gestor, Operador) |

**GET /ecras/apolice/{id}** — Cliente (só a sua; outra: 404), Gestor, Operador. `{ apolice, proposta, parcela, fazenda, pagamentos: { premio, indemnizacoes }, eventos, resumoExplicacao, avisos, proximasAccoes }`. Para o Cliente `eventos` e `pagamentos.indemnizacoes` vêm `null` (secções da carteira). Inspector: 403.

**GET /ecras/painel-gestor** — Gestor e Operador. `{ resumo, indicadores, cobertura, monitorizacao, eventosEmRevisao, parametrosPendentes, missoesAbertas, avisosParametrosIlustrativos }`.

## Fecho dos dados (feature/fecho-dados, 2026-12-17) — endpoints novos ou alterados

Só se acrescentaram campos e endpoints: nenhuma resposta existente mudou de forma. `GET /eventos` e `GET /estacoes` mantêm o significado.
Perfis: PodeVerCarteira = Gestor e Operador; PodeCarregarDados = Gestor e Operador; PodeHomologar = Gestor. Sem sessão: 401.
Fontes, papéis e licenças em `docs/dados/FONTES-DADOS.md`; requisitos em `docs/requisitos-nossa.md`.

### Estado e qualidade dos dados
- `GET /dados/estado` (PodeVerCarteira): o caminho do dado em 8 passos e, por fonte, frescura (`Fresca`, `Atrasada`, `SemDados`), saúde (`Saudavel`, `Degradada`, `Critica`, `SemDados`) e calibração (`NuncaCalibrada`, `Actualizada`, `Desactualizada`).
- `GET /qualidade/resumo` (PodeVerCarteira): observações por estado (`Valida`, `Suspeita`, `Rejeitada`), conflitos pendentes, saúde por fonte e estação, alertas.
- `GET /qualidade/conflitos` (PodeVerCarteira) e `POST /qualidade/conflitos/{id}/resolver` (PodeHomologar) `{ "escolha": "gravado|novo|rejeitar", "motivo": "…" }`. Auditado. Escolha inválida: 400; conflito inexistente: 404; já resolvido: 409.
- `POST /qualidade/avaliar` (PodeCarregarDados): 202 com o trabalho `AvaliarQualidade` em fila.
- `GET /estacoes/{id}/lacunas?de=&ate=` (PodeVerCarteira): dias sem valor, agrupados em intervalos. 404 se a estação não existe.
- `GET /estacoes/{id}/qualidade`: campos novos `porEstadoQualidade`, `virtual`, `saude`.
- `GET /estacoes/{id}/lacunas`: intervalos `{ inicio, fim, dias, chirpsMm, chirpsDiasComValor }` (o CHIRPS da mesma célula só como referência, nunca preenche a lacuna).
- Resultado da ingestão (`IngestaoObservacoesResponse`): campo novo `emQuarentena`. Na base, cada observação guarda agora `EstadoQualidade`, `MotivoQualidade`, `ValorBruto`, `UnidadeOriginal`, `CodigoFalta`, `LinhaOrigem` e `OrigemDados` (`real`, `simulado`, `manual`); a resposta das observações não mudou.

### Fontes
- `POST /eventos/inamet/chuva`: campos novos opcionais `idExterno` (≤ 100), `observadoEm`, `temperaturaMinimaC`, `temperaturaMaximaC` (−30 a 60, mínima ≤ máxima). Mesmo `idExterno` e mesmo valor: 200 com `duplicado: true`; valor diferente: 409 `ID_EXTERNO_CONFLITO`. Resposta com `atrasoHoras` e `temperaturaGuardada`.
- `GET /eventos/inamet/temperaturas/{estacaoId}?de=&ate=` (PodeVerCarteira).
- `POST /fontes/chirps/importar?codigo=CHIRPS_PENTADAS` (PodeCarregarDados): corpo `observacao_v1` (gerado por `tools/extrair_chuva.py`, também offline com `--geotiff-dir`). Só `CHIRPS_PENTADAS` ou `CHIRPS`; outro código: 400.
- `POST|GET /fontes/ggpen/indices` e `/fontes/ggpen/areas-agricolas` (POST: PodeCarregarDados; GET: PodeVerCarteira). NDVI entre −1 e 1, idempotente por `idExterno`, até 1000 itens, erros por item. Áreas: caixa dentro de Angola.
- `POST /cotacoes`: se a província tem áreas agrícolas GGPEN e a parcela está fora, aviso `PARCELA_FORA_DE_AREA_AGRICOLA` (nunca bloqueia).
- ERA5 (Open-Meteo): sem endpoint; o worker `WorkerFontesExternas` corre por omissão (sem chave; desliga-se com `FontesExternas:Era5Activo=false`), nunca em Testing. Host fixo, tempo limite, tentativas com recuo e limite de pedidos por ciclo. Em contingência, o evento fica no máximo `Preliminar`.

### Backtest e calibração
- `POST /backtest` (PodeHomologar, 202) `{ localObservacaoId, fonteDadosId, anoInicio, anoFim, mesInicio, diaInicio (1, 6, 11, 16, 21, 26), duracaoDias (múltiplo de 5, ≤ 180) }`. `GET /backtest/{id}` (PodeVerCarteira): frequência por nível (intervalo de Wilson), perda empírica e assumida, prémio, loss ratio, aviso `AMOSTRA_PEQUENA`. 404 se o id não for de um backtest.
- `POST /calibracao/executar` (PodeHomologar, 202) `{ referenciaFonteDadosId, fonteDadosIds?, regioes?, inicio, fim }`. `GET /calibracao/{id}` (PodeVerCarteira): viés, RMSE, correlação, concordância e detecção por fonte e estação do ano.
- `POST /calibracao/{id}/propor-parametros` (PodeHomologar) `{ "motivo": "…" }`: propõe `FONTES_TOLERANCIA_MM` e `MARGEM_ERRO_FONTE_MM` como `Provisorio` (nunca promove). 409 `CALIBRACAO_NAO_CONCLUIDA`; 422 `SEM_PARES_SUFICIENTES`.

### Eventos, cotação e painel (D11)
- `POST /cotacoes`: campo novo `niveisIndemnizacao` `[ { nivel, limitePctNormal, limiar, capitalPct, valorAoa, probabilidadePct } ]`.
- `POST /eventos/gerar`: dois pedidos ao mesmo tempo para a mesma apólice e janela dão um só evento; os outros recebem `duplicado: true`. No Postgres, uma violação de chave única dá 409 `CHAVE_DUPLICADA` em vez de 500.
- `POST /eventos/gerar-automatico` (PodeCarregarDados): corre já um ciclo da geração automática (o worker `WorkerEventosAutomaticos` fá-lo de `Eventos:GeracaoAutomaticaMinutos` em minutos, por omissão 60; desliga-se com `Eventos:GeracaoAutomaticaActiva=false`). Resposta `{ hoje, janelasFechadas, gerados, jaExistiam, semDados, detalhes }`.
- `GET /eventos/{id}/evidencia` (PodeVerCarteira): entradas gravadas, `pctNormal`, regra (nível, valor), passos, motivos, decisões, trilho de auditoria e como reproduzir. 404 se o evento não existe.
- `GET /ecras/painel-gestor`: campos novos `exposicao` `{ apolicesActivas, capitalExpostoAoa, premiosActivosAoa, perdaMaximaAoa, indemnizacoesPendentesAoa, janelasAbertas, janelasFechadasSemEvento }` e `alertas` (fontes críticas, conflitos, eventos suspensos, janelas sem evento).
- `POST /demo/fluxo/{cenario}`: cenários novos `SemActivacao`, `EventoDuplicado`, `FalhaDeDados`.

---

## Importação por ficheiro (um de cada vez)

Guia completo do ecrã, com exemplos de pedido e resposta: [`front/formulario-importacao.md`](front/formulario-importacao.md).

| Método | Rota | Perfis | Notas |
|---|---|---|---|
| POST | `/ficheiros-dados` | Gestor, Operador (`PodeCarregarDados`) | multipart: `fonteId`, `provincia` (21 valores), `municipio`, `mapeamentoId`?, `latitude`?/`longitude`?, `licenca`? (`Restrito` por omissão), `ficheiro` (um só). 200 com a prévia; o lote fica `Validado` |
| POST | `/lotes/{id}/aceitar` | Gestor, Operador | Campos novos na resposta: `trabalhoId` (avaliação de qualidade em segundo plano), `coberturaProvincia` (antes → agora) e `jaImportado` |
| POST | `/lotes/{id}/rejeitar` | Gestor, Operador | `{ "motivo" }` |

**Prévia (200):** `loteId`, `estadoLote`, `jaImportado`, `podeAceitar`, `expiraEm`, `formato` (`nossa_estacao_csv` \| `nossa_serie_csv` \| `mapeamento`), `fonteId`, `fonteCodigo`, `ficheiro` `{ nome, hash, linhas, tamanhoBytes, licenca }`, `periodo` `{ inicio, fim, dias }`, `local` `{ id, codigo, nome, provincia, municipio, latitude, longitude, criadoAgora, coordenadasAproximadas, origemCoordenadas, estado }`, `resumo` `{ linhas, validas, suspeitas, rejeitadas, emFalta, duplicadasIgnoradas, conflitosEmQuarentena, lacunas }`, `avisos`, `erros`, `coberturaProvincia` `{ provincia, provinciaNome, estadoActual, corTokenActual, estadoEstimado, corTokenEstimado, explicacao }`.

**Regras:**
- Um local por (província, município normalizado: sem acentos, maiúsculas, sem espaços a mais). Uma coluna de estação no ficheiro manda; o município do formulário fica como região.
- Sem coordenadas usa-se o centroide da província, `origemCoordenadas = CentroideProvincia` e `coordenadasAproximadas = true`. Valor novo no enum `origemcoordenadas`: `CentroideProvincia`.
- Coordenada fora da província: aviso `COORDENADA_FORA_DA_PROVINCIA` (não bloqueia).
- O mesmo ficheiro (sha256) no mesmo local dá `jaImportado: true` e aceitar não tem efeito. Noutro local dá 409 `FICHEIRO_JA_IMPORTADO_NOUTRO_LOCAL`.
- Dias sobrepostos com valores diferentes vão para a quarentena (`/qualidade/conflitos`) e contam em `conflitosEmQuarentena`.
- A prévia expira em `Importacao:ExpiracaoPreviaHoras` (24); depois disso a aceitação dá 409 `PREVIA_EXPIRADA`.
- Limites: `Importacao:MaxTamanhoMb` (5) e `Importacao:MaxLinhas` (50 000). Acima deles, 413 `FICHEIRO_DEMASIADO_GRANDE`. Os limites do Kestrel e do formulário neste endpoint ficam em 5 MB + 64 KB.
- Auditoria: `PreverFicheiroDados`, `AceitarLote`, `RejeitarLote` (e `ValidarEstacaoFicheiro` quando o Gestor valida a estação na aceitação).

**Códigos:** `PROVINCIA_INVALIDA`, `MUNICIPIO_OBRIGATORIO`, `FICHEIRO_EM_FALTA`, `FICHEIRO_UNICO`, `FICHEIRO_COM_FORMULAS`, `COORDENADAS_INCOMPLETAS`, `COORDENADAS_INVALIDAS`, `COORDENADAS_FORA_DE_ANGOLA`, `LICENCA_INVALIDA` (400); `FICHEIRO_DEMASIADO_GRANDE` (413); `FORMATO_NAO_RECONHECIDO` (422, com `errors.colunasEncontradas` e `errors.camposEsperados`); `FICHEIRO_JA_IMPORTADO_NOUTRO_LOCAL`, `LOTE_REJEITADO`, `PREVIA_EXPIRADA` (409).

**Entrada em massa retirada do contrato:** `POST /lotes/pacote`, `GET /pacotes/{id}/resumo`, `POST /pacotes/{id}/aceitar` e `POST /observacoes/importar-massa` respondem 410 `IMPORTACAO_EM_MASSA_DESACTIVADA` e não aparecem no Swagger. Voltam só com `Importacao:EmMassaActiva=true`. Autenticação e perfil verificam-se antes (401/403).

## Eventos e indemnizações do Anexo A.5 a A.7 (2026-12-19)

| Método | Caminho | Quem | O que faz |
|---|---|---|---|
| GET | `/apolices/{id}/indice` | Cliente (só a sua), Gestor, Operador | Índice dia a dia, frase do estado, limites, qualidade dos dados |
| POST | `/eventos/gerar` | Gestor, Operador | Corpo `{ "apoliceId" }`. 409 `EVENTO_POR_DETERMINAR` antes de haver dados; repetido devolve o mesmo evento com `duplicado: true` |
| GET | `/eventos/{id}/reproduzir` | Gestor, Operador | Recalcula a partir da evidência: `igual`, valores e os dois hashes. `/recalculo` é o nome antigo |
| GET | `/eventos/duplicados` · `/eventos/risco-base` | Gestor, Operador | Pedidos rejeitados e alertas de risco de base |
| GET | `/eventos/inamet/quarentena` | Gestor, Operador | Leituras negativas ou acima de 300 mm |
| POST | `/eventos/inamet/quarentena/{id}/decisao` | Operador | `{ "confirmar", "motivo" }` |
| GET, PUT | `/agricultores/{id}/conta-pagamento` | GET: Cliente (a sua), Operador e Gestor (número mascarado para o Gestor). PUT: Cliente e Operador | `{ "tipo": "Iban" ou "MulticaixaExpress", "numero" }`, validação simulada |

`EventoSinistroResponse` ganha `condicoes`, `fontes`, `qualidade`, `jaPago`, `hashDados`, `prazoPagamento` e `alertaRiscoBase`. Códigos novos: `CONTA_PAGAMENTO_EM_FALTA`, `EVENTO_SEM_VALOR`, `LEITURA_EM_QUARENTENA`.
