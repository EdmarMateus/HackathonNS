# tools/

Ferramentas auxiliares em Python 3, fora do build .NET. Não são chamadas pelo backend.

## extrair_chuva.py

Extrai séries de chuva acumulada para os 7 pontos de região (R1 a R7) e os 3 pontos de teste (T1 a T3), desde 1981 até hoje, e escreve CSV no contrato `observacao_v1` (P1c).

| Chave | Fonte | Período | Granularidade | Licença |
|---|---|---|---|---|
| `chirps` | CHIRPS v3.0, subconjunto África, 0,05° | 1981 → ~2 dias após cada pêntada | pêntada | CC BY 4.0 |
| `era5land` | ERA5-Land hourly time-series, 0,1° | 1950 → ~6 dias atrás | diária (desacumulada) | CC BY 4.0 (CC-BY do CDS) |
| `tamsat` | TAMSAT v3.1, 0,0375° (opcional) | 1983 → ~2 dias atrás | diária | CC BY 4.0 |

Os dados são de terceiros. **Cada CSV traz na primeira linha o cabeçalho de colunas e, a seguir, linhas `#` com a licença, a citação obrigatória, o mapeamento e os pontos.** O importador ignora as linhas `#`. Quem publicar resultados tem de citar as fontes, como indicado em cada ficheiro.

### Instalação

```bash
cd tools
python3 -m venv .venv && . .venv/bin/activate
pip install -r requirements.txt
python3 -m unittest -v test_extrair_chuva.py     # testes das funções puras (sem rede, só biblioteca padrão)
```

Só o ERA5-Land pede uma chave pessoal do Copernicus. Para a obter, crie uma conta no Climate Data Store e siga https://cds.climate.copernicus.eu/how-to-api: grave `url` e `key` em `~/.cdsapirc`, **fora do repositório**. Aceite também a licença CC-BY na página do conjunto (separador *Download*). A chave nunca entra no repositório nem em `extrair_chuva.json`.

### Uso

```bash
# 1. Sempre primeiro: o que vai ser lido e quanto pesa (só lê as listagens; não descarrega dados)
python3 extrair_chuva.py --plano --fontes chirps,era5land,tamsat

# 2. Teste pequeno
python3 extrair_chuva.py --fontes chirps --inicio 2024-01-01 --fim 2024-01-31

# 3. Série completa (1981 → hoje)
python3 extrair_chuva.py --fontes chirps,era5land
python3 extrair_chuva.py --fontes tamsat --aceito-descarga-grande    # ~21 GB, ver abaixo
```

Opções: `--inicio`/`--fim` (AAAA-MM-DD), `--pontos R1,T2`, `--saida` (por omissão `tools/saida/`), `--cache` (por omissão `tools/.cache/`), `--manter-brutos` (guarda os netCDF do TAMSAT).

Volumes medidos com `--plano` em 2026-12-14 (período completo, 10 pontos):

| Fonte | Pedidos | Volume | Tempo indicativo |
|---|---|---|---|
| CHIRPS | 3 305 ficheiros (3 300 finais, 5 preliminares) | ~190 MB, **estimativa** (leitura parcial: cabeçalho e as linhas dos pontos de cada GeoTIFF de ~3 MB) | 1 a 2 h; o servidor do CHC responde 429 quando há pedidos a mais, e a ferramenta espera e tenta de novo |
| ERA5-Land | 10 pedidos ao CDS (um por ponto) | ~150 MB, **estimativa** | depende da fila do CDS |
| TAMSAT | 16 054 ficheiros diários de ~1,3 MB | **~21 GB** | horas; pede `--aceito-descarga-grande` |

No TAMSAT, ler só o ponto por HTTP funciona, mas demorou 9 s por ficheiro no teste (~40 h para a série completa). Por isso a ferramenta descarrega cada ficheiro, lê os 10 pontos e apaga-o, guardando em cache só os valores e o sha256. Qualquer fonte acima de `limite_mb_sem_confirmacao` (500 MB) pára e pede `--aceito-descarga-grande`.

A extracção pode ser retomada. Cada ficheiro lido fica em `.cache/` e uma nova corrida só lê o que falta.

### Saída

- `saida/observacao_v1_<FONTE>_<AAAAMMDD>_<AAAAMMDD>.csv`: cada ficheiro tem no máximo `max_linhas_por_ficheiro` (20 000, igual a `Observacoes:MaxLinhasPorFicheiro` no backend), contando com as linhas `#`. A série completa do CHIRPS dá 2 ficheiros; a do ERA5-Land, ~9.
- `saida/manifesto_<FONTE>.json`: cadeia completa, com o URL de cada ficheiro de origem (estado final ou preliminar), o pedido exacto ao CDS com o sha256 do CSV recebido, o sha256 de cada netCDF do TAMSAT, o mapeamento usado, os pontos e o sha256 de cada CSV escrito.
- `mm` vazio = em falta, nunca zero: código `-9999`, célula no mar ou dia ERA5 com alguma hora em falta.
- `versao`: `v3.0-final` ou `v3.0-prelim` (CHIRPS; a preliminar é substituída pela final cerca de 3 semanas depois do fim do mês), `ts-doi-ee82e357` (ERA5-Land) e `v3.1-rfe` (TAMSAT).

### Regras de cada fonte (todas no mapeamento `extrair_chuva.json`, nenhuma no código)

**CHIRPS v3.0.** Os nomes vêm das listagens oficiais, lidas em cada corrida: `pentads/africa/tifs/chirps-v3.0.AAAA.MM.P.tif` (final) e `prelim/pentads/africa/tifs/` (preliminar). Usa-se o final quando existe e, senão, o preliminar. As pêntadas são 1–5, 6–10, 11–15, 16–20, 21–25 e 26 ao fim do mês, iguais a `PeriodoObservacao` no backend. Lê-se o valor da célula de 0,05° que contém o ponto. O GeoTIFF não declara nodata: `-9999` e valores negativos contam como em falta. A unidade (mm por pêntada) vem da documentação do CHC, não do ficheiro.

**ERA5-Land (desacumulação).** A documentação ERA5-Land (secção *Accumulations*) diz que a precipitação total `tp` está acumulada desde as 00 UTC, e que o passo das 00 UTC contém as 24 h do dia anterior. A ferramenta calcula o incremento horário (às 01 UTC é `acc(01)`; nas outras horas é `acc(t) − acc(t−1h)`) e soma os 24 incrementos de cada dia de observação. Com `inicio_dia_utc_horas = 0`, o total do dia D é exactamente `acc(D+1, 00 UTC)`, e há um teste que o prova. Converte m → mm com `factor_para_mm = 1000`. Com uma hora em falta, o dia fica em falta. Diferenças negativas até `tolerancia_negativa_m` (ruído numérico) contam-se no manifesto. Uma descida maior pára com `NAO_ACUMULADO`, porque nesse caso a série não está acumulada como se assume. O último dia completo vem do formulário oficial do CDS (`maxEnd`). O pedido segue esse formulário: `variable`, `location {latitude, longitude}`, `date "início/fim"`, `data_format "csv"`. Os nomes das colunas do CSV do CDS não foram vistos (falta a chave) e estão configurados em `colunas_tempo`/`colunas_valor`. Se não baterem, a ferramenta pára com `ERA5_COLUNAS` e mostra as que recebeu.

**TAMSAT v3.1.** O caminho é `daily/AAAA/MM/rfeAAAA_MM_DD.v3.1.nc` em `gws-access.jasmin.ac.uk`, ligado da página de dados da Universidade de Reading. Usa-se a variável `rfe`, que a Reading recomenda para validação (`rfe_filled` preenche os dias recuperados). O valor é o da célula mais próxima. Os ficheiros declaram `units = mm` e `day_begins = 06:15` (UTC), ambos guardados no manifesto. No observacao_v1 só fica a data, por isso o dia TAMSAT não coincide com o dia UTC do ERA5-Land. Ter isso em conta ao comparar fontes.

### Pontos (`pontos` em `extrair_chuva.json`) [A CONFIRMAR]

- **R1 a R7**: os polígonos das regiões do INAMET não estão no repositório, por isso o "centróide" é a **média das coordenadas das capitais** de cada região (`CatalogoProvincias`). A média de R3 (Benguela e Cuanza Sul) caía no mar, e foi trocada pela célula CHIRPS em terra mais próxima, a 5,8 km. É uma aproximação e deve ser substituída quando houver polígonos.
- **T1 a T3**: Lubango (célula dos testes do backend), Huambo (estação de exemplo, cenário B) e Ondjiva (sul semiárido). Escolhidos por mim: confirmar.
- `local` é o código da célula de 0,05° do backend (`FonteChuva.Celula`, por exemplo `CHIRPS:-14.925:13.475`), o mesmo para as três fontes. O ponto real de cada grelha (ERA5 0,1°, TAMSAT 0,0375°) fica no manifesto.

### Antes de importar no backend

1. **Locais.** O importador recusa códigos que não existam (`LOCAL_DESCONHECIDO`). As células R1–R7 e T2–T3 ainda não estão no seed de `LocalObservacao`.
2. **Granularidade.** O seed declara a fonte `CHIRPS` com `ResolucaoTemporal = Diaria`, e estas linhas são pêntadas (`GRANULARIDADE_DIFERENTE_DA_FONTE`). É preciso mudar o seed para `Pentada` ou criar uma fonte própria para as pêntadas. Isto é uma decisão de dados, não da ferramenta.
3. **TAMSAT.** Está em `Sombra` e inactiva. Importa, mas não decide pagamentos (regra 19).

### Erro dos dados

Esta ferramenta só extrai. Não afirma nenhuma precisão das fontes: viés, erro absoluto médio, RMSE e correlação por fonte e região medem-se contra estações (INAMET) quando houver séries, e o risco de base estima-se no backtest.

## inamet_prep.py e chirps_cog.py (séries do piloto, Anexo A)

```bash
# 1. Normaliza as 13 estações (DATA_DIR, por defeito ./data) e escreve out/qualidade.md; não toca na BD
.venv/bin/python inamet_prep.py
# 2. CHIRPS v2.0 mensal 1991–2025, 1 píxel por estação (COG da Digital Earth Africa, ~5 min) → out/chirps_mensal.csv
.venv/bin/python chirps_cog.py mensal
# 3. Semeia as estações e importa as duas séries. Idempotente. Recusa BD não local sem --permitir-remoto
DATABASE_URL=postgresql://... .venv/bin/python inamet_prep.py --importar
# Preencher uma falha (A.7): só os dias pedidos (máx. 31), só o píxel do ponto
.venv/bin/python chirps_cog.py diario --ponto INAMET-CELA-BAMBUCA --lat -11.116667 --lon 15.016667 --dias 2020-01-15
```

As leituras ficam em `observacoes_precipitacao`; a vista `leituras_precipitacao` mostra-as com fonte, versão, flag, SHA-256 e data de ingestão.

## extrair_para_canonico.py

Converte formatos que o backend .NET não lê para o CSV canónico `observacao_v1`. Serve para análise fora do servidor: a API já não recebe ficheiros.

| Entrada | Como se lê | Dependência |
|---|---|---|
| `.xlsx` | Tabela longa (estação, data, valor) numa folha; nomes das colunas e formato de data na configuração | `openpyxl` |
| `.nc` (NetCDF) | Grelha diária (tempo, lat, lon); célula mais próxima de cada ponto, sem interpolação; confere `units` com `unidadesEsperadas` | `netCDF4` |
| `.tif` (GeoTIFF) | Um ficheiro por dia (`--data`); píxel que contém cada ponto; `nodata` = falta; só WGS84 | `rasterio` |

Acumulados desde as 00h são recusados de propósito.

Tudo o que é interpretação vem de um JSON de configuração, nunca do código: fonte, versão, unidade (`mm`, `polegadas`, `m`, `cm`), códigos de falta, pontos (código e coordenadas), folha/colunas, variável/eixos e banda. Exemplo: [`extrair_para_canonico.exemplo.json`](extrair_para_canonico.exemplo.json).

```bash
python3 extrair_para_canonico.py --config entrega.json --entrada chuva.xlsx --saida chuva_canonico.csv
python3 extrair_para_canonico.py --config entrega.json --entrada precip.nc --saida precip_canonico.csv
python3 extrair_para_canonico.py --config entrega.json --entrada chirps_2026-11-01.tif --data 2026-11-01 --saida dia.csv
python3 -m unittest -v test_extrair_para_canonico.py   # funções puras, só biblioteca padrão
```

Regras: falta fica vazia com qualidade `EmFalta` (nunca zero); um negativo que não seja código de falta, um texto que não seja número, uma estação sem ponto ou o mesmo dia com dois valores param a extracção com um código (`VALOR_NEGATIVO`, `VALOR_ILEGIVEL`, `ESTACAO_EM_FALTA`, `DIA_REPETIDO_COM_VALOR_DIFERENTE`). O `hashBruto` de cada linha é o sha256 do ficheiro original; o CSV traz em `#` a origem e a configuração usada.

**Em produção não se usa este script:** a API importa `data/INAMET` no arranque (`InametSeeder`), com as mesmas regras e a mesma versão do conjunto. Só volta a importar a estação cujo CSV mudou. `Inamet__ImportarNoArranque=false` desliga-o e `Inamet__Pasta` muda a pasta. O período é fixo, 1991–2025, aqui e na API.

## chirps_celulas.py e ggpen_prep.py

Preparam os ficheiros que a API lê em `Backend/dados/` (Anexo A.1 e A.4). Só se correm quando os dados de origem mudam.

```bash
python3 tools/chirps_celulas.py   # CHIRPS mensal 1991–2025 das células de 0,05° das 3 províncias (lê só a janela; ~4 min)
python3 tools/ggpen_prep.py       # limites, aptidão por cultura, agroclima, NDVI e relevo, a partir de DATA_DIR/GGPN (NDVI: ~3 min)
python3 tools/ggpen_prep.py limites aptidao agroclima manifesto   # o que a imagem Docker da API corre
python3 -m unittest -v tools/test_camadas.py
```

A parte `manifesto` escreve `Backend/dados/camadas_ggpn.json` (versão, SHA-256 e cobertura de cada camada), que o ecrã "Fontes de dados" mostra. Ver [`docs/DADOS_GGPN.md`](../docs/DADOS_GGPN.md).

## verificar_segredos.py

Procura segredos (chaves privadas, tokens do GitHub e de APIs, JWT, URLs e connection strings com palavra-passe, segredos escritos na configuração) nos ficheiros seguidos pelo git e, com `--historico`, em todos os commits de todas as branches. Só usa a biblioteca padrão. Nunca mostra o segredo inteiro: só os 4 primeiros caracteres e o comprimento.

```bash
python3 tools/verificar_segredos.py               # árvore de trabalho
python3 tools/verificar_segredos.py --historico   # e todo o histórico git
python3 tools/verificar_segredos.py --json        # resultado em JSON
python3 -m unittest -v tools/test_verificar_segredos.py
```

- **Código de saída:** 0 sem achados, 1 com achados, 2 erro. Pode ir para um hook de pre-commit ou para a CI.
- **Regras, exemplos e caminhos ignorados:** em `verificar_segredos.json`. Uma regra nova é uma entrada nova nesse ficheiro.
- **Falso positivo numa linha:** acrescentar-lhe o comentário `verificar-segredos: ignorar`.
- **Testes do backend** (`Backend/tests/**`): ficam de fora, porque têm palavras-passe de teste de propósito.

