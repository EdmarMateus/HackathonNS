# Indicadores

Fontes: `GET /apolices/{id}/explicacao` (por apólice) e `GET /painel/indicadores?provincia=` (carteira). O próprio painel devolve as fórmulas em `formulas`. Os valores monetários estão em AOA.

## 1. Chuva acumulada (por fase)
- **Definição:** total de chuva registado pela estação INAMET de referência durante a janela da fase.
- **Fórmula:** Σ mm diários, de `dataInicio` a `dataFim`. Os dias sem leitura não contam. 1 mm = 1 litro por metro quadrado.
- **Fonte:** `fases[].acumuladoMm`; dia a dia em `fases[].serieDiaria[{data, mm, acumuladoMm}]` e em `GET /estacoes/{id}/observacoes`.
- **Interpretação:** é a medida objectiva da seca. Ninguém precisa de ir à lavra.
- **Para o júri:** "Medimos a chuva, não o prejuízo: 44 mm na floração são 44 litros por metro quadrado, menos de metade do que o milho precisa."

## 2. Gatilho
- **Definição:** chuva abaixo da qual a fase começa a pagar.
- **Fórmula:** parâmetro da versão do produto (`fases[].gatilhoMm`). No milho v1: 60 mm (estabelecimento) e 90 mm (floração).
- **Fonte:** `GET /produtos`, `explicacao.fases[].gatilhoMm`.
- **Interpretação:** quanto mais alto, mais cedo se paga e mais caro fica o risco.
- **Para o júri:** "O contrato diz à partida o número: abaixo de 90 mm na floração, paga."

## 3. Saída
- **Definição:** chuva igual ou abaixo da qual a fase paga o máximo (perda total presumida).
- **Fórmula:** parâmetro `fases[].saidaMm` (20 e 30 mm no milho v1). Tem de ser menor que o gatilho.
- **Fonte:** idem.
- **Interpretação:** entre a saída e o gatilho, o pagamento é proporcional.
- **Para o júri:** "Com 30 mm ou menos a floração está perdida, e paga tudo o que lhe cabe."

## 4. Severidade
- **Definição:** grau da seca na fase, de 0% a 100%.
- **Fórmula:** (gatilho − chuva) ÷ (gatilho − saída), limitada a [0, 1]. Exemplo: (90 − 44) ÷ (90 − 30) = 76,67%.
- **Fonte:** `fases[].severidade`; o cálculo passo a passo está em `fases[].passos`.
- **Interpretação:** 0 = choveu o suficiente; 1 = seca extrema.
- **Para o júri:** "Não é sim ou não: uma seca de 77% paga 77% do que a fase cobre."

## 5. Valor calculado (indemnização)
- **Definição:** valor a pagar pela apólice.
- **Fórmula:** Σ (capital × peso da fase × severidade), só das fases **fechadas**, com o capital como tecto. Exemplo: 500 000 × 60% × 76,67% = 230 000 AOA. O estado depende do `limiteAutorizacaoAutomatica` da versão:
  - 0 → `SemDireito`;
  - valor até ao limite → `Autorizada` (regra automática);
  - valor acima do limite → `AguardaAutorizacao` (abre um caso).

  Depois disso: `PagaSimulada`, ou `Suspensa` se um funcionário a puser em espera.
- **Fonte:** `explicacao.indemnizacao`, `GET /indemnizacoes`.
- **Interpretação:** o valor é fixado pela fórmula e **nunca é editado à mão**. O funcionário só autoriza, suspende ou retoma.
- **Para o júri:** "O valor sai da fórmula; o humano só decide *quando* paga, nunca *quanto*."

## 6. Sinistralidade
- **Definição:** quanto se paga em indemnizações por cada kwanza de prémio.
- **Fórmula:** indemnizações calculadas com valor > 0 (todos os estados excepto `SemDireito`) ÷ prémios emitidos (com imposto: apólices a aguardar pagamento + activas + encerradas). É `null` se não houver prémios.
- **Fonte:** `painel/indicadores.sinistros.sinistralidade`.
- **Interpretação:** < 1 = a carteira paga-se; > 1 = paga-se mais do que se recebe. Nos dados de demo dá cerca de 6,7, de propósito: a demo concentra secas em poucas apólices e **não é** uma carteira real.
- **Para o júri:** "Num ano normal, a sinistralidade-alvo fica abaixo de 70%; num ano de seca sobe, e é para isso que existe o resseguro."

## 7. Taxa de indemnização
- **Definição:** percentagem das apólices avaliadas que recebem alguma coisa.
- **Fórmula:** apólices encerradas com indemnização > 0 ÷ apólices encerradas. É `null` se não houver nenhuma encerrada.
- **Fonte:** `sinistros.taxaIndemnizacao`, `apolicesAvaliadas`, `apolicesComIndemnizacao`.
- **Interpretação:** mede a frequência; a sinistralidade mede o custo.
- **Para o júri:** "4 em cada 7 agricultores avaliados receberam: a seca foi real, e quem teve chuva não recebeu."

## 8. Exposição / capital segurado
- **Definição:** o máximo que a NOSSA pode ter de pagar hoje.
- **Fórmula:** Σ capital das apólices **activas**. O capital de cada apólice é a área × o capital por hectare da versão contratada.
- **Fonte:** `carteira.capitalSegurado`; por província em `porProvincia[].capital`.
- **Interpretação:** é o número a comparar com a capacidade de resseguro e com a concentração por província.
- **Para o júri:** "Sabemos em cada momento quanto está em risco e onde."

Também em `carteira`: `agricultoresUnicos` conta **pessoas**, não lavras (um agricultor com 3 apólices em 2 fazendas conta uma vez), e há ainda `fazendas`, `parcelas` e `apolicesPorEstado`.

## 9. Qualidade de dados
- **Por fase:** `diasComDados ÷ diasJanela`. Abaixo do `minimoCoberturaDadosPercentual` da versão (80% no milho v1), a fase fica **suspensa**: não paga nem recusa, abre um caso `DadosInsuficientes` e espera pelos dados. Quando os dados chegam, a fase fecha sozinha e o caso é anotado e decidido.
- **Por estação:** dias com leitura nos últimos 30 dias ÷ 30. Fica **Boa** a partir de 80%, **Fraca** a partir de 50%, **Insuficiente** abaixo disso e **SemDados** com zero leituras.
- **Fonte:** `explicacao.fases[].diasComDados`/`diasJanela`; `painel/indicadores.clima.estacoes[]`.
- **Interpretação:** protege os dois lados. Nunca se recusa um pagamento por falta de dados, nem se paga com base em dados incompletos.
- **Para o júri:** "Se a estação falhar 10 dias, não decidimos às cegas: suspendemos, avisamos o agricultor e decidimos quando os dados chegam."

## 10. Risco de base
- **Definição:** diferença entre a chuva medida na estação e a chuva que caiu de facto na lavra.
- **Medição:** pagamentos sem perda e perdas sem pagamento em 34 campanhas, contra uma perda estimada. Resultados e limites em `docs/RISCO_DE_BASE.md`. É mitigado de três formas: a estação usada é a mais próxima da lavra na mesma província; a cotação mostra `distanciaEstacaoKm` e um aviso escrito em linguagem simples (`avisoRiscoBase`: "pode ter perdas e não receber, ou receber sem ter perdas"), que o agricultor vê **antes** de pagar; e existe o canal de reclamação (`POST /casos` pelo agricultor, tipo `Reclamacao`).
- **Fonte:** `POST /cotacoes → distanciaEstacaoKm`, `avisoRiscoBase`; `GET /casos?tipo=Reclamacao`.
- **Interpretação:** é o principal limite de qualquer seguro paramétrico. Quanto mais longe da estação, maior o risco.
- **Para o júri:** "Sabemos que a estação pode não ver a chuva da lavra: mostramos a distância na cotação e o agricultor pode reclamar pela aplicação, com resposta registada e auditada."

## Outros indicadores do painel
- `sinistros.autorizadas`, `pagasSimuladas`, `aguardaAutorizacao`, `suspensas`: somas em AOA, cada indemnização contada num só estado.
- `clima.alertasGgpenActivos`: alertas de seca recebidos nos últimos 30 dias.
- `casos.abertos`, `casos.porTipo`.
- `porProvincia[]`: agricultores, apólices, capital e indemnizações por província.
