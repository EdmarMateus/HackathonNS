# Substituir uma fonte de chuva

Este guia explica como pôr uma fonte nova a decidir no lugar de outra sem alterar código. Uma fonte nova é dados e configuração:

- uma linha em `fontes_dados`, com o `TipoAdapter` e o `ConfigJson`;
- os seus papéis em `atribuicoes_fonte`;
- ficheiros que cumprem o contrato `observacao_v1`.

Nenhum service conhece o nome de uma fonte; o teste `NenhumServiceTemIfPorNomeDeFonte` confirma isso.

Percurso: extractor → contrato → sombra → comparação → homologação → mudança de papel.

Todos os pedidos usam o prefixo `/api/v1`. Os erros chegam em ProblemDetails com `codigo` e `errors` por campo.

---

## 1. Extractor

O extractor fica fora da API. Descarrega o produto da origem e escreve um ficheiro no contrato. Exemplo: `tools/extrair_chuva.py` para CHIRPS, ERA5-Land e TAMSAT.

O extractor tem de:

1. **Guardar o bruto sem o alterar** e calcular o `sha256` do ficheiro original. Esse valor vai em `hashBruto` em todas as linhas que saem desse ficheiro.
2. **Converter para milímetros e UTC.** O início do dia de observação, o fuso horário, os códigos de valor em falta e o formato de data ficam no extractor ou no mapeamento (P1d), nunca na API.
3. **Escrever `null` quando não há valor**, com `qualidade = EmFalta`. Um valor em falta nunca é `0`, e o esquema recusa `0` com `EmFalta`.
4. **Usar períodos alinhados:** dia, pêntada (1–5, 6–10, …, 26–fim do mês) ou década (1–10, 11–20, 21–fim do mês). O `inicio` conta e o `fim` não (o dia 1 vai de `2026-11-01T00:00:00Z` a `2026-11-02T00:00:00Z`).

> O `tools/extrair_chuva.py` ainda escreve o CSV antigo de 6 colunas. Tem de passar a escrever o formato abaixo (ver "Por fazer").

## 2. Contrato `observacao_v1`

- Esquema: `Backend/docs/contratos/observacao_v1.json` (JSON Schema 2020-12). A API também o serve em `GET /contratos/observacao_v1`.
- Cada observação é validada contra o esquema antes de qualquer regra de negócio. Se uma linha falha, nada é gravado.

| Campo | Tipo | Notas |
|---|---|---|
| `fonte` | texto | Código da fonte em `fontes_dados` (ex.: `CHIRPS`) |
| `versaoConjunto` | texto | Versão do produto (ex.: `v3.0-prelim`, `v3.0-final`) |
| `local.tipo` | `Estacao` \| `Celula` | |
| `local.codigo` | texto ≤ 80 | Se não existir, é criado (com auditoria) desde que esteja em Angola |
| `local.latitude`, `local.longitude` | número | Têm de coincidir com o local existente (tolerância em `Observacoes:ToleranciaCoordenadasGraus`) |
| `local.altitude` | número \| null | |
| `inicio`, `fim` | `aaaa-MM-ddTHH:mm:ssZ` | UTC, à meia-noite; `fim` excluído |
| `granularidade` | `Diaria` \| `Pentada` \| `Decada` | Tem de bater com o período e com a resolução da fonte |
| `milimetros` | número ≥ 0 \| null | Máximo de casas decimais e valor plausível vêm da configuração |
| `qualidade` | `Actualizado` \| `Preliminar` \| `Atrasado` \| `EmFalta` | `null` ⇔ `EmFalta` |
| `hashBruto` | 64 hexadecimais | sha256 do ficheiro bruto de origem |

**CSV** (`,` ou `;`; as linhas com `#` são ignoradas):

```csv
fonte,versaoConjunto,localTipo,localCodigo,latitude,longitude,altitude,inicio,fim,granularidade,milimetros,qualidade,hashBruto
CHIRPS,v3.0-final,Estacao,INAMET-LUBANGO,-14.9177,13.4925,1760,2026-11-01T00:00:00Z,2026-11-02T00:00:00Z,Diaria,12.5,Actualizado,81922a77…
CHIRPS,v3.0-final,Estacao,INAMET-LUBANGO,-14.9177,13.4925,1760,2026-11-02T00:00:00Z,2026-11-03T00:00:00Z,Diaria,NA,EmFalta,81922a77…
```

**JSON**:

```json
{ "contrato": "observacao_v1",
  "observacoes": [ { "fonte": "CHIRPS", "versaoConjunto": "v3.0-final",
      "local": { "tipo": "Estacao", "codigo": "INAMET-LUBANGO", "latitude": -14.9177, "longitude": 13.4925, "altitude": 1760 },
      "inicio": "2026-11-01T00:00:00Z", "fim": "2026-11-02T00:00:00Z", "granularidade": "Diaria",
      "milimetros": 12.5, "qualidade": "Actualizado", "hashBruto": "81922a77…" } ] }
```

Há exemplos completos, com o resultado esperado, em `Backend/tests/CadeLabs.Tests/Contratos/`.

**Envio:** `POST /observacoes/importar` com o ficheiro em multipart (campo `ficheiro`), `text/csv` ou `application/json`. Importar o mesmo ficheiro duas vezes não duplica nada. Para uma fonte com adaptador que vai buscar os dados (pull), use `POST /fontes/{id}/ingerir?localId&inicio&fim`.

**Uma mudança incompatível** (um campo novo obrigatório, outro significado, outra unidade) cria `observacao_v2`:

1. o esquema vai para `docs/contratos/observacao_v2.json`;
2. uma classe nova `ContratoObservacaoV2 : IContratoObservacao` converte para o modelo interno;
3. regista-se em `DependencyInjection`.

O ficheiro diz qual contrato usa (o campo `contrato` no JSON), e as duas versões funcionam em paralelo.

### Adaptador

Cada fonte tem um `TipoAdapter`, que é a chave do adaptador, e um `ConfigJson` com os parâmetros do adaptador. **Os segredos nunca vão no ConfigJson.** O `IAdapterFactory` resolve o adaptador pela chave.

| Chave | O que faz | `ConfigJson` |
|---|---|---|
| `ImportadorFicheiro` | Lê CSV/JSON do contrato enviado por ficheiro | não usa |
| `FonteSimulada` | Gera cenários de demonstração (pull) | `{ "fonte", "versao", "cenarios": [ { "nome", "local", "inicio", "milimetros": [..] } ] }`; vazio usa os de `appsettings` |

Um adaptador novo é uma classe que implementa `IFonteClimaticaAdapter` e é registada no DI. A partir daí, qualquer fonte usa-o mudando só o `TipoAdapter`.

## 3. Sombra

Uma fonte nova entra **em Sombra** na região onde vai ser avaliada. É ingerida e comparada, mas **nunca decide**. O teste `FonteEmSombra_EComparadaMasNaoAlteraOConsenso` confirma isso.

```http
PUT /api/v1/atribuicoes/{atribuicaoId}/papel
{ "papel": "Sombra", "motivo": "Avaliação da fonte X na região R6 durante a época 2026/27." }
```

Também se pode atribuir directamente na seed/BD (`atribuicoes_fonte`, papel `Sombra`).

O que cada papel faz no consenso (`GET /consenso?provincia&localId&inicio&fim`):

| Papel | Entra na decisão? | Aparece na explicação? |
|---|---|---|
| `Principal` | Sim, primeiro (por prioridade) | Sim |
| `Contingencia` | Sim, quando a principal não tem valor | Sim |
| `Confirmacao` | Não | Sim, com a diferença |
| `Sombra` | Não | Sim, com a diferença |
| `Desactivada` | Não | Não |

Para decidir, uma fonte tem também de estar activa e com estado `Provisoria` ou `Homologada`.

## 4. Comparação

```http
GET /api/v1/fontes/{novaId}/comparacao?contra={actualId}&regiao=CentroSul&inicio=2010-01-01&fim=2020-12-31
```

O pedido compara as duas fontes em cada local da região e devolve, por pêntada:

- os mm da fonte A e da fonte B, e a diferença (A − B);
- o resumo:
  - **viés médio** (média de A − B, em mm, com 1 casa);
  - **correlação de Pearson** (4 casas, só com ≥ 3 pares);
  - **número de pêntadas em falta** (uma das duas sem valor).

Os dados diários só somam se a pêntada estiver completa. Um dia em falta deixa a pêntada em falta e nunca soma parcial. Usa-se a versão `Final` mais recente, ou a mais recente se não houver final. A comparação usa sempre os milímetros originais.

O período máximo está em `Observacoes:MaxDiasComparacao`.

## 5. Homologação

Com a comparação em mão, um analista regista a decisão:

```http
PUT /api/v1/fontes/{id}/estado
{ "estado": "Homologada", "motivo": "Viés −0,4 mm/pêntada e r = 0,91 contra INAMET em R6, 2010–2020 (relatório X)." }
```

O motivo deve ter os números e o método (regra 16). Fica no `RegistoAuditoria` com o antes e o depois.

**Calibração (opcional).** Se a fonte tem um viés sistemático, cria-se uma `CalibracaoFonte` com:

- a fonte e a região;
- o método `FactorMultiplicativo` com `ParametrosJson = { "factor": 1.08 }`;
- o período de referência;
- uma versão.

Fica em `Rascunho` até ser `Homologada`, e só uma calibração homologada se aplica. A calibração escreve `MilimetrosCalibrados` e `CalibracaoId`. **Os milímetros originais nunca mudam.**

O consenso usa o valor calibrado quando existe e diz-o na explicação. `MapeamentoPorQuantis` existe no enum, mas ainda não está implementado: devolve `METODO_NAO_IMPLEMENTADO`.

## 6. Mudança de papel

A troca faz-se em dois pedidos, cada um com motivo e cada um auditado:

```http
PUT /api/v1/atribuicoes/{atribuicaoDaActual}/papel
{ "papel": "Contingencia", "motivo": "Substituída pela fonte X (homologação de 2026-12-14)." }

PUT /api/v1/atribuicoes/{atribuicaoDaNova}/papel
{ "papel": "Principal", "motivo": "Homologada em R6; passa a principal." }
```

A partir do pedido seguinte, o consenso usa a fonte nova, sem deploy nem alteração de código. O teste `TrocarOPapelPrincipalEntreDuasFontes_MudaAFonteUsadaSemAlterarCodigo` confirma isso.

Para voltar atrás, repete-se a troca ao contrário; a auditoria guarda o histórico.

Erros possíveis:

- `MOTIVO_OBRIGATORIO`;
- `PAPEL_INVALIDO`;
- `ATRIBUICAO_DUPLICADA` (a fonte já tem esse papel na província).

---

## Por fazer

- `tools/extrair_chuva.py` tem de escrever o CSV v1 com `hashBruto` do ficheiro de origem.
- Ainda não há endpoints para criar ou homologar uma `CalibracaoFonte`; hoje faz-se por seed ou BD.
- Não há um limiar de divergência entre fontes no consenso. As diferenças só são reportadas, porque o limiar tem de viver em `ParametroActuarial` (P3a), que ainda não existe.
- O onboarding de ficheiros de formato desconhecido (mapeamentos) é o P1d.
