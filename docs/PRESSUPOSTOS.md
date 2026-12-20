# Pressupostos do motor (Anexo A, secções A.1 a A.7)

O anexo é a regra. Este ficheiro diz o que foi preciso assumir para o aplicar, e o que a NOSSA tem de confirmar. Todos os valores abaixo são parâmetros versionados, que o Gestor altera em **Regras e aprovações**.

## A confirmar pela NOSSA

| Assunto | Valor de partida | Porquê |
|---|---|---|
| Período do Milho em Cuanza-Sul (01-11 a 31-03) e Icolo e Bengo (15-11 a 15-04) | parâmetros `PERIODO_*` | O anexo marca-os "a calibrar" |
| Prémio mínimo | 5 000 Kz | O anexo diz "a definir" |
| Impostos e taxas | 0 % | Conforme legislação |
| Acumulação máxima | 50 M Kz por célula de 0,05°, 500 M Kz por província | Valor de partida |
| Ajustes de subscrição (água, aptidão, NDVI) | desligados, factor 1,00 | Precisam de base actuarial antes de se ligarem |

## A.1 Localização de referência

- **Zona agroecológica.** Não temos essa camada. Usa-se, como aproximação, **a mesma província e uma diferença de altitude inferior a 300 m** entre a parcela e a estação. A altitude é o SRTM reduzido a 0,01° (cerca de 1 km).
- A estação tem de estar a **menos** de 20 km. Se não houver nenhuma, usa-se a célula CHIRPS de 0,05° que contém a parcela, com λ = 0,40.
- **Estações virtuais** (7 das 13 recebidas): são tratadas como série que depende de satélite, por isso também levam λ = 0,40.

## A.2 Risco

- **34 campanhas, e não 35.** O período de cobertura atravessa o ano. De 1991 a 2025 cabem as campanhas 1991/92 a 2024/25. O ecrã mostra o número real de anos usados.
- O ano de uma campanha é aquele em que o período começa. A normal é a média das campanhas que começam de 1991 a 2020.
- O desvio-padrão é o populacional (divide por n).
- O CHIRPS usado é o v2.0 **mensal**. Nos meses que o período só cobre em parte (Icolo e Bengo), conta a fracção de dias.
- **A confirmação pode não ser independente.** Em 11 das 13 estações a série INAMET recebida é quase igual ao CHIRPS. Nesses casos, a verificação dos 30 % passa sem provar muito.
- Quando a referência é uma célula CHIRPS não há segunda fonte: a confirmação fica "Indisponível" e a venda não é bloqueada. Segundo A.6, o evento vai depois para o Operador.

- **Hierarquia das fontes (A.1).** A referência é a estação INAMET a menos de 20 km, na mesma província e com menos de 300 m de diferença de altitude. O CHIRPS só entra sem estação, ou como segunda fonte. O GGPEN dá a máscara agrícola, a aptidão e o NDVI: não altera o valor.
- **Estação medida ou virtual.** O sufixo VS é virtual (série estimada). Uma virtual também pode ser a referência; nesse caso usa-se λ = 0,40.
- Repor um CSV do INAMET já importado antes não o reactiva: conta sempre a versão mais recente.

## A.3 Prémio

- A data de sementeira deixou de contar: o período é o mesmo para todas as apólices da província.
- O limite de 12 % compara o prémio comercial, **já com os ajustes ligados**, com o capital.
- **Alternativa "capital mais baixo".** O prémio é proporcional ao capital, por isso reduzir o capital não baixa a taxa: PC ÷ C fica igual. A alternativa reduz o capital até o prémio ser 12 % do capital **completo** (custo/ha × área), e o ecrã diz "do capital completo". **A NOSSA tem de confirmar que aceita vender assim**, porque a taxa sobre o capital reduzido continua acima de 12 %.
- **Alternativa "limites de seca mais baixos".** Descem os três limites de seca em passos de 5 pontos, a começar em 10 (75 → 65 %), até a taxa caber nos 12 %. Os limites de excesso não mudam.

## A.4 Subscrição

- **Máscara agrícola.** A camada "áreas cultivadas" que recebemos do GGPEN é, na prática, o contorno das províncias: não distingue terreno cultivado. A regra está aplicada, mas só confirma que a lavra está na província. É preciso uma máscara real.
- O GGPEN não enviou os limites do Cuanza-Sul; usam-se os do geoBoundaries.
- **Só um ponto marcado.** Sem contorno não há área para medir. A área de comparação é a do polígono da máscara, pelo que a regra dos 20 % quase não filtra.
- A acumulação conta as apólices do mesmo período e as propostas com o prémio já pedido ou pago.
- O prémio é simulado: nenhum dinheiro é movimentado.
- A emissão é um passo do funcionário, depois do pagamento. Os parâmetros são fotografados na proposta; uma alteração posterior não muda a apólice, só um endosso.

## A.5 Índice e evento

- O dia conta como consolidado 10 dias depois (`EVENTO_CONSOLIDACAO_DIAS`). O excesso decide-se com esses dias; a seca só no fim do período mais 10 dias.
- Chave única: apólice, campanha, tipo e nível. Um pedido manual repetido fica em "Duplicados"; o ciclo automático não conta como pedido.
- O NDVI e o GGPEN só criam o alerta de risco de base: não mudam o valor nem bloqueiam o pagamento.
- Um valor perto do limite é apenas um aviso. Antes obrigava a revisão humana; o anexo não o pede.
- A chuva deixou de poder ser escrita à mão ao gerar um evento: passava por cima das regras de dados.

## A.6 Indemnização

- O limite de aprovação automática é só o parâmetro `APROVACAO_AUTOMATICA_LIMIAR_AOA`. O campo `LimiteAutorizacaoAutomatica` do produto não é usado.
- A aprovação automática emite logo a ordem de pagamento, em nome do Sistema. Um caso aprovado pelo Operador ainda precisa da autorização de um Gestor.
- Sem conta validada não sai nenhuma ordem, mesmo com o caso aprovado.
- Os 5 dias úteis do prazo não descontam feriados.
- Um caso sem nível atingido não pode ser aprovado: o Operador confirma "sem evento".

## A.7 Qualidade e contingência

- Os 30 dias de espera contam do fim do período. Se nessa altura nenhuma fonte tiver dados, o evento fica por determinar.
- O CHIRPS é mensal: cada mês reparte-se por igual pelos dias, também no fator de calibração por decêndio.
- Na estação virtual do Dongo, o INAMET e o CHIRPS dão quase o mesmo índice. A confirmação não é, na prática, uma fonte independente.

## Limites conhecidos

- O mapa pede imagens à Esri e ao OpenStreetMap: esses serviços ficam a saber que zona está a ser vista. Confirmar as condições de uso antes de produção.
- O ficheiro CHIRPS incluído acaba em 2025 e nada o atualiza sozinho. Sem novos meses, uma campanha posterior fica sem confirmação (vai ao Operador) e uma apólice numa célula CHIRPS fica sem índice.

## Parcela no mapa

- A parcela guarda o contorno, a área medida, a província (pelos limites do piloto), o município, a localização de referência e a fonte de água. A cotação volta a escolher a referência com os dados do dia; a guardada serve para mostrar.
- O município vem da fazenda, ou é escolhido na lista da província: não temos os limites dos municípios do Cuanza-Sul.
- A fonte de água é informativa. Só muda o prémio se o Gestor ligar o parâmetro `AJUSTE_AGUA_ACTIVO`, que vem desligado.

## Água de que a cultura precisa

- **Compara-se a soma do ciclo, não um mês.** Soma-se a chuva da sementeira à colheita em cada ano de 1991 a 2020 e compara-se a média com o intervalo da cultura. Os ficheiros de aptidão do GGPN só trazem a classe do solo: não têm mínimos nem máximos de chuva.
- **Milho 500 a 800 mm e feijão 300 a 500 mm**, por ciclo: [FAO, manual 3, tabela 14](https://www.fao.org/4/s2022e/s2022e07.htm).
- **Batata-doce 500 a 800 mm: a confirmar.** A tabela da FAO não a traz. Os estudos encontrados vão de 468 mm (KwaZulu-Natal) e cerca de 500 mm (guia de Queensland) a 788 e 815 mm (Quénia).
- O intervalo é a água que a planta gasta. Chover mais não quer dizer que a lavra alague: parte escorre. Até 15 % fora conta como "um pouco" (`NECESSIDADE_AGUA_TOLERANCIA_PCT`).
- "Chega a tempo" quer dizer que, no fim de cada fase, a chuva somada cobre a parte do mínimo que a planta já gastou (dias × Kc da FAO-56).
- Uma data só se indica como segura se a média cabe no intervalo, a chuva chega a tempo e o total fica abaixo do mínimo em não mais de 1 ano em cada 5.
- As datas comparadas são os dias 1 e 15, de Setembro a Fevereiro. Só vêem a chuva: não vêem o solo, o frio nem as pragas.
- Nada disto entra no prémio, na aceitação nem na indemnização.
- **Local da parcela.** A lista de municípios só tem os nomes das estações do INAMET. Se a parcela fica a mais de `COBERTURA_RAIO_ESTACAO_KM` da estação escolhida, mostra-se um aviso.

## Chuva ao longo do ano e época de sementeira

- O início das chuvas é o primeiro dia, a partir de 1 de outubro, em que três dias seguidos somam 20 mm ou mais. A época mostrada é a média ± um desvio-padrão de 1991 a 2020. Não é um conselho agronómico validado.
- A regra é a mesma para as três culturas: o que muda com a cultura é o período de cobertura. Falta a confirmação dos serviços agrícolas.
- Um ano com mais dias em falta do que o parâmetro permite não conta. Com menos anos do que o mínimo, não se mostra a época.
- O CHIRPS incluído é mensal e não serve para o início das chuvas. Nas parcelas medidas por satélite usa-se a estação do INAMET mais próxima da mesma província, com a distância à vista.
- O gráfico só informa: nada daqui entra no prémio nem na indemnização.

## Regras do seguro alteráveis pela NOSSA

- O Gestor altera prémio, indemnização, capital e venda em "Regras e aprovações" → "Preço e cobertura". Os valores de partida são os do Anexo A e os provisórios da equipa.
- Uma alteração vale só para os seguros seguintes. A apólice guarda preço, capital e tabela; o limite de aprovação automática, o prazo de pagamento, a diferença entre fontes, a margem de erro e o raio da estação lêem-se na versão em vigor à data da emissão.
- Uma cotação já feita mantém o preço, a tabela e a taxa máxima. A suspensão das vendas, o fecho, a tolerância de área e a acumulação voltam a verificar-se na emissão.
- As regras de qualidade dos dados (consolidação, dias em falta, sinal GGPN) são operacionais: uma alteração aplica-se já a todas as apólices. Só se mudam na lista técnica.
