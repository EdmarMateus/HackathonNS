# Regras do seguro e estados

## Regras puras implementadas na Fase 0

`MotorDeActivacao.Avaliar` recebe risco, precipitação acumulada, referência e regra configurável. Os limites iniciais do protótipo seguem o anexo: seca activa nos rácios ≤0,80 (25%), ≤0,60 (50%) e ≤0,40 (100%); excesso de chuva nos rácios ≥1,30 (25%), ≥1,50 (50%) e ≥1,80 (100%). Os limites são inclusivos. São valores de demonstração/configuração, não uma tarifa ou condição homologada. A avaliação exige precipitação não negativa e referência positiva; qualidade e completude das observações terão de ser verificadas antes de chamar o motor.

`CalculadoraPremio.Calcular` aplica `capital × taxa_percentual ÷ 100`. A taxa, número de casas e modo de arredondamento são entradas explícitas; não existe taxa padrão. A chamada de teste usa duas casas e `AwayFromZero` somente para exercitar o cálculo, não como decisão contratual.

## Condições contratuais

ProductVersion publicada é imutável. Quote fixa versão, inputs, prémio, moeda e validade; Proposal regista aceitação e hash das condições. Emitir Policy apenas após prémio simulado confirmado e proposta válida, numa operação idempotente. PolicySnapshot conserva limiares, fases, vigência, cobertura, capital, tarifa, fonte principal, alternativas homologadas, regras de qualidade, arredondamento e método de agregação. Alterar produto não altera nenhuma destas condições.

Elegibilidade, carência, franquias, exclusões, beneficiário, acumulação entre fases e validade da cotação são questões abertas. Sem decisão, não assumir um produto comercial operacional.

## Indicadores

P(W) é a soma de precipitação diária em mm de todos os dias da janela, com uma observação seleccionada por dia e célula/estação contratada. P10 e P30 usam respectivamente 10 e 30 dias completos. Proposta de representação: datas de cobertura inclusivas no domínio, convertidas para intervalo temporal [início do primeiro dia, início do dia seguinte ao último) no fuso contratual. Fuso e dia meteorológico devem ser acordados; UTC da recepção não determina o dia da chuva.

Não confundir mm com mm/dia. Não extrapolar parcial, preencher lacuna com zero, misturar previsão com observação ou somar fontes concorrentes. Bloquear quando faltar qualquer dia, existir conflito não resolvido, versão não permitida, qualidade inválida ou dados preliminares não aceites. A tolerância de atraso e a política final/preliminar fazem parte do snapshot; não existem valores implícitos.

## Exemplo exclusivamente fictício

Capital 100.000 AOA e janela de 30 dias; não é tarifa ou condição oficial da NOSSA.

| P30 (mm) | Percentagem | Valor demonstrativo AOA |
|---|---|---|
| > 80 | 0% | 0 |
| > 60 e ≤ 80 | 25% | 25.000 |
| > 40 e ≤ 60 | 50% | 50.000 |
| > 20 e ≤ 40 | 75% | 75.000 |
| ≤ 20, com dados válidos não negativos | 100% | 100.000 |

A configuração deve validar intervalos sem lacunas/sobreposições e percentagens entre 0 e 100. Se existirem limites de capital prévios, não truncar silenciosamente: a regra contratual de acumulação determina o valor elegível; na sua ausência bloquear a nova aprovação. Proposta conservadora de demo: uma ocorrência por apólice/cobertura/fase/janela contratual, sem acumulação automática de janelas móveis sobrepostas.

## Decisões e dinheiro

Evaluation: queued → running → completed ou failed; resultado separado: triggered / not_triggered / blocked. Falha de IO não significa not_triggered. Cada resultado inclui valor observado, limiar, regra/versão, dataset, dias usados, qualidade, cálculo, motivo e limitações.

Event identifica ocorrência contratual; Entitlement identifica direito aprovado, valor e saldo reservado. Uma avaliação activada não paga por si. Aprovação automática só com critérios aprovados no produto; caso contrário encaminhar para Operator.

PaymentOrder: reserved → submitted → succeeded / failed / unknown. Unknown só sai por Reconciliation; não libertar reserva nem reenviar como nova ordem por timeout. Sucesso converte reservado em pago; falha definitiva liberta a reserva uma vez. Restrições: pago ≥ 0, reservado ≥ 0, pago + reservado ≤ capital. Ordens e prémios são sempre simulados.

Policy: issued → active → expired; cancelamento e seus efeitos financeiros precisam de definição. Uma apólice expirada pode ser avaliada por uma janela inteiramente coberta no passado, se o prazo contratual de avaliação permitir; expiração não prova ausência de cobertura histórica.

Reprocessamento fixa nova Evaluation ligada à anterior. Mesmos inputs e versões produzem mesma decisão. Dataset corrigido exige nova evidência e excepção se houver pagamento anterior; nunca reescrever a história nem pagar de novo. Notificação falhada não reabre pagamento. Operator regista decisão e justificação append-only, sem editar limiares ou transformar dados desconhecidos em válidos sem evidência.

## Alinhamento com o PDF recebido (pp. 4–7)

Para seca, a decisão liquidável só ocorre após fechar a janela e cumprir o prazo de finalização contratual; progresso e alertas não são pagamentos. P10/P30 incluem o dia final. Exigir todos os dias válidos. Extremos plausíveis são sinalizados para revisão, sem serem eliminados automaticamente.

O PDF propõe direito acumulado `min(C, soma(C × peso_fase × severidade_fase))`, pesos não negativos com soma ≤ 1. Novo valor a ordenar: `max(0, direito_acumulado − pagos_confirmados − reservas_activas)`. Dentro da fase e risco, janelas sobrepostas usam a maior severidade, salvo regra contratual diferente. Seca e excesso na mesma fase usam máximo ou sublimites definidos antes da emissão. Estes parâmetros continuam sujeitos a homologação. A opção anterior de uma única janela era um corte de demo, não cobertura de RF34.

RF38 exige autorização automática dos casos limpos que cumpram cobertura, qualidade, capital, duplicidade e destino; não impor aprovação humana geral. Excepções financeiras têm segregação e dupla aprovação; ninguém aprova o próprio ajuste. RF10 exige responsáveis distintos na aprovação de produto. O PDF não autoriza produto comercial nem pagamentos reais.

Excesso fictício: P30 < 180 → 0%; [180,220) → 25%; [220,260) → 50%; [260,300) → 75%; ≥300 → 100%. Tabela apenas demonstrativa, escolhendo uma cobertura na demonstração.
