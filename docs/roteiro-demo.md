# Roteiro da demonstração (backend)

Cerca de 10 minutos. Os pedidos estão por ordem em `tools/demo.http`. O pagamento é **sempre simulado**: dizemos "valor calculado" e só dizemos "pagamento recebido" quando o evento está `Pago`.

## Antes de começar

1. A API arranca com migrações e semeia os dados de referência. A base da Render é partilhada entre dev e prod: **não** se aplicam migrações à mão.
2. Entrar como Gestor (`POST /auth/entrar`). As contas de demonstração existem só com `Autenticacao:Demo:Activo`.
3. `GET /cobertura/zonas/Huila`:
   - se Huíla estiver `SoGrelha`, há duas saídas. A melhor é importar o pacote da NOSSA e validar a estação (`docs/cobertura.md`, passo a passo);
   - a alternativa é `PUT /parametros/COBERTURA_ACEITA_SO_GRELHA` com `{ "valor": 1, "motivo": "…" }`. Diga-o em voz alta: é uma decisão do Gestor, fica auditada e é reversível.

## Sequência

| # | O que mostrar | Pedido | O que dizer |
|---|---|---|---|
| 1 | Painel | `GET /ecras/painel-gestor` | Carteira, cobertura por província, parâmetros por confirmar, missões abertas. |
| 2 | Mapa | `GET /cobertura/mapa` | 21 províncias (Lei 14/24). Cor por estado; Luanda e Moxico com limite anterior a 2024. |
| 3 | Seca | `POST /demo/fluxo/Seca` | Cotação, proposta, aceitação, prémio (simulado), apólice, evento. A chuva acumulada na janela ficou abaixo do limite da apólice. |
| 4 | Apólice | `GET /ecras/apolice/{id}` | Tudo num ecrã; os botões vêm de `proximasAccoes`. Avisos `PARAMETRO_ILUSTRATIVO` e `IMPOSTO_POR_DEFINIR` visíveis. |
| 5 | Explicação | `GET /explicacao?tipo=evento&id=…&formato=texto` | Porque pagou: janela, chuva acumulada, gatilho, saída, valor calculado. |
| 6 | Excesso de chuva | `POST /demo/fluxo/ExcessoChuva` | Produto de excesso: 261 mm contra 180 mm, 50 % do capital. |
| 7 | Divergência | `POST /demo/fluxo/Divergencia` | As fontes não concordam: fica `EmRevisao`. Ninguém paga sem uma pessoa decidir. |
| 8 | Decisão | Operador: `POST /eventos/{id}/decisao` com motivo | Só o Operador decide (o Gestor não vê o botão). Fica na auditoria. |
| 9 | Missão | `POST /missoes` e o Inspector a ver só a sua | Vistoria no terreno. O relatório não muda decisões. |
| 10 | Parâmetros | `GET /parametros/pendentes/resumo`, `POST /parametros/importar?modo=previa` | O que falta a NOSSA confirmar; a prévia mostra antes e depois sem gravar. |

## O que dizer se perguntarem

- **Os números são reais?** Os parâmetros com `PARAMETRO_ILUSTRATIVO` são exemplos, à espera dos valores da NOSSA. O motor e a cadeia de decisão são os reais.
- **E o imposto?** Ainda não está definido (`IMPOSTO_POR_DEFINIR`): o prémio por níveis não o inclui.
- **Os dados de chuva?** Estações da NOSSA importadas por pacote; a grelha de satélite só conta como preliminar. Ver `docs/datasets-nossa.md`.
