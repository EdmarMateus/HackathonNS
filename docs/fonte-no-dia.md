# Fonte nova no dia do evento

Objectivo: aceitar em menos de uma hora uma fonte entregue durante o evento (INAMET, GGPEN, NOSSA ou outra) **sem alterar código**. O sistema recebe o ficheiro como está, mostra o que encontrou, deixa-nos dizer como se lê e só depois o deixa entrar. Mesmo aceite, a fonte fica **em sombra**: é comparada, mas não decide pagamentos até passar o gate de homologação.

Todas as rotas estão em `/api/v1`, no grupo do Swagger correspondente. Cada passo fica na auditoria (`GET /api/v1/auditoria?entidade=LoteImportacao`).

## 0. Antes de receber o ficheiro: perguntas a quem entrega

Faça estas perguntas e escreva as respostas (servem para o mapeamento e para a justificação na auditoria). **Sem resposta, fica "por confirmar"; nunca se adivinha.**

| # | Pergunta | Porque importa | Onde vai |
|---|---|---|---|
| 1 | **Unidade** dos valores: mm por dia, mm no período, polegadas, ou acumulado desde as 00h? | Polegadas lidas como mm dão chuva 25× menor; um acumulado somado dá chuva a mais | `unidade` |
| 2 | **Fuso horário** das datas e horas: hora de Angola (UTC+1) ou UTC? | Uma hora de diferença muda o dia de leituras perto da meia-noite | `fusoHorario` |
| 3 | **Início do dia** de observação: 00h, 06h, 09h? A data é do dia em que se leu (fecha o dia anterior) ou do dia medido? | Pluviómetros lidos às 09h atribuem a chuva ao dia anterior | `horaInicioDia`, `dataDoValor` |
| 4 | **Código de falta**: vazio, -9999, -99, NA, outro? Há zeros que querem dizer "não medido"? | Falta nunca pode virar zero (zero é seca medida) | `codigosEmFalta` |
| 5 | **Versão** dos dados: preliminar ou final? Vão ser revistos? Com que nome/data de versão? | Uma revisão entra como versão nova, sem apagar a anterior | `versaoConjunto`, `qualidade` |
| 6 | **Definição de estação**: código de cada uma, coordenadas (graus decimais WGS84), altitude, província. É estação, posto udométrico ou célula de grelha? | Sem coordenadas não há local; estações novas ficam por validar | `estacoes` |
| 7 | **Licença** e citação: podemos usar, guardar e mostrar? Quem citar? | Fica registada na fonte | `licenca` (POST /fontes) |
| 8 | Formato da **data** (dd/MM/aaaa ou MM/dd/aaaa?), separador decimal, linhas de título no topo | Datas até ao dia 12 são ambíguas | `formatoData`, `decimal`, `linhasSaltar` |
| 9 | Período coberto e se há lacunas conhecidas | Confere com a completude do relatório | — |
| 10 | Se é **grelha** (xlsx/NetCDF/GeoTIFF): resolução, variável, unidade do ficheiro, CRS | Decide se passa pelo extractor | configuração do extractor |

## 1. Registar a fonte (1 min)

```http
POST /api/v1/fontes
{ "codigo": "INAMET-EVENTO", "nome": "INAMET, entrega do evento", "tipo": "Estacao",
  "resolucaoTemporal": "Diaria", "licenca": "uso no hackathon, citar INAMET" }
```

Fica `Quarentena`, papel `Sombra`, adaptador `ImportadorFicheiro`. Se a fonte já existe, use o `id` dela (`GET /api/v1/fontes`).

## 2. Se o ficheiro for xlsx, NetCDF ou GeoTIFF: converter para canónico (5–10 min)

O .NET só lê CSV, JSON e o canónico. Para os outros formatos, copie `tools/extrair_para_canonico.exemplo.json`, preencha-o com as respostas da secção 0 e corra:

```bash
cd tools
python3 extrair_para_canonico.py --config entrega.json --entrada chuva.xlsx --saida chuva_canonico.csv
```

O script pára com um código se encontrar um negativo, um texto que não é número ou uma estação sem ponto: não corrige nada em silêncio. Ver `tools/README.md`.

## 3. Receber o ficheiro (1 min)

```bash
curl -F "fonteId=<id>" -F "ficheiro=@chuva.csv" http://localhost:5000/api/v1/lotes
```

O original fica guardado tal como chegou, com sha256 (`armazenamentoRef = ficheiros_recebidos/{hash}`), e o lote fica `EmQuarentena`. Enviar o mesmo ficheiro outra vez devolve o mesmo lote.

## 4. Inspeccionar (2 min)

```http
POST /api/v1/lotes/{id}/inspeccionar
```

Devolve: formato, codificação, separador, linhas de título, colunas prováveis, layout (longo ou dias em colunas), formato de data e se é ambíguo, intervalo de datas, locais (e quais são desconhecidos), unidade provável com a razão, códigos de falta suspeitos, duplicados, dias em lacuna, saltos, negativos e valores acima do tecto. Cria um **mapeamento proposto** (versão nova, `Rascunho`) e a lista **`porConfirmar`**: é a lista do que perguntar à fonte, se ainda não perguntou.

## 5. Corrigir o mapeamento (5–15 min)

Pegue no `config` do mapeamento proposto, corrija-o com as respostas da secção 0 e grave:

```http
PUT /api/v1/mapeamentos/{id}
{ "config": { ... }, "motivo": "Confirmado com o INAMET às 10h20: polegadas, -9999 é falta, dia começa às 06h." }
```

Cada PUT cria a **versão seguinte**; a anterior não muda. Campos do `config`:

| Campo | Exemplo | Nota |
|---|---|---|
| `codificacao` | `"utf-8"`, `"windows-1252"` | |
| `separador`, `decimal` | `";"`, `","` | |
| `linhasSaltar` | `1` | linhas de título antes do cabeçalho |
| `layout` | `"Longo"` ou `"Largo"` | Largo = um mês por linha, dias em colunas |
| `colunas` | `{ "estacao": "Posto", "data": "Dia", "valor": "Chuva" }` | Largo: `ano`, `mes`; opcionais `hora`, `latitude`, `longitude`, `altitude` |
| `colunasDias` | `"D{dia:00}"` | só no Largo |
| `caminhoRegistos` | `"dados.registos"` | só JSON |
| `formatoData`, `formatoHora` | `"dd/MM/yyyy"`, `"yyyy-MM-dd HH:mm"` | formatos .NET |
| `fusoHorario` | `"Africa/Luanda"` (por defeito) | |
| `horaInicioDia` | `0`, `6`, `9` | início do dia de observação, **a confirmar com a fonte** |
| `dataDoValor` | `"InicioDoDia"` ou `"FimDoDia"` | FimDoDia: a data é a da leitura e o valor é do dia anterior |
| `unidade` | `"mm"`, `"mm_dia"`, `"polegadas"`, `"acumulado_desde_00h"` | o acumulado é desacumulado pela diferença com a leitura anterior do mesmo dia |
| `codigosEmFalta` | `["", "-9999", "NA"]` | vazio é sempre falta |
| `granularidade`, `acumulacao` | `"Diaria"`, `"Soma"` | `Nenhuma`: uma leitura por dia, mais é erro |
| `versaoConjunto`, `qualidade` | `"entrega-1"`, `"Preliminar"` | a versão gravada é `{versaoConjunto}-m{versão do mapeamento}` |
| `estacoes` | `{ "LUB01": { "codigo": "EVT-LUBANGO", "latitude": -14.92, "longitude": 13.49, "provincia": "Huila" } }` | tabela de códigos da fonte → `LocalObservacao` |

Exemplos completos, um por formato (longo diário em mm, largo com dias em colunas, acumulado desde as 00h, polegadas com -9999), com o resultado esperado de cada: `Backend/tests/CadeLabs.Tests/Fontes/`.

## 6. Validar em seco (1 min, repetir com o passo 5 até não haver erros)

```http
POST /api/v1/lotes/{id}/validar
```

Aplica o mapeamento **sem escrever nada** e devolve o relatório com contagens e até 5 exemplos por ocorrência:

- **Erros** (impedem aceitar): valores negativos, acima do tecto físico, ilegíveis, datas ilegíveis, dias que não existem, o mesmo dia com valores diferentes, acumulado que desce, estações sem coordenadas ou fora de Angola, e as regras do contrato `observacao_v1`.
- **Avisos** (não impedem, mas têm de ser lidos): completude por local e período, lacunas, dia repetido com o mesmo valor, saltos improváveis, locais fora da província indicada ou no mesmo ponto, estações novas (ficam `PorValidar`) e **unidade suspeita** (máximo anual abaixo de 100 mm, ou todos os valores múltiplos de 0,1 polegada).

Sem erros, o lote passa a `Validado`. Nada é corrigido em silêncio: se um valor está errado, corrige-se o mapeamento (ou pede-se outro ficheiro), nunca o número.

## 7. Aceitar (1 min)

```http
POST /api/v1/lotes/{id}/aceitar
```

Grava as observações no contrato `observacao_v1`, ligadas ao lote. A fonte passa de `Quarentena` a `Sombra` e recebe papel **Sombra** em cada província com locais no lote. As estações novas ficam `PorValidar`: confirme-as com

```http
GET  /api/v1/locais-observacao?estado=PorValidar
POST /api/v1/locais-observacao/{id}/confirmar   { "motivo": "Coordenadas conferidas com o INAMET." }
```

Aceitar duas vezes o mesmo ficheiro não duplica nada.

## 8. Se algo correu mal: reverter

```http
POST /api/v1/lotes/{id}/reverter   { "motivo": "Afinal eram polegadas." }
```

Apaga **só** as observações deste lote; o original e os mapeamentos ficam. Depois: corrija o mapeamento (nova versão), valide e aceite outra vez. A versão anterior do mapeamento não se perde.

## 9. Para a fonte decidir: margem e gate (depois do evento ou com dados suficientes)

1. Calcule a margem contra a referência (estações INAMET = erro; outra fonte estimada = só discordância):
   ```http
   POST /api/v1/fontes/{id}/margens?contra={inametId}&regiao=CentroSul&inicio=2025-10-01&fim=2026-03-31
   ```
   Grava uma `MargemErroFonte` (`Proposta`) com viés, EAM, RMSE, correlação, N, completude e o método.
2. Mude o papel com motivo:
   ```http
   PUT /api/v1/atribuicoes/{id}/papel   { "papel": "Confirmacao", "motivo": "…", "margemErroFonteId": "…" }
   ```
   O gate lê **a margem gravada** (nunca um cálculo na hora) e compara-a com os parâmetros `FONTE_GATE_VIES_MAX_MM`, `FONTE_GATE_EAM_MAX_MM`, `FONTE_GATE_CORRELACAO_MIN`, `FONTE_GATE_COMPLETUDE_MIN_PCT` e `FONTE_GATE_PENTADAS_MIN` (`GET /api/v1/parametros`). Sem parâmetro em vigor: `PARAMETRO_EM_FALTA`. Algum critério falha: `GATE_NAO_CUMPRIDO`, com o critério e o valor. Se passar, a atribuição guarda o Id da margem, a fonte fica `Provisoria` e a auditoria regista os valores, os limites e o estado dos parâmetros.

Os critérios estão **Provisórios** (valores de partida, não medidos) até a NOSSA os confirmar com `PUT /api/v1/parametros/{codigo}`.

## 10. Camadas geográficas (GGPEN)

```bash
curl -H "Content-Type: application/geo+json" --data-binary @limites.geojson "http://localhost:5000/api/v1/camadas?nome=Perimetros&origem=GGPEN"
```

Aceita Polygon e MultiPolygon (com buracos), com coordenadas na ordem **[longitude, latitude]**; se a ordem parecer trocada, avisa. Depois: `GET /api/v1/camadas/{id}/contem?latitude=&longitude=` ou `GET /api/v1/parcelas/{id}/limites?camadaId=`. A geometria é plana em graus WGS84, sem biblioteca externa: serve para "está dentro?", não para áreas. Se forem precisas áreas ou projecções, troca-se a implementação de `IGeoService` (NetTopologySuite ou PostGIS) sem mudar as rotas.

## Lista rápida (para imprimir)

- [ ] Perguntas 1–8 respondidas e escritas
- [ ] `POST /fontes` (ou id da fonte existente)
- [ ] xlsx/NetCDF/GeoTIFF → `extrair_para_canonico.py`
- [ ] `POST /lotes` → `EmQuarentena`
- [ ] `POST /lotes/{id}/inspeccionar` → ler `porConfirmar`
- [ ] `PUT /mapeamentos/{id}` com motivo
- [ ] `POST /lotes/{id}/validar` até 0 erros; ler os avisos
- [ ] `POST /lotes/{id}/aceitar` → fonte em Sombra
- [ ] Confirmar estações `PorValidar`
- [ ] (Depois) margem + gate para sair de sombra
