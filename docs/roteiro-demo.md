# Roteiro da demonstração (backend)

Cerca de 12 minutos (10 demonstrações + 2 minutos de dados). Os pedidos estão por ordem em `tools/demo.http`. O pagamento é **sempre simulado**: dizemos "valor calculado" e só dizemos "pagamento recebido" quando o evento está `Pago`.

## Antes de começar

1. A API arranca com migrações e semeia os dados de referência. A base da Render é partilhada entre dev e prod: **não** se aplicam migrações à mão.
2. Entrar como Gestor (`POST /auth/entrar`). As contas de demonstração existem só com `Autenticacao:Demo:Activo`.
3. `GET /cobertura/zonas/Huila`:
   - se Huíla estiver `SoGrelha`, há duas saídas. A melhor é importar o ficheiro da estação da NOSSA (secção "Um ficheiro, uma província" abaixo);
   - a alternativa é `PUT /parametros/COBERTURA_ACEITA_SO_GRELHA` com `{ "valor": 1, "motivo": "…" }`. Diga-o em voz alta: é uma decisão do Gestor, fica auditada e é reversível.

## Sequência: as 10 demonstrações obrigatórias do enunciado

Cada linha é provada por `DemonstracoesObrigatoriasTests` (matriz em `docs/requisitos-nossa.md`).

| # | Demonstração | Pedido | O que dizer |
|---|---|---|---|
| 1 | Cliente fictício e localização | `POST /agricultores`, `/fazendas` (GPS), `/parcelas` | Dados fictícios, marcados `[DEMO]`. |
| 2 | Cobertura, prémio e indemnização possível | `POST /cotacoes` | `niveisIndemnizacao`: nível, "chuva ≤ X % da normal", % do capital e valor em AOA. |
| 3 | Aceitar e pagar o prémio (simulado) | `POST /propostas/{id}/aceitar`, `/pagamento`, `/pagamentos-premio/{id}/simular-confirmacao` | Pagamento sempre simulado. |
| 4 | Apólice digital | `POST /propostas/{id}/emitir`, `GET /ecras/apolice/{id}` | O cliente só vê as suas. |
| 5 | Dado climático externo | `POST /eventos/inamet/chuva` (ou `GET /dados/estado`) | Fonte, data, local, versão e `origemDados` guardados. |
| 6 | Sem activação e com activação | `POST /demo/fluxo/SemActivacao`, `POST /demo/fluxo/Seca` | 94 % da normal: nada a pagar. 40 %: nível 2. |
| 7 | Indemnização automática | resultado do passo 6; `POST /eventos/gerar-automatico` | O worker gera o evento quando a janela fecha; repetir não duplica. |
| 8 | Pagamento e notificação | evento `Pago`; `GET /notificacoes?agricultorId=…` | Ordem e confirmação auditadas. |
| 9 | Evento, regra e evidência no painel | `GET /eventos/{id}/evidencia`, `GET /ecras/painel-gestor` | Entradas gravadas, passos, trilho de auditoria; exposição e alertas. |
| 10 | Falha de dados e evento duplicado | `POST /demo/fluxo/FalhaDeDados`, `POST /demo/fluxo/EventoDuplicado` | Fonte crítica → Suspenso, sem pagamento. O mesmo evento duas vezes → o mesmo id. |

Extras, se houver tempo: `POST /demo/fluxo/Divergencia` e a decisão do Operador (`POST /eventos/{id}/decisao`).

## Dois minutos de dados: ingestão, qualidade, backtest e calibração

| Pedido | O que dizer |
|---|---|
| `GET /dados/estado` | O caminho do dado em 8 passos; frescura, saúde e calibração por fonte. |
| `GET /qualidade/resumo`, `GET /qualidade/conflitos` | Valores suspeitos e rejeitados nunca são alterados; conflitos ficam em quarentena até o Gestor decidir. |
| `POST /backtest` → `GET /backtest/{id}` | Com quantos anos acertaria a apólice: frequência por nível, perda empírica vs assumida, loss ratio. |
| `POST /calibracao/executar` → `GET /calibracao/{id}` | Viés, RMSE e concordância de cada fonte contra a de referência; `propor-parametros` cria versões Provisórias, nunca promove. |

## Um ficheiro, uma província (1 minuto)

Pedidos 19 a 21 de `tools/demo.http`. O ficheiro é uma série gerada para a demonstração, nunca os dados da NOSSA (que são Restritos).

| Pedido | O que dizer |
|---|---|
| `GET /cobertura/mapa` | Antes: a província escolhida (ex. Namibe) está `SemDados` ou `SoGrelha`. |
| `POST /ficheiros-dados` (Gestor, província, município, coordenadas e o CSV) | A prévia mostra o período, o local (novo ou existente), as contagens (válidas, suspeitas, rejeitadas, duplicadas, conflitos em quarentena) e o estado da cobertura antes e depois. Nada está gravado ainda. |
| `POST /lotes/{loteId}/aceitar` | Grava a série, arranca a qualidade em segundo plano (`trabalhoId`) e devolve a cobertura nova. |
| `GET /cobertura/mapa` | Depois: com uma série de vários anos (os mínimos da cobertura), coordenadas exactas e aceite pelo Gestor, a província muda de cor (`corToken` `parcial`) sem tocar em código. O exemplo curto de `demo.http` (5 dias) mostra o fluxo, mas a prévia diz que a cobertura não sobe e porquê. |

Se perguntarem por ficheiros grandes: a NOSSA envia um ficheiro de cada vez (até 5 MB e 50 000 linhas); a entrada em massa saiu do contrato.

## O que dizer se perguntarem

- **Os números são reais?** Os parâmetros com `PARAMETRO_ILUSTRATIVO` são exemplos, à espera dos valores da NOSSA. O motor e a cadeia de decisão são os reais.
- **E o imposto?** Ainda não está definido (`IMPOSTO_POR_DEFINIR`): o prémio por níveis não o inclui.
- **Os dados de chuva?** Estações da NOSSA importadas um ficheiro de cada vez; a grelha de satélite só conta como preliminar. Ver `docs/datasets-nossa.md`.
