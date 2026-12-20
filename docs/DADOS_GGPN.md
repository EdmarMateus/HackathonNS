# Dados do GGPN

O GGPN **confirma** o evento e o terreno (aptidão por cultura, NDVI, SPI, rios). Nunca decide o índice nem o pagamento: isso é só do INAMET.

Os originais ficam em `data/GGPN`, fora do servidor. A API lê só o que está em `Backend/dados`. A lista das camadas em uso, com versão, SHA-256 e cobertura, está em `Backend/dados/camadas_ggpn.json` e aparece no ecrã **Dados climáticos → Fontes de dados** (`GET /api/v1/dados/fontes`).

## Camadas em uso

| Camada | Ficheiros | Cobertura | Para que serve |
|---|---|---|---|
| Aptidão do milho | `Milho.geojson` | As 3 províncias | Vender ou recusar por província e por parcela |
| Aptidão do feijão | `Feijoeiro.geojson` | As 3 províncias | Idem |
| Aptidão da batata-doce | `Batata-doce.geojson` | As 3 províncias | Idem |
| Municípios | `Municipios_do_Huila`, `Municipios_do_Icolo_e_Bengo` | 23 na Huíla, 9 em Icolo e Bengo | Localizar a parcela |
| Rios (HydroSHEDS) | `Rede_hidrografica_HydroSHEDS_*` | 18 142 km na Huíla, 4 083 km em Icolo e Bengo | Contexto; não entra em nenhum cálculo |
| SPI-3 de 10/2026 | `SPI3_2026_10_Huila.tif` | Huíla | Confirmar a seca |
| Chuva em % da normal, 10/2026 | `Chuva_pct_normal_SPI3_2026_10_*` | Huíla e Icolo e Bengo | Confirmar a seca |
| NDVI de 10/2026 | `NDVI_2026_10_Icolo_e_Bengo.tif` | Icolo e Bengo | Estado da vegetação |
| NDVI anual de 2026 | `ndvi_zonas.json`, `ndvi_huila.bin.gz` (calculados do mosaico de 10 m) | Huíla (23 municípios) | Verificar se a parcela tem vegetação |

## Classes e regra de aptidão

As classes vêm no campo `SUITABILIT`. Comparam-se sem maiúsculas nem acentos, porque o GGPN escreve a mesma classe de formas diferentes ("Muito boa", "Muito Boa").

| Cultura | Classes na camada | Conta como apto |
|---|---|---|
| Milho | Muito boa, Boa, Não satisfatório | Boa e Muito boa |
| Feijão | Satisfatório, Não satisfatório | **Satisfatório** |
| Batata-doce | Muito boa, Boa, Não satisfatório | Boa e Muito boa |

No feijão, "Satisfatório" é a melhor classe que a camada tem. Exigir "Boa" deixaria a cultura sem um único hectare apto.

Solo apto por província, em % da área:

| Cultura | Huíla | Cuanza-Sul | Icolo e Bengo |
|---|---|---|---|
| Milho | 77,4 | 52,9 | 0,0 |
| Feijão | 54,7 | 52,9 | 0,4 |
| Batata-doce | 54,7 | 79,0 | 0,0 |

- **Por província** (`APTIDAO_PROVINCIA_MIN_PCT`, 1 %): abaixo do mínimo, a cultura não se vende ali. Por isso **Icolo e Bengo não tem culturas à venda**; os 0,4 % do feijão são restos de polígonos na fronteira.
- **Por parcela** (`APTIDAO_PARCELA_MIN_PCT`, 50 %): pelo menos metade da parcela tem de estar em solo apto para a cultura.

Os mínimos são parâmetros e mudam-se sem mexer no código.

## Limitações

- **O macunde não tem classes.** `Feijoeiro_macunde.geojson` traz um só polígono, que cobre o país inteiro, com `CULTURA` e `SUITABILIT` vazios. Não diz onde o solo é apto, por isso não se usa e o macunde não está à venda. O feijão do produto é o comum.
- **As áreas cultivadas não serviam.** A camada `Culturas_agricolas` tinha um só polígono por província: não distingue terreno cultivado de não cultivado. Não se usa.
- **O NDVI da Huíla é uma mediana anual** (Sentinel-2, 2026). Diz se costuma haver vegetação naquele sítio. Não mostra a perda de uma campanha nem a data de uma seca.
- **A ficha técnica do NDVI fala do Cunene**, mas os mosaicos entregues têm o nome da Huíla. Falta o GGPN corrigir a ficha.
- **O SPI-3 e a % da normal são de um só mês** (outubro de 2026). Não há série histórica para comparar.
- **Faltam camadas do Cuanza-Sul**: não recebemos municípios, rios, SPI, % da normal nem NDVI. O limite da província vem do geoBoundaries. Sem camada, a confirmação fica "sem dados", nunca "não confirmado".

## Actualizar uma camada

1. Pôr os ficheiros novos em `data/GGPN`.
2. Correr `python tools/ggpen_prep.py limites aptidao agroclima manifesto`. A imagem Docker da API corre o mesmo comando.
3. Se o NDVI anual mudou, correr antes `python tools/ggpen_prep.py ndvi` (cerca de 3 minutos, com os originais de 3,3 GB, que não estão no Git).
