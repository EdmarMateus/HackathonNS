# Parâmetros do produto (versionados)

Cada produto (por exemplo, "Seguro Milho Sequeiro") tem **versões**. Os parâmetros de uma versão nunca são editados: muda-se **publicando uma versão nova**. A versão nova passa a ser a activa e a anterior fica inactiva. As apólices já emitidas **continuam ligadas à versão que contrataram** (`apolice.produtoId`). Só as novas adesões usam a versão nova.

## Parâmetros

| Campo | O que é | Limites aceites | Milho (v1) |
|---|---|---|---|
| `taxaPremio` | Prémio puro em % do capital | 0 a 0,5 | 0,042 (4,2%) |
| `margemPercentual` | Margem da seguradora sobre o prémio puro | 0 a 1 | 0,28 |
| `impostoPercentual` | Imposto sobre (prémio puro + margem) | 0 a 0,5 | 0,03 |
| `capitalPorHectare` | AOA segurados por hectare | > 0 | 250 000 |
| `prazoAdesaoDiasAposSementeira` | Até quantos dias após a sementeira se pode aderir | 0 a 60 | 15 |
| `minimoCoberturaDadosPercentual` | Mínimo de dias com leitura para fechar uma fase; abaixo disto a fase fica **suspensa** (não paga nem recusa) | 0,5 a 1 | 0,80 |
| `limiteAutorizacaoAutomatica` | Indemnizações **até** este valor ficam autorizadas pela regra automática; acima disso ficam a aguardar a decisão de um funcionário (abre um caso de prioridade alta). 0 = tudo precisa de autorização | ≥ 0 | 1 000 000 |
| `fases[]` | Janelas de cobertura | ver abaixo | 2 fases |

Regras das fases:
- `diaInicio`/`diaFim` contam a partir da sementeira (dia 0). A primeira fase começa no dia 0, e as fases são **contíguas**: sem buracos e sem sobreposição.
- `pesoCapital` está em ]0, 1] e a **soma dos pesos é 1** (tolerância de 0,0001).
- `saidaMm ≥ 0` e `gatilhoMm > saidaMm`. Os nomes das fases são únicos.

Milho v1:
- Fase 1 · Estabelecimento: dias 0–29, peso 40%, gatilho 60 mm, saída 20 mm.
- Fase 2 · Floração: dias 30–59, peso 60%, gatilho 90 mm, saída 30 mm.

## Fórmulas

- **Prémio** = capital × taxa → + margem → + imposto. Exemplo para 2 ha de milho: 500 000 × 4,2% = 21 000; + 28% = 26 880; + 3% = **27 686,40 AOA**.
- **Severidade da fase** = (gatilho − chuva) ÷ (gatilho − saída), limitada a [0, 1].
- **Valor da fase** = capital × peso × severidade. O total é a soma das fases **fechadas**, com o capital como tecto.

## Receita: mudar o gatilho da Fase 2 de 90 para 70 mm

Todos os pedidos de funcionário levam `X-Demo-Perfil: FuncionarioNossa` e `X-Demo-Utilizador: <nome>`. O nome tem de ir codificado para URL se tiver acentos.

1. **Encontrar a versão activa do milho:**
   ```bash
   curl -s $API/api/v1/produtos | jq '.[] | select(.cultura=="Milho") | {id, versao, nome}'
   ```
2. **Simular antes de publicar.** Este passo não grava nada. Envia todos os parâmetros, com a Fase 2 já a 70:
   ```bash
   curl -s -X POST $API/api/v1/produtos/$ID/simular-impacto \
     -H 'content-type: application/json' -H 'X-Demo-Perfil: FuncionarioNossa' \
     -d '{"taxaPremio":0.042,"margemPercentual":0.28,"impostoPercentual":0.03,"capitalPorHectare":250000,
          "prazoAdesaoDiasAposSementeira":15,"minimoCoberturaDadosPercentual":0.8,"limiteAutorizacaoAutomatica":1000000,
          "fases":[{"nome":"Fase 1 · Estabelecimento","diaInicio":0,"diaFim":29,"pesoCapital":0.4,"gatilhoMm":60,"saidaMm":20},
                   {"nome":"Fase 2 · Floração","diaInicio":30,"diaFim":59,"pesoCapital":0.6,"gatilhoMm":70,"saidaMm":30}]}'
   ```
   A resposta tem:
   - `valido` e `erros` (se algo estiver mal, vem `valido: false` com a lista dos erros, sem excepção);
   - `premioExemplo` (o prémio de 2 ha, actual vs proposto);
   - `impactoApolices` (cada apólice activa ou encerrada de **todas** as versões do produto, com o valor actual vs o proposto, recalculado com a chuva real que já existe);
   - `resumo` (os totais e a variação).

   Exemplo real da validação: no cenário A (44 mm na floração) o valor passa de 230 000 para **195 000 AOA**, porque (70−44)/(70−30) × 300 000 = 195 000. Na carteira de demo a variação total foi de **−310 000 AOA**.

   Atenção: baixar o gatilho **reduz** o que se paga (é preciso chover menos para haver pagamento).
3. **Publicar a nova versão.** É o mesmo corpo, mais `"motivo"` (5 a 500 caracteres):
   ```bash
   curl -s -X POST $API/api/v1/produtos/$ID/versoes -H 'content-type: application/json' \
     -H 'X-Demo-Perfil: FuncionarioNossa' -H 'X-Demo-Utilizador: Ana%20Lu%C3%ADsa' \
     -d '{ ...os mesmos parâmetros..., "motivo":"Calibração: gatilho da floração de 90 para 70 mm"}'
   ```
   Devolve **201** com a v2. O nome fica "Seguro Milho Sequeiro · v2", com `activo: true` e `criadoPor` igual ao nome do cabeçalho.
4. **Confirmar:**
   - `GET /produtos/$ID/versoes` mostra a v2 activa (0 apólices em vigor) e a v1 inactiva (com as apólices que já tinha).
   - `GET /auditoria?entidade=Produto` mostra quem publicou, o motivo e o resumo das diferenças ("Fase 2 · Floração: gatilho 90 → 70").

Regras de segurança:
- Só se cria uma versão nova a partir da **versão activa**. Tentar a partir da v1 depois de existir a v2 dá 400.
- Os perfis `Agricultor` e `Inspector` recebem **403**.
- A troca é feita numa transacção: nunca ficam duas versões activas da mesma cultura **na mesma região** (índice único parcial em (Cultura, RegiaoCodigo) na BD).
- Para voltar atrás, publica-se uma v3 com os valores antigos. O histórico nunca se apaga.

## P5 · Índice, raio, regiões e produtos [DEMO]

### Campos novos

| Campo | O que é | Limites | Omissão |
|---|---|---|---|
| `raioMaximoEstacaoKm` | Distância máxima da lavra à estação. Acima disto usa-se a célula CHIRPS. | 1 a 100 | 30 (**exemplo**) |
| `regiaoCodigo` (só em `POST /produtos/{id}/versoes`) | Vazio = nacional. `R1`…`R7` cria ou actualiza a versão **regional** dessa cultura. | R1–R7 ou vazio | vazio |
| `fases[].indice` | `AcumuladaMm`, `Cdd` ou `Spi` | — | `AcumuladaMm` |

Regras por índice:
- **AcumuladaMm**: `gatilhoMm > saidaMm ≥ 0`, em mm. Paga **abaixo** do gatilho. Severidade = (G − P) ÷ (G − S).
- **Cdd**: `gatilhoMm` e `saidaMm` são **dias** (inteiros, 1 a duração da fase) e `saidaMm > gatilhoMm`. Paga **acima** do gatilho. Severidade = (D − G) ÷ (S − G). Dia seco = menos de 1 mm. Um dia sem leitura interrompe a sequência.
- **Spi**: recusado na validação ("indicador ainda não disponível: falta a série histórica da estação").

### Um gatilho fixo de 60/90 mm não serve para o país todo

O Milho v1 foi calibrado para o planalto (Huíla e Huambo). No Sudoeste (R5: Namibe, Cunene), a chuva normal de uma fase de 30 dias pode ficar abaixo de 60 mm. Com o mesmo gatilho, o seguro pagaria quase todos os anos, o que não é um seguro mas um subsídio, e o prémio de 4,2% seria muito baixo. No Noroeste (R1) acontece o contrário. A solução prevista:
1. Manter o produto **nacional** como omissão.
2. Publicar **versões regionais** (`regiaoCodigo`) com gatilhos calibrados com as séries históricas do INAMET de cada região.
3. Em fases curtas, ou onde o problema é a seca a meio da fase e não o total, usar **CDD** em vez de mm.

### Produtos [DEMO] (a confirmar com INAMET/NOSSA)

| Produto | Fases | Nota |
|---|---|---|
| [DEMO] Seguro Mandioca | mm | ciclo longo; janelas de exemplo |
| [DEMO] Seguro Feijão | fase 1 mm; fase 2 **CDD** (gatilho 10, saída 20 dias) | exemplo de índice CDD |
| [DEMO] Seguro Massambala | mm | |
| [DEMO] Seguro Batata-doce | mm | |
| [DEMO] Seguro Amendoim | mm | |
| [DEMO] Seguro Arroz de sequeiro | mm | |

**Todos os valores (taxas, capital por hectare, fases, gatilhos e janelas) são exemplos para a demonstração.** Não há calendário oficial por cultura e região na BD: **a confirmar com o INAMET e a NOSSA** antes de qualquer uso real.

### Exemplo: versão regional do milho para o Sudoeste

```bash
curl -s -X POST $API/api/v1/produtos/$ID_MILHO/versoes -H 'content-type: application/json' \
  -H 'X-Demo-Perfil: FuncionarioNossa' -H 'X-Demo-Utilizador: Ana' \
  -d '{ ...parâmetros do milho com gatilhos calibrados..., "raioMaximoEstacaoKm":30, "regiaoCodigo":"R5",
        "motivo":"Versão regional Sudoeste: gatilhos calibrados à chuva normal da região"}'
```
A versão nacional continua activa para as outras regiões. As cotações da R5 passam a usar a regional.
