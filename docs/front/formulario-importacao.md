# Formulário de importação de dados (um ficheiro de cada vez)

Ecrã do Gestor e do Operador para carregar **uma série de chuva de cada vez**: um ficheiro, uma estação ou um município, uma província. Substitui a entrada em massa (zip e ficheiros de milhares de linhas), que saiu do contrato público.

Fluxo em três passos:

1. **Enviar** (`POST /api/v1/ficheiros-dados`): o servidor lê o ficheiro, valida-o em seco e devolve a **prévia**. Nada fica gravado como observação.
2. **Mostrar a prévia** ao utilizador: período, local, contagens, avisos e o efeito na cobertura da província.
3. **Decidir**:
   - `POST /api/v1/lotes/{loteId}/aceitar` grava as observações e arranca a avaliação de qualidade em segundo plano;
   - `POST /api/v1/lotes/{loteId}/rejeitar` com `{ "motivo": "…" }` descarta o ficheiro.

Perfis: **Gestor** e **Operador**. Sem sessão a resposta é 401; com outro perfil (Cliente, Inspector) é 403. Pode mostrar o ecrã só a quem tem `podeCarregarDados` nas permissões da sessão.

## 1. Campos do formulário

O pedido é `multipart/form-data`.

| Campo | Tipo | Obrigatório | Origem do valor | Validação |
|---|---|---|---|---|
| `fonteId` | Guid | sim | select de `GET /api/v1/fontes`, por omissão a de código `NOSSA_ESTACOES` | tem de existir |
| `provincia` | texto | sim | select de `GET /api/v1/provincias` (21 valores, ex.: `Huila`, `IcoloEBengo`) | um dos 21 valores |
| `municipio` | texto | sim | texto livre (ex.: "Lubango") | não vazio, no máximo 120 caracteres; acentos, maiúsculas e espaços não contam ("Caála" = "CAALA") |
| `latitude` / `longitude` | número (ponto decimal) | não | GPS ou mapa | as duas ou nenhuma; dentro de Angola |
| `mapeamentoId` | Guid | não | só para formatos que não são os da NOSSA (`GET /api/v1/mapeamentos?fonteId=`) | tem de ser da fonte escolhida |
| `licenca` | texto | não | `Restrito` (por omissão) ou `Livre` | um dos dois |
| `ficheiro` | ficheiro | sim, **exactamente um** | `<input type="file" accept=".csv,text/csv">` (sem `multiple`) | CSV de texto; até 5 MB e 50 000 linhas |

Os limites de tamanho e de linhas vêm da configuração (`Importacao:MaxTamanhoMb`, `Importacao:MaxLinhas`). Valide-os no browser (tamanho do ficheiro) antes de enviar, para poupar o pedido.

**Formatos aceites** (sem configurar nada):

- o formato dos ficheiros da NOSSA: `Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation`. Com a coluna da estação, o local é a estação do ficheiro e o município do formulário fica como região;
- só a série: `Date,Precipitation`. O local é o município do formulário.

As datas podem vir como `AAAA-MM-DD` ou `DD/MM/AAAA`. Uma célula vazia (ou `-999`, `NA`) conta como falta, nunca como zero.

## 2. Pedido

```http
POST /api/v1/ficheiros-dados
Authorization: Bearer <token>
Content-Type: multipart/form-data; boundary=---x

---x
Content-Disposition: form-data; name="fonteId"

7b1f…-NOSSA_ESTACOES
---x
Content-Disposition: form-data; name="provincia"

Huila
---x
Content-Disposition: form-data; name="municipio"

Lubango
---x
Content-Disposition: form-data; name="ficheiro"; filename="lubango.csv"
Content-Type: text/csv

Date,Precipitation
1991-01-01,12.4
1991-01-02,0.0
…
---x--
```

Em JavaScript:

```js
const f = new FormData();
f.append("fonteId", fonteId);
f.append("provincia", provincia);
f.append("municipio", municipio);
if (lat != null && lon != null) { f.append("latitude", String(lat)); f.append("longitude", String(lon)); }
f.append("ficheiro", ficheiro);           // um só
const r = await fetch("/api/v1/ficheiros-dados", { method: "POST", body: f, headers: { Authorization: `Bearer ${token}` } });
```

## 3. Prévia (200)

```json
{
  "loteId": "0c2d…",
  "estadoLote": "Validado",
  "jaImportado": false,
  "podeAceitar": true,
  "expiraEm": "2026-12-18T09:12:00Z",
  "formato": "nossa_serie_csv",
  "fonteId": "7b1f…",
  "fonteCodigo": "NOSSA_ESTACOES",
  "ficheiro": { "nome": "lubango.csv", "hash": "9f2c…", "linhas": 12700, "tamanhoBytes": 241300, "licenca": "Restrito" },
  "periodo": { "inicio": "1991-01-01", "fim": "2025-10-08", "dias": 12700 },
  "local": {
    "id": null, "codigo": "NOSSA_ESTACOES:HUILA_LUBANGO", "nome": "Lubango", "provincia": "Huila", "municipio": "Lubango",
    "latitude": -14.9, "longitude": 13.5, "criadoAgora": true, "coordenadasAproximadas": true,
    "origemCoordenadas": "CentroideProvincia", "estado": "PorValidar"
  },
  "resumo": {
    "linhas": 12700, "validas": 12580, "suspeitas": 41, "rejeitadas": 3, "emFalta": 76,
    "duplicadasIgnoradas": 0, "conflitosEmQuarentena": 0, "lacunas": 2
  },
  "avisos": ["COORDENADAS_APROXIMADAS: sem coordenadas no formulário; usado o centro da província. Confirme a estação depois."],
  "erros": [],
  "coberturaProvincia": {
    "provincia": "Huila", "provinciaNome": "Huíla",
    "estadoActual": "SoGrelha", "corTokenActual": "so_grelha",
    "estadoEstimado": "EstacaoParcial", "corTokenEstimado": "parcial",
    "explicacao": "Com esta série validada, Huíla passa a Estação parcial."
  }
}
```

O que mostrar ao utilizador:

- **Cabeçalho:** nome do ficheiro, linhas, período (`inicio` a `fim`) e a licença.
- **Local:** nome, província e município. Use `criadoAgora` para escrever "local novo" ou "acrescenta à série existente". Com `coordenadasAproximadas` mostre o selo "coordenadas aproximadas (centro da província)".
- **Contagens** (`resumo`): válidas, suspeitas, rejeitadas, em falta, duplicadas ignoradas e conflitos em quarentena. Um conflito em quarentena é um dia que já existia com outro valor: fica à espera do Gestor em `/qualidade/conflitos` e nunca substitui o valor antigo.
- **Avisos** (`avisos`, texto pronto) em amarelo. Não bloqueiam.
- **Erros** (`erros`) em vermelho. Quando há erros, `podeAceitar` é `false`: mostre só "Rejeitar".
- **Cobertura:** dois chips com a cor de `corTokenActual` e de `corTokenEstimado`, com uma seta entre eles, mais a `explicacao`.
- **Prazo:** "Esta prévia expira às {expiraEm}". Depois disso a aceitação devolve 409 `PREVIA_EXPIRADA`; volte a enviar o ficheiro.
- Com **`jaImportado: true`**, o ficheiro já tinha sido aceite para este local. Mostre "Ficheiro já importado" e esconda os botões: aceitar não teria efeito.

## 4. Aceitar ou rejeitar

```http
POST /api/v1/lotes/0c2d…/aceitar
```

```json
{
  "loteId": "0c2d…",
  "ingestao": { "gravadas": 12700, "jaExistentes": 0, "emQuarentena": 0, "locaisCriados": 1, "…": "…" },
  "trabalhoId": "5a1e…",
  "jaImportado": false,
  "coberturaProvincia": {
    "provincia": "Huila", "provinciaNome": "Huíla",
    "estadoActual": "SoGrelha", "corTokenActual": "so_grelha",
    "estadoEstimado": "SoGrelha", "corTokenEstimado": "so_grelha",
    "explicacao": "A estação está por validar: …"
  }
}
```

- Na aceitação, `estadoActual` é o estado de antes e `estadoEstimado` o de agora (o mapa já o mostra).
- `trabalhoId` é a avaliação de qualidade em segundo plano. Siga-a em `GET /api/v1/trabalhos/{trabalhoId}`.
- Uma estação com coordenadas exactas, aceite pelo **Gestor**, fica `Validado` logo na aceitação e a província sobe (por exemplo `SemDados` → `EstacaoParcial`). Com coordenadas aproximadas, ou aceite pelo Operador, fica `PorValidar` até ser confirmada em `POST /api/v1/locais-observacao/{id}/confirmar`.
- Depois de aceitar, refresque `GET /api/v1/cobertura/mapa`.

```http
POST /api/v1/lotes/0c2d…/rejeitar
Content-Type: application/json

{ "motivo": "Estação errada." }
```

A prévia, a aceitação e a rejeição ficam na auditoria (`PreverFicheiroDados`, `AceitarLote`, `RejeitarLote`).

## 5. Erros

Todos os erros vêm em `application/problem+json` com `codigo` e uma mensagem em português em `detail`. Os erros de campo trazem `errors`.

| Código | HTTP | Quando | O que fazer no ecrã |
|---|---|---|---|
| `NAO_AUTENTICADO` | 401 | sem sessão | ir para a entrada |
| — | 403 | perfil sem `PodeCarregarDados` | esconder o ecrã |
| `PROVINCIA_INVALIDA` | 400 | província fora das 21 | marcar o select |
| `MUNICIPIO_OBRIGATORIO` | 400 | município vazio ou longo demais | marcar o campo |
| `CAMPO_OBRIGATORIO` | 400 | sem `fonteId` | marcar o select |
| `COORDENADAS_INCOMPLETAS` / `COORDENADAS_INVALIDAS` / `COORDENADAS_FORA_DE_ANGOLA` | 400 | só uma coordenada, ilegível ou fora de Angola | marcar os campos |
| `LICENCA_INVALIDA` | 400 | licença diferente de `Restrito`/`Livre` | marcar o campo |
| `FICHEIRO_EM_FALTA` | 400 | nenhum ficheiro | pedir o ficheiro |
| `FICHEIRO_UNICO` | 400 | mais de um ficheiro | "Envie um ficheiro de cada vez." |
| `FICHEIRO_COM_FORMULAS` | 400 | células que começam por `=`, `+`, `-`, `@` como fórmula | "Exporte o CSV com valores, sem fórmulas." |
| `TIPO_FICHEIRO_INVALIDO` (e afins da verificação de uploads) | 400 | zip, Excel ou binário | "Envie um CSV de texto." |
| `FICHEIRO_DEMASIADO_GRANDE` | 413 | mais de 5 MB ou de 50 000 linhas | "Divida o ficheiro: uma estação, uma província." |
| `FORMATO_NAO_RECONHECIDO` | 422 | colunas que não se reconhecem | mostrar `errors.colunasEncontradas` e `errors.camposEsperados` |
| `MAPEAMENTO_DE_OUTRA_FONTE` | 400 | `mapeamentoId` de outra fonte | limpar o campo |
| `FICHEIRO_JA_IMPORTADO_NOUTRO_LOCAL` | 409 | o mesmo ficheiro já entrou para outro local | mostrar a mensagem (diz qual) |
| `LOTE_REJEITADO` | 409 | o mesmo ficheiro foi rejeitado antes | "Corrija o ficheiro e envie-o de novo." |
| `PREVIA_EXPIRADA` | 409 | aceitar depois do prazo da prévia | voltar a enviar o ficheiro |
| `LIMITE_EXCEDIDO` | 429 | demasiados envios por minuto | esperar `Retry-After` segundos |

Exemplos:

```json
// 400 PROVINCIA_INVALIDA
{ "title": "Pedido inválido", "status": 400, "detail": "Escolha uma das 21 províncias (lista em GET /api/v1/provincias).",
  "errors": { "provincia": ["Escolha uma das 21 províncias (lista em GET /api/v1/provincias)."] }, "codigo": "PROVINCIA_INVALIDA" }

// 400 MUNICIPIO_OBRIGATORIO
{ "title": "Pedido inválido", "status": 400, "detail": "Indique o município (ou outra região dentro da província).",
  "errors": { "municipio": ["Indique o município (ou outra região dentro da província)."] }, "codigo": "MUNICIPIO_OBRIGATORIO" }

// 400 FICHEIRO_UNICO
{ "title": "Pedido inválido", "status": 400, "detail": "Envie um ficheiro de cada vez.",
  "errors": { "ficheiro": ["Envie um ficheiro de cada vez."] }, "codigo": "FICHEIRO_UNICO" }

// 413 FICHEIRO_DEMASIADO_GRANDE
{ "title": "Ficheiro demasiado grande", "status": 413,
  "detail": "O ficheiro passa o limite (5 MB e 50000 linhas). Envie um ficheiro de cada vez: uma estação, uma província.",
  "errors": { "ficheiro": ["6291456 bytes, 61000 linhas de dados."] }, "codigo": "FICHEIRO_DEMASIADO_GRANDE" }

// 422 FORMATO_NAO_RECONHECIDO
{ "title": "Formato não reconhecido", "status": 422, "detail": "Não se reconhecem as colunas do ficheiro.",
  "errors": {
    "colunasEncontradas": ["Dia", "Chuva", "Notas"],
    "camposEsperados": ["Date (data, obrigatória)", "Precipitation (mm, obrigatória)", "Station Name (opcional)",
                        "Lat. e Lon. (opcionais, com Station Name)", "Alt. (opcional)"] },
  "codigo": "FORMATO_NAO_RECONHECIDO" }

// 409 PREVIA_EXPIRADA (na aceitação)
{ "status": 409, "detail": "A prévia expirou (24 h). Envie o ficheiro de novo.", "codigo": "PREVIA_EXPIRADA" }
```

## 6. Avisos da prévia (não bloqueiam)

| Aviso | Significado |
|---|---|
| `COORDENADAS_APROXIMADAS` | sem coordenadas: usado o centro da província; a estação fica por validar |
| `COORDENADA_FORA_DA_PROVINCIA` | as coordenadas caem fora da província escolhida; confirme a província |
| `PROVINCIA_DUVIDOSA` | a estação do ficheiro parece de outra província |
| `ESTACAO_NOVA_POR_VALIDAR`, `LACUNAS`, `SALTO_IMPROVAVEL`, … | os mesmos do relatório de lotes (`docs/API.md`, P1d) |

## 7. Estados da cobertura e cores

Use o `corToken` e não o nome do estado, para que a paleta fique no design system.

| Estado | `corToken` | Texto curto |
|---|---|---|
| `SemDados` | `sem_dados` | Sem dados |
| `SoGrelha` | `so_grelha` | Só grelha de satélite |
| `EstacaoParcial` | `parcial` | Estação parcial |
| `Calibrada` | `calibrada` | Calibrada |

## 8. Selects

- `GET /api/v1/provincias` dá os 21 valores com o nome para mostrar (`Huila` → "Huíla").
- `GET /api/v1/fontes` dá as fontes. Mostre só as de estações (`tipo = Estacao`); por omissão a de código `NOSSA_ESTACOES`.
