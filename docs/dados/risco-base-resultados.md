# Risco de base: resultados

Gerado por `python3 tools/risco_base.py`. Não editar à mão. A explicação está em `docs/RISCO_DE_BASE.md`.

10 estações da Huíla e do Cuanza-Sul, campanhas 1991/92 a 2024/25. Perda = estimativa FAO-33, não colheita observada.

## 1. Seca: pagamento contra perda estimada (perda relevante: 25% ou mais)

| Cultura | Pagou e houve perda | Pagou sem perda | Perda sem pagamento | Nem uma nem outra | Pagamentos sem perda | Perdas sem pagamento |
|---|--:|--:|--:|--:|--:|--:|
| Milho | 36 | 1 | 75 | 217 | 2,7 % | 67,6 % |
| Feijão | 38 | 15 | 8 | 259 | 28,3 % | 17,4 % |

Excesso de chuva, à parte (o modelo de perda não o avalia):

- Milho: 9 pagamentos por excesso em 338 campanhas-estação (2,7 %); 37 por seca.
- Feijão: 18 pagamentos por excesso em 338 campanhas-estação (5,3 %); 53 por seca.

## 2. Milho, por estação

| Estação | Pagou e houve perda | Pagou sem perda | Perda sem pagamento | Nem uma nem outra | Pagamentos sem perda | Perdas sem pagamento |
|---|--:|--:|--:|--:|--:|--:|
| Cela_Bambuca | 4 | 0 | 15 | 11 | 0,0 % | 78,9 % |
| Cela_EEAC | 4 | 0 | 9 | 21 | 0,0 % | 69,2 % |
| Gabela | 6 | 0 | 10 | 16 | 0,0 % | 62,5 % |
| MussendeVS | 2 | 0 | 1 | 31 | 0,0 % | 33,3 % |
| CacondaVS | 3 | 0 | 4 | 26 | 0,0 % | 57,1 % |
| ChipindoVS | 2 | 1 | 0 | 31 | 33,3 % | 0,0 % |
| DongoVS | 3 | 0 | 3 | 27 | 0,0 % | 50,0 % |
| LibongueVS | 2 | 0 | 5 | 26 | 0,0 % | 71,4 % |
| Mapunda | 5 | 0 | 15 | 13 | 0,0 % | 75,0 % |
| QuipindoVS | 5 | 0 | 13 | 15 | 0,0 % | 72,2 % |

## 3. Sensibilidade do milho aos pressupostos da perda

| Pressuposto | Pagou e houve perda | Pagou sem perda | Perda sem pagamento | Nem uma nem outra | Pagamentos sem perda | Perdas sem pagamento |
|---|--:|--:|--:|--:|--:|--:|
| Água necessária 500 mm | 24 | 13 | 18 | 274 | 35,1 % | 42,9 % |
| Água necessária 650 mm | 36 | 1 | 75 | 217 | 2,7 % | 67,6 % |
| Água necessária 800 mm | 37 | 0 | 164 | 128 | 0,0 % | 81,6 % |
| Solo guarda 60 mm | 36 | 1 | 122 | 170 | 2,7 % | 77,2 % |
| Solo guarda 150 mm | 35 | 2 | 53 | 239 | 5,4 % | 60,2 % |
| Perda relevante a partir de 15% | 37 | 0 | 150 | 142 | 0,0 % | 80,2 % |
| Perda relevante a partir de 35% | 32 | 5 | 32 | 260 | 13,5 % | 50,0 % |

### Perda habitual e perda fora do comum

Acrescentado depois de ver a secção 1. O índice compara com a normal do sítio: não paga a falta de água que acontece em quase todos os anos. Aqui a perda só conta se for relevante e estiver pelo menos 25 pontos acima da perda mediana da estação.

| Cultura | Pagou e houve perda | Pagou sem perda | Perda sem pagamento | Nem uma nem outra | Pagamentos sem perda | Perdas sem pagamento |
|---|--:|--:|--:|--:|--:|--:|
| Milho | 25 | 12 | 5 | 287 | 32,4 % | 16,7 % |
| Feijão | 28 | 25 | 2 | 265 | 47,2 % | 6,7 % |

- Milho, perda mediana: Cela_Bambuca 28 %, Cela_EEAC 22 %, Gabela 24 %, MussendeVS 8 %, CacondaVS 7 %, ChipindoVS 4 %, DongoVS 10 %, LibongueVS 13 %, Mapunda 33 %, QuipindoVS 26 %.
- Feijão, perda mediana: Cela_Bambuca 9 %, Cela_EEAC 1 %, Gabela 4 %, MussendeVS 0 %, CacondaVS 0 %, ChipindoVS 0 %, DongoVS 0 %, LibongueVS 0 %, Mapunda 15 %, QuipindoVS 9 %.

## 4. Escolha do indicador (milho)

Correlação de postos (Spearman) com a perda estimada, média das estações. Mais perto de 1 é melhor.

| Indicador | Correlação |
|---|--:|
| Chuva do período ÷ normal (usado) | 0,80 |
| Maior sequência de dias secos | 0,54 |

## 5. Níveis de severidade (milho, só seca)

Diferença média entre a percentagem paga e a perda estimada, nas campanhas com pagamento ou com perda relevante.

| Desenho | Diferença média (pontos) |
|---|--:|
| Três níveis: 25 / 50 / 100 % (usado) | 29,8 |
| Um só nível: 100 % abaixo de 75 % da normal | 39,2 |
| Um só nível: 100 % abaixo de 45 % da normal | 39,6 |

## 6. Distância entre a lavra e a estação (CHIRPS, milho)

A mesma fonte nos dois sítios, para isolar o efeito da distância. O satélite suaviza a chuva: a diferença real tende a ser maior.

| Distância | Pares lavra-campanha | Nível diferente | Estação paga, lavra não | Lavra pagaria, estação não | Diferença média do índice (pontos) |
|---|--:|--:|--:|--:|--:|
| 3 a 7 km | 1320 | 1,8 % | 0,8 % | 0,5 % | 1,6 |
| 8 a 12 km | 1320 | 2,7 % | 0,8 % | 0,8 % | 2,3 |
| 13 a 17 km | 2640 | 3,9 % | 1,2 % | 1,1 % | 2,9 |
| 17 a 20 km | 5280 | 4,3 % | 1,3 % | 1,4 % | 3,2 |
| 25 a 35 km | 19272 | 6,1 % | 1,8 % | 2,3 % | 4,2 |
| 45 a 55 km | 33198 | 8,6 % | 2,7 % | 3,5 % | 5,6 |

## 7. Duas estações medidas, lado a lado

Cela-Bambuca e Cela-EEAC, a 18,5 km: 32 campanhas comuns; nível diferente em 4; diferença média do índice 11,1 pontos, máxima 28,7; 14 campanhas com 10 pontos ou mais (iriam ao Operador).

| Campanha | Bambuca: índice | Nível | EEAC: índice | Nível |
|---|--:|---|--:|---|
| 1991/92 | 143,0 | Excesso ligeiro | 114,2 | Sem evento |
| 1994/95 | 145,0 | Excesso ligeiro | 139,4 | Sem evento |
| 2013/14 | 74,3 | Seca ligeira | 88,9 | Sem evento |
| 2020/21 | 75,2 | Sem evento | 67,3 | Seca ligeira |

## 8. Casos reais de chuva (milho)

**Pagou e houve perda**

| Estação | Campanha | Índice | Nível | Paga | Perda estimada |
|---|---|--:|---|--:|--:|
| Mapunda | 2020/21 | 49,1 | Seca moderada | 50 % | 83 % |
| QuipindoVS | 2020/21 | 52,5 | Seca moderada | 50 % | 78 % |
| LibongueVS | 2020/21 | 43,8 | Seca severa | 100 % | 76 % |
| CacondaVS | 2020/21 | 45,0 | Seca severa | 100 % | 71 % |
| Mapunda | 2005/06 | 66,4 | Seca ligeira | 25 % | 70 % |

**Pagou sem perda relevante**

| Estação | Campanha | Índice | Nível | Paga | Perda estimada |
|---|---|--:|---|--:|--:|
| ChipindoVS | 2014/15 | 74,7 | Seca ligeira | 25 % | 18 % |

**Perda relevante sem pagamento**

| Estação | Campanha | Índice | Nível | Paga | Perda estimada |
|---|---|--:|---|--:|--:|
| Cela_Bambuca | 2014/15 | 88,2 | Sem evento | 0 % | 53 % |
| Cela_EEAC | 2014/15 | 88,8 | Sem evento | 0 % | 53 % |
| Mapunda | 2014/15 | 80,5 | Sem evento | 0 % | 53 % |
| QuipindoVS | 2005/06 | 81,8 | Sem evento | 0 % | 53 % |
| Mapunda | 2011/12 | 80,3 | Sem evento | 0 % | 51 % |
