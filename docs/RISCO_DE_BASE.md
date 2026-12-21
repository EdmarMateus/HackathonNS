# Risco de base e confiança no produto

**Risco de base** é a diferença entre o que o seguro paga, pela chuva medida, e o que o agricultor perdeu de facto.

Os números vêm de `python3 tools/risco_base.py`. As tabelas completas estão em [`dados/risco-base-resultados.md`](dados/risco-base-resultados.md) e cada campanha em [`dados/risco-base-campanhas.csv`](dados/risco-base-campanhas.csv).

## Conclusões

Milho, 10 estações da Huíla e do Cuanza-Sul, 34 campanhas (1991/92 a 2024/25):

1. **Quando o seguro paga por seca, quase sempre houve perda:** em 36 de 37 pagamentos a perda estimada foi de 25 % ou mais.
2. **Muitas perdas ficam sem pagamento:** 75 das 111 perdas estimadas de 25 % ou mais (68 %). É a principal limitação do produto.
3. **A maior parte dessas perdas é habitual.** Em Mapunda, Cela-Bambuca e Quipindo, o milho perde mais de 25 % num ano mediano por falta de água. Contando só as perdas muito acima do costume, ficam por pagar 5 em 30 (17 %). Pelo mesmo critério, 12 dos 37 pagamentos (32 %) caem em anos sem perda fora do comum.
4. **A distância conta.** Duas estações medidas na Cela, a 18,5 km, dão níveis diferentes em 4 de 32 campanhas.

**O que estes números não provam.** Não temos colheitas registadas. A perda é uma estimativa feita com a chuva da própria estação, por isso o erro real na lavra é provavelmente maior. Antes da venda real é preciso comparar com colheitas.

## 1. Porquê este indicador e estas fontes

**Indicador:** chuva acumulada no período de cobertura ÷ normal do mesmo período (Anexo A.1 e A.5).

- Acompanha a perda estimada melhor do que a alternativa testada: correlação de 0,80, contra 0,54 da maior sequência de dias secos.
- O cliente percebe-o: "choveu 55 % do costume".
- Mede-se todos os dias, e qualquer pessoa pode refazer a conta.
- Ponto fraco: soma o período inteiro. Não vê uma seca curta na floração se depois chover muito.

| Fonte | Papel | Porquê | Limite |
|---|---|---|---|
| INAMET | Decide | Fonte oficial, séries diárias desde 1991 | Poucas estações; parte delas são virtuais (estimadas) |
| GGPN | Confirma o evento e o terreno | SPI, NDVI e aptidão do solo | Um só mês de SPI; faltam camadas do Cuanza-Sul |
| CHIRPS | Comparação histórica e contingência | Cobre todas as lavras | Em 11 das 13 estações é quase igual à série do INAMET: aí não é uma segunda opinião independente |

## 2. Testes históricos

Cada campanha foi avaliada com a tabela do Anexo A.5 e comparada com a perda estimada por um balanço diário de água no solo e pela resposta da cultura à falta de água (FAO-33). "Perda" quer dizer 25 % ou mais, a mesma fracção do primeiro nível da tabela.

| Seca | Pagou, houve perda | Pagou, sem perda | Perda, não pagou | Nem uma nem outra |
|---|--:|--:|--:|--:|
| Milho | 36 | **1** | **75** | 217 |
| Feijão | 38 | **15** | **8** | 259 |

- **O milho falha mais por não pagar; o feijão, por pagar a mais.** O feijão precisa de menos água: uma chuva de 70 % da normal pode chegar-lhe. A tabela é a mesma para as duas culturas, e convém calibrá-la por cultura.
- **Excesso de chuva:** houve 9 pagamentos no milho e 18 no feijão. O modelo não vê alagamento, por isso não sabemos se houve perda.
- **Os resultados dependem dos pressupostos.** Se o milho precisar de 500 mm em vez de 650 mm, ficam sem pagamento 43 % das perdas, e 35 % dos pagamentos ocorrem sem perda. Com 800 mm, são 82 % e 0 %.
- **As estações não são independentes.** Uma seca grande, como a de 2020/21, aparece em várias ao mesmo tempo.

Ficaram de fora Calulo (chuva em plena época seca, coordenada por confirmar), Icolo e Bengo (sem culturas à venda) e a batata-doce (sem coeficiente de resposta à água fiável).

## 3. Exemplos

A chuva é real; a perda é estimada. Cultura: milho.

| Situação | Estação e campanha | Chuva (% da normal) | Seguro paga | Perda estimada |
|---|---|--:|--:|--:|
| Pagamento certo | Libongue, 2020/21 | 43,8 | 100 % | 76 % |
| Paga menos do que a perda | Mapunda, 2005/06 | 66,4 | 25 % | 70 % |
| **Pagamento indevido** | Chipindo, 2014/15 | 74,7 | 25 % | 18 % |
| **Perda sem pagamento** | Cela-EEAC, 2014/15 | 88,8 | 0 % | 53 % |
| **Depende da estação** | Cela, 2013/14 | 74,3 ou 88,9 | 25 % ou 0 % | — |

Na aplicação, em **Demonstração**:

- **Seca:** há pagamento, mas a vegetação está normal. O sistema assinala o risco de base e não muda o valor.
- **Perdeu a colheita, mas o limite não foi atingido:** o agricultor reclama, a análise encontra leituras erradas e o Operador decide.

## 4. Como se reduz o risco

| Medida | Já existe | O que se mediu |
|---|---|---|
| **Localização** | Estação a menos de 20 km, na mesma província e com menos de 300 m de diferença de altitude; senão, a célula de satélite de 5 km da lavra | No satélite, o nível muda em 1,8 % dos casos a 3–7 km, 4,3 % a 17–20 km e 8,6 % a 45–55 km. O satélite suaviza a chuva: entre estações medidas a diferença é maior |
| **Fontes alternativas** | Com 10 pontos ou mais de diferença e níveis diferentes, não há pagamento automático: decide o Operador | Na Cela, as duas estações afastam-se 10 pontos ou mais em 14 de 32 campanhas |
| **Níveis de severidade** | 25 %, 50 % e 100 % do capital | A distância média entre o pago e a perda é de 29,8 pontos com três níveis, e de cerca de 39 com um só |
| **Qualidade dos dados** | Sem dados suficientes não há pagamento automático. Em falta nunca conta como zero | — |

**Próximos passos, por ordem de efeito:**

1. Recolher colheitas por município e repetir este teste com perdas reais.
2. Calibrar os limites por cultura, a começar pelo feijão.
3. Estudar um índice por fase, com mais peso na floração. Implica mudar o Anexo A.
4. Não vender milho, ou avisar expressamente, onde a chuva normal já não chega à cultura.
5. Pedir ao INAMET mais estações medidas e a coordenada certa de Calulo.

## 5. O que se diz ao cliente

Antes de aceitar, o cliente vê a estação, a distância e o aviso de que "pode ter perdas e não receber, ou receber sem ter perdas", e tem de marcar "Compreendo que pode haver perda sem activação do índice". O texto completo abaixo é uma proposta e ainda não está na aplicação:

> **Este seguro paga pela chuva medida, não pelo que se perdeu na lavra.**
>
> - Medimos a chuva na estação indicada no seu contrato. Na sua lavra pode chover mais ou menos.
> - Se a chuva ficar abaixo de 75 % do costume, recebe uma parte do capital. Quanto maior a seca, maior a parte. O mesmo vale para chuva a mais, acima de 140 % do costume.
> - **Pode perder a colheita e não receber.** Acontece se chover perto do costume, mas na altura errada.
> - **Se na sua zona falta água quase todos os anos, o seguro não cobre essa falta.** Só cobre anos muito piores do que o costume.
> - Pragas, doenças, geada e fogo não estão cobertos.
> - Também pode receber sem ter perdido nada. Nesse caso, o dinheiro é seu.
> - Se achar que a medição está errada, reclame na aplicação, em "Reportar problema". Uma pessoa responde-lhe.

## 6. Reclamações e excepções

**Percurso de uma reclamação:**

1. O agricultor abre o pedido em "Reportar problema", com fotografias se quiser, e recebe um número e uma data de resposta.
2. A NOSSA faz a triagem. O prazo é de 2 dias (prioridade alta), 5 (normal) ou 10 (baixa).
3. Revêem-se as leituras da estação, as estações vizinhas, o sinal do GGPN e, se for preciso, faz-se uma visita ao campo.
4. O funcionário decide, com motivo escrito. A decisão fica na auditoria e o agricultor é avisado.

**Regra de base:** uma reclamação pode corrigir **os dados**, nunca o valor à mão. O valor sai sempre da tabela (Anexo A.5).

| Situação | Tratamento | Base |
|---|---|---|
| Houve perda, a medição está certa e o limite não foi atingido | Não há indemnização. Explica-se a conta e regista-se o caso como risco de base | A.5 |
| Leituras erradas, antes da decisão | Anulam-se as leituras e refaz-se o cálculo; se houver falhas a mais, decide o Operador | A.7 |
| Erro material descoberto depois da decisão | Revisão da indemnização, com aprovação de um Gestor. **Ainda não existe na aplicação** | A.7 |
| As fontes indicam níveis diferentes, com 10 pontos ou mais | O Operador analisa; prevalece o INAMET validado | A.7 |
| Dados em atraso | Espera até 30 dias; depois usa-se a fonte de confirmação, com validação do Operador | A.7 |
| Pagou sem haver perda | O pagamento mantém-se. Só se revê por erro material ou fraude | A.7 |

**A decidir pela NOSSA:**

- Se cria um fundo de solidariedade para perdas comprovadas sem pagamento, separado da indemnização.
- Até quando se pode reclamar depois do fim da campanha.
- Quem trata do recurso quando o agricultor não aceita a resposta.

**Acompanhamento:** no fim de cada campanha, repetir este teste e contar as reclamações por motivo. Se as perdas sem pagamento subirem numa zona, revê-se a tabela antes de voltar a vender.
