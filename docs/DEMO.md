# Roteiro da demonstração no ecrã

Dez passos para as 10 demonstrações obrigatórias. A versão só com pedidos à API está em `docs/roteiro-demo.md`.

## Antes de começar

- Entrar como Gestor e abrir **Demonstração** no menu. Em desenvolvimento e em dev (Staging) já vem ligada. Em produção a API precisa de `DEMO_ENABLED=true`; sem isso, o ecrã diz que está desligado.
- Para mostrar só os desfechos, use **Casos preparados**: seca paga, excesso que paga a diferença, chuva normal, pedido repetido, falha de dados, fontes que não concordam e prejuízo com análise à mão.
- **Prejuízo com análise à mão:** correr o caso; ver a reclamação em **Casos e triagem**; como Operador, aprovar em **Eventos** com motivo; como Gestor, autorizar em **Pagamentos**. Se a chuva estiver bem medida e nenhum limite for atingido, não há pagamento: o Anexo A não o prevê.
- Os casos preparados aparecem nas listas, mas não contam nos totais da Visão geral. A carteira de demonstração conta.
- As séries do INAMET têm de estar importadas (`Inamet__ImportarNoArranque`). No fim da importação o INAMET fica ativo como fonte principal; confirma-se em **Dados climáticos → Fontes de dados**.
- Três sessões abertas: **Cliente**, **Gestor** e **Operador**.
- O cliente precisa de uma conta de pagamento validada. Sem ela o evento é aprovado, mas não sai nenhuma ordem de pagamento.
- O prémio, a chuva injetada e o pagamento da indemnização são **simulados**. O cálculo, os limites e a decisão são os do motor real.

Se houver pouco tempo: **Demo → Percorrer tudo** faz os passos 1 a 4 e 6 a 8 de uma vez, com a seca moderada, e mostra cada passo.

## Os 10 passos

| # | Demonstração | Quem e onde | O que fazer | O que mostrar |
|---|---|---|---|---|
| 1 | Cliente fictício e localização | Cliente, **Fazendas → Registar fazenda** | Marcar o contorno no mapa e escolher o município e a cultura. Tocar também fora das três províncias. | Área medida e província pelo mapa. Fora do piloto o toque é recusado. |
| 2 | Cobertura, prémio e indemnização possível | Cliente, **Simular seguro** | Escolher a parcela. | Prémio, capital, limites por nível, anos em que teria recebido, chuva por mês e melhor época para semear. |
| 3 | Aceitar e pagar o prémio | Cliente, **Pedir proposta** e aceitar. Gestor, **Demo → Escolher a apólice** | Escolher a proposta aceite e carregar em **Pagar o prémio (simulado) e emitir**. | O atalho salta a vistoria do inspector e isso fica na auditoria. |
| 4 | Apólice digital | Cliente, **Apólices** | Abrir a apólice. | Número, período, normal, limites e estação gravados na apólice. |
| 5 | Dado climático externo | Gestor, **Dados climáticos → Fontes de dados** | Abrir uma estação do INAMET. | O INAMET decide, o GGPN confirma e o CHIRPS compara. Versão e data de cada fonte. |
| 6 | Sem e com ativação | Gestor, **Demo**, passos 2 e 3 | Injetar **Normal** e avançar o relógio. Depois **Seca moderada** e avançar outra vez. | Normal: nada a pagar. Seca moderada: o índice, o limite da apólice e o nível atingido. |
| 7 | Indemnização automática | O mesmo ecrã | Ler o montante, a decisão e o porquê. | Capital × taxa − já pago. Com **Excesso ligeiro que sobe a moderado**, o segundo evento paga só a diferença. |
| 8 | Pagamento e notificação | O mesmo ecrã, **Pagar indemnização (simulado)** | Abrir depois as notificações do Cliente. | O estado só passa a Pago depois da confirmação. O aviso leva [DEMO]. |
| 9 | Evento, regra e evidência no painel | Operador, **Eventos** | Abrir o evento e carregar em verificar. | Fontes, condições, regra, versão dos dados e o mesmo valor ao recalcular. |
| 10 | Falha de dados e evento duplicado | Gestor, **Demo**, passo 3 | **Reenviar o mesmo evento**. Depois **Apagar 8 dias**; o Operador decide em **Eventos**. | O duplicado devolve o mesmo evento, sem segundo pagamento. A falha de 8 dias não paga sozinha. |

## No fim

**Repor demo** apaga as apólices DEMO, os eventos `EVT-DEMO-…` e a chuva injetada. As apólices reais, as propostas e os eventos reais ficam. Uma apólice real que já tenha um evento com dados reais não entra na demonstração.
