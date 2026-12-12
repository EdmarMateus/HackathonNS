# Apresentação ao júri: guião, fórmulas e respostas

O júri avalia **fluxo** e **explicabilidade**. Em cada passo mostramos *porquê*, não só *quanto*.

## Guião de 7 minutos

Antes de começar: a app está aberta em `/`, a consola demo (Ctrl+Shift+D) foi limpa, o servidor foi acordado e uma segunda aba está aberta em `/nossa`.

| Tempo | O que fazer | O que dizer |
|---|---|---|
| 0:00–0:40 | Entrada: apontar para o pluviómetro. | "Medimos a chuva na estação INAMET mais próxima. Se chover menos do que o milho precisa, o agricultor recebe, sem vistoria e sem papelada. Este tubo é a apólice inteira." |
| 0:40–2:00 | Agricultor → Simular. Mostrar os 5 passos: fazenda, parcela, cultura, área e o deslizador de mm. Depois Rever e contratar, com caixas por marcar, e Pagar. | "O prémio é calculado à vista: 27 686,40 AOA para 500 000 de capital. Antes de contratar, o agricultor lê o risco de base: a estação pode medir diferente da lavra. O deslizador é só uma estimativa, não uma decisão." |
| 2:00–3:15 | Consola: Carregar A, depois Avançar 10 dias três vezes. No Início, o pluviómetro desce e chegam toasts. | "Isto são leituras INAMET a chegar. A cada leitura, a plataforma recalcula sozinha e avisa o agricultor. A floração fechou com 44 mm, abaixo do gatilho de 90." |
| 3:15–4:15 | Agricultor → Quanto vou receber. | "Calculado, autorizado, pago: três passos à vista. A conta está aqui: (90 − 44) ÷ (90 − 30) = 76,67%; 500 000 × 60% × 76,67% = 230 000 AOA. A linha do tempo vai da leitura ao pagamento." |
| 4:15–5:00 | Consola: Carregar B. Depois B2. | "Em B choveu 112 mm, por isso não paga, e explicamos porquê com a mesma conta. Em B2 a proposta é recusada com o motivo concreto, por exemplo fora do prazo de 15 dias após a sementeira." |
| 5:00–6:15 | **Mudar um parâmetro sem código.** Perfil NOSSA → Produtos e parâmetros: limite de autorização automática para 200 000. Parte de 1 000 000 no servidor novo e de 250 000 no modo contingência. Mostrar o impacto, escrever o motivo e Publicar. Consola: Carregar A + Avançar ×3. NOSSA → Casos: aparece PR-xxxx "Autorizar indemnização". Abrir, Autorizar, depois Indemnizações → Confirmar pagamento simulado. | "Ninguém mexeu em código. Uma versão nova, com motivo e auditoria. Acima de 200 000, a máquina calcula mas é uma pessoa que autoriza. Cada passo fica no registo." |
| 6:15–7:00 | NOSSA → Visão geral: tocar no "i" de Sinistralidade. Depois Eventos e decisões. | "Cada indicador tem definição e fórmula, e cada total abre a lista que o compõe. O INAMET decide o índice; o GGPEN avisa mas não paga sozinho. Se faltar chuva medida, nunca contamos zero: suspendemos e pedimos vistoria (cenário C)." |

Se o servidor falhar, use o interruptor **Modo contingência** na consola ou o endereço `?mock=1`. Aparece a faixa "Dados de exemplo, sem ligação ao servidor" e o guião é o mesmo.

## Fórmulas com os números dos cenários

**Prémio.** Milho, 2 ha × 250 000 = capital de 500 000 AOA. Arredonda-se a 2 casas, longe de zero.

| Passo | Conta | Resultado |
|---|---|---|
| Prémio puro | 500 000 × 4,2% | 21 000,00 |
| Margem | 21 000 × 28% | 5 880,00 |
| Imposto | (21 000 + 5 880) × 3% | 806,40 |
| **Total** | | **27 686,40 AOA** |

**Indemnização por fase.**

- Severidade = clamp((G − P) ÷ (G − S), 0, 1), em que G é o gatilho, S a saída e P a chuva acumulada.
- Valor = Capital × Peso da fase × Severidade.
- O total nunca passa do capital.

| Fase | Janela | Peso | Gatilho / saída |
|---|---|---|---|
| Fase 1 (estabelecimento) | dias 1–30 | 40% | 60 / 20 mm |
| Fase 2 (floração) | dias 31–60 | 60% | 90 / 30 mm |

| Cenário | Fase 1 | Fase 2 | Total |
|---|---|---|---|
| **A** | 74 mm ≥ 60, logo 0 | 44 mm: (90−44)/(90−30) = 46/60 = 76,67%; 500 000 × 0,6 × 0,7667 = 230 000 | **230 000 AOA** |
| **B** | 74 mm, logo 0 | 112 mm ≥ 90, logo 0 | **0 AOA** (explicado) |
| **B2** | — | — | Recusada: cultura sem produto ou fora do prazo (15 dias) |
| **C** | 74 mm, logo 0 | 19 de 30 dias com leitura (63% < 80%): **suspensa, sem valor** | Abre caso "dados insuficientes" e vistoria. No servidor novo, depois de chegarem as leituras em falta, fecha (35 000 AOA). |

**Qualidade dos dados.** Uma fase fecha se tiver todos os dias. Também fecha depois de terminar se tiver pelo menos 80% dos dias com leitura e uma leitura no último dia, ou se já passaram mais de 10 dias desde o fim. Fora disso fica suspensa: não é zero, fica por decidir.

## Indicadores e a frase para o júri

| Indicador | Fórmula | Frase |
|---|---|---|
| Agricultores únicos | agricultores distintos (NIF) | "Contamos pessoas, não fazendas." |
| Fazendas | contagem | "Um agricultor pode ter várias." |
| Apólices activas | estado Activa | "Só conta como protegido quem pagou o prémio." |
| Capital segurado | Σ capital das activas e encerradas | "É a exposição máxima da carteira." |
| Prémios emitidos | Σ prémio das apólices aceites | "Emitido não é recebido: separamos os dois." |
| Prémios recebidos (simulado) | Σ prémio das activas e encerradas | "Na demonstração o pagamento é simulado." |
| Indemnizações calculadas | Σ capital × peso × severidade | "A plataforma calcula sozinha, sem vistoria." |
| Indemnizações autorizadas | Σ autorizadas ou pagas | "A decisão de pagar é da NOSSA." |
| Indemnizações pagas (simulado) | Σ estado pago | "Só aqui o agricultor recebeu." |
| Sinistralidade | calculadas ÷ prémios recebidos | "Num ano de seca passa de 100%: é para isso que serve o resseguro." |
| Taxa de indemnização | apólices com indemnização ÷ apólices com decisão | "Mostra se os gatilhos estão bem calibrados." |
| Casos abertos | casos não fechados | "Tudo o que precisa de uma pessoa aparece aqui." |

## INAMET e GGPEN: como cada evento chega à decisão

- **INAMET (chuva diária):** `POST /eventos/inamet/chuva`. A leitura é guardada sem duplicados (idempotente). Depois:
  - todas as apólices activas ligadas à estação são reavaliadas;
  - a fase que fecha gera o índice e o valor;
  - a indemnização segue a regra: até ao limite fica autorizada automaticamente, acima vai para a fila de casos;
  - o agricultor é notificado com uma frase simples.
- **GGPEN (alerta de seca):** `POST /eventos/ggpen/alerta`. Avisa os agricultores da província e fica na linha do tempo. **Não paga nem muda o índice:** é corroboração, não medição.
- **Dados em falta:** nunca contam como zero. Abaixo de 80% a decisão fica suspensa, abre-se um caso de qualidade de dados e uma vistoria técnica. O inspector relata, mas não decide.

## 12 perguntas prováveis do júri

1. **E se a estação medir diferente da lavra?** É o risco de base. Avisamos antes de contratar e há "Comunicar problema", que abre um caso com resposta humana.
2. **Quem decide pagar?** Até ao limite decide a regra automática, que fica auditada. Acima do limite decide um funcionário NOSSA. O inspector nunca decide.
3. **E se faltar dados?** Não contamos zero. A decisão fica suspensa, abre-se um caso e uma vistoria.
4. **Como se muda um gatilho?** Em Produtos e parâmetros: simular o impacto, escrever o motivo e publicar uma versão nova. Não é preciso código.
5. **Muda as apólices já contratadas?** Não. Cada apólice fica com a versão que contratou. O aviso aparece no ecrã.
6. **Porque não paga em B?** Choveu 112 mm, acima do gatilho de 90. A conta está no ecrã.
7. **O GGPEN paga?** Não. Avisa e corrobora. Só o índice INAMET decide.
8. **E se o servidor cair durante a demonstração?** Usamos o modo contingência, com os mesmos cenários e dados de exemplo assinalados.
9. **Funciona para quem lê mal?** Tem frases curtas, ícone e texto, litros e baldes, alvos grandes, e uma tarefa por ecrã.
10. **Há dinheiro real?** Não. A faixa "PAGAMENTO SIMULADO" está sempre visível.
11. **Como se audita?** Cada publicação, decisão, autorização e pagamento fica em Auditoria, com quem, quando e porquê.
12. **Escala para outras culturas e províncias?** Sim. Os produtos são dados versionados e as estações são uma tabela. A carteira fictícia mostra 5 províncias.

## Lista de verificação (10 minutos antes)

1. Abrir `https://cadelabs-api-dev.onrender.com/health` e esperar por `{"status":"ok"}`. O servidor pode demorar até 1 minuto a acordar.
2. Abrir a app. Na consola, carregar em **Acordar servidor**.
3. Consola: **Limpar demo**. Só apaga dados [DEMO].
4. Repor o limite de autorização automática no valor de partida, publicando uma versão com o motivo "Repor para a demonstração".
5. Ensaiar Carregar A + Avançar ×3 e confirmar 230 000 AOA. Depois limpar outra vez.
6. Confirmar que o modo contingência está **desligado**: sem faixa amarela.
7. Ecrã a 100% de zoom e notificações do sistema silenciadas.
8. Ter uma segunda aba aberta em `/nossa` (perfil Funcionário NOSSA).
9. Plano B: ter `?mock=1` pronto e ensaiado.
10. Cronómetro visível e marcação aos 3:15 e aos 5:00.
