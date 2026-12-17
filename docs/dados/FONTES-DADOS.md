# Fontes de dados (fecho dos dados, 2026-12-17)

Só o que está no código e nos testes. Os números sem confirmação da NOSSA estão marcados **[A CONFIRMAR com a NOSSA]**.

## Modelo recomendado pela NOSSA

| Fonte | Papel recomendado | Código no backend | Papel configurado hoje | Acesso | Resolução | Latência típica | Licença e atribuição | Estado |
|---|---|---|---|---|---|---|---|---|
| INAMET (estações) | **Principal** | `INAMET` | Principal (inactiva até ao acordo) | `POST /eventos/inamet/chuva` (chave de sistema), pacotes | Diária, ponto | 1 dia [A CONFIRMAR] | Acordo com o INAMET [A CONFIRMAR] | Provisória, inactiva |
| GGPEN (satélite) | **Confirmação** | `GGPEN` | Confirmação, prioridade 0 (novo) | Ficheiro (`observacao_v1`), `POST /fontes/ggpen/indices`, `/areas-agricolas` | Diária, grelha | [A CONFIRMAR] | Acordo com o GGPEN [A CONFIRMAR] | Provisória, activa |
| INAMET + GGPEN | **Modelo nacional combinado** | regra em `ChuvaJanelaService` | Activo quando a decisora é estação e há satélite atribuído | — | — | — | — | Implementado |
| CHIRPS v3.0 (pêntadas) | **Sombra** (nunca decide) | `CHIRPS_PENTADAS` | Sombra, sem atribuições (novo) | `tools/extrair_chuva.py` offline → `POST /fontes/chirps/importar` | Pêntada, 0,05° | ~3 semanas (final), 2 dias (prelim.) | CC BY 4.0; citar doi:10.15780/G2JQ0P | Sombra, activa |
| CHIRPS (diária, já existente) | — | `CHIRPS` | **Principal, prioridade 2** (diferença D1) | Ficheiro | Diária | — | CC BY 4.0 | Provisória, activa |
| Copernicus ERA5 (Open-Meteo) | **Contingência** | `ERA5` | Contingência, prioridade 2 (novo) | `Era5OpenMeteoAdapter` (HTTP, host fixo) + worker | Diária, ~0,25° | ~5 dias | Copernicus C3S (ERA5) + Open-Meteo CC BY 4.0; **uso gratuito só não comercial** [A CONFIRMAR com a NOSSA] | Provisória, activa |
| ERA5-Land (já existente) | — | `ERA5LAND` | Confirmação 1 e Contingência 1 | Ficheiro (`extrair_chuva.py`, CDS) | Horária → diária | ~5 dias | CC BY 4.0 (CDS) | Provisória, activa |
| NASA POWER | Sombra (opcional) | `NASA_POWER` | Sombra, inactiva, sem atribuições | Só ficheiro (sem adaptador) | Diária, 0,5° | ~2 dias | NASA, dados abertos | **FORA DO ÂMBITO** por decisão (fica inactiva) |

**Diferenças com o modelo da NOSSA (decisão D1).** As fontes já configuradas não mudam: `CHIRPS` continua Principal (prioridade 2) e `ERA5LAND` continua Confirmação/Contingência. Mudar papéis é uma decisão do Gestor (`PUT /fontes/{id}` e atribuições), auditada. As fontes novas seguem o modelo da NOSSA.

## Fluxo único (D2)

```
receber → normalizar (observacao_v1) → validar → aceitar → qualidade → recalcular derivados → cobertura/saúde → calibração "desactualizada"
```

1. **Receber**: lote JSON, ficheiro, pacote da NOSSA, importação em massa, adaptador (ERA5) ou `POST /fontes/chirps/importar`.
2. **Normalizar**: unidade em mm, hora do dia, códigos de falta. Fica guardado o valor bruto, a unidade original, o código de falta e a linha de origem.
3. **Validar**: contrato, versão e período. Um conflito entre pacotes vai para **quarentena** (`GET /qualidade/conflitos`).
4. **Aceitar**: imutável; uma correcção chega numa versão nova.
5. **Qualidade** (trabalho `AvaliarQualidade`): `Valida`, `Suspeita` ou `Rejeitada`. O valor nunca muda.
6. **Derivados** (trabalhos `RecalcularPentadas` e `RecalcularClimatologia`): só com `Valida`, e `Suspeita` só se `QUALIDADE_PENTADAS_ACEITA_SUSPEITA = 1`.
7. **Cobertura e saúde**: calculadas na consulta (`GET /qualidade/resumo`, `GET /dados/estado`).
8. **Calibração**: fica "Desactualizada" quando entram dados depois da última calibração concluída (`GET /dados/estado`).

Todos os passos assíncronos são trabalhos e aparecem em `GET /trabalhos/{id}`.

## "Nível crítico"

Nos documentos da NOSSA, "Crítica" é a **prioridade** do INAMET, do GGPEN e de INAMET+GGPEN (o CHIRPS e o Copernicus são "Alta"). Não há limiares numéricos. Os limiares de saúde vêm de parâmetros:

| Parâmetro | Valor | Estado | Uso |
|---|---|---|---|
| `DADOS_COMPLETUDE_MIN_PCT` | 80 % | já existia | abaixo → **Crítica** |
| `QUALIDADE_COMPLETUDE_DEGRADADA_PCT` | 95 % | Ilustrativo (novo) | abaixo → Degradada |
| `DADOS_ATRASO_MAX_DIAS` | 10 dias | já existia | sem dados há mais → **Crítica** |
| `FRESCURA_DEGRADADA_DIAS` | 5 dias | Ilustrativo (novo) | sem dados há mais → Degradada |
| `FRESCURA_JANELA_DIAS` | 30 dias | Ilustrativo (novo) | janela da completude; uma fonte Crítica só suspende eventos cuja janela acabou há menos que isto |
| `QUALIDADE_MAX_DIARIO_MM` | 300 mm | Ilustrativo (novo) | acima → Suspeita (pode ser um extremo real) |
| `QUALIDADE_ZEROS_SEGUIDOS_MAX` | 30 dias | Ilustrativo (novo) | zeros seguidos na época das chuvas → Suspeita |
| `QUALIDADE_REPETIDOS_MAX` | 7 dias | Ilustrativo (novo) | o mesmo valor > 0 seguido → Suspeita |
| `QUALIDADE_PENTADAS_ACEITA_SUSPEITA` | 0 | Ilustrativo (novo) | 1 = as Suspeita entram nas pêntadas |
| `CALIBRACAO_ANOS_MIN` | 10 anos | Ilustrativo (novo) | backtest: abaixo → `AMOSTRA_PEQUENA` |
| `CALIBRACAO_PARES_MIN` | 30 pares | Ilustrativo (novo) | calibração: abaixo não grava margem |
| `CALIBRACAO_PENTADA_SECA_MM` | 5 mm | Ilustrativo (novo) | pêntada "seca" para a concordância entre fontes |
| `NDVI_PODE_SUSPENDER_PAGAMENTO` | 0 (falso) | Ilustrativo (novo) | o NDVI é só evidência |

Todos os novos estão **[A CONFIRMAR com a NOSSA]**. Nenhum número foi apresentado como vindo da NOSSA.

## Fonte crítica e alerta ao Gestor (D3)

- Uma fonte Principal ou de Contingência activa em estado **Crítica** gera um registo de auditoria `AlertaDadosGestor`. Aparece também em `GET /qualidade/resumo` e `GET /dados/estado`.
- **Porquê a auditoria e não uma notificação:** as notificações existentes pedem um agricultor.
- Se **todas** as fontes que decidiram uma janela recente estão Críticas, o evento fica **Suspenso** com o motivo `FONTE_CRITICA`.

## Modelo combinado INAMET + GGPEN (D8)

- **Quando se aplica:** a fonte que decide é uma estação (`Tipo = Estacao`) e a província tem uma fonte de Confirmação por satélite (`Tipo = Grelha`) atribuída.
- **Estados possíveis:**
  - **Concordante**, quando os dois estão dentro da tolerância (`FONTES_TOLERANCIA_MM`);
  - **Preliminar**, quando falta o satélite numa pêntada (`SEM_CONFIRMACAO_SATELITE`);
  - **Divergente**, quando a diferença passa a tolerância. Já existia e vai para revisão.
- **Evidência guardada:** os dois valores, a regra e as versões dos parâmetros (`EvidenciaJson`).
- Com uma grelha como decisora (por exemplo o CHIRPS hoje), nada muda.

## Dados simulados, manuais e reais

- `ObservacaoPrecipitacao.OrigemDados` vale `real` (por omissão), `simulada` ou `manual`.
- Se houver valores `simulada` entre os que decidem uma janela, o estado fica no máximo **Preliminar** (`DADOS_SIMULADOS`). Nunca há pagamento automático com eles.
- A chuva manual da demonstração continua marcada `manual`.

## Chamadas externas (D7)

- Só para `archive-api.open-meteo.com` (`Era5OpenMeteoAdapter.HostsPermitidos`). O URI é construído no código, nunca recebido de um utilizador.
- Tempo limite: `FontesExternas:TimeoutSegundos` (20 s).
- Tentativas com espera crescente: `Tentativas` (3).
- Cache por ponto e período: `CacheMinutos` (180).
- Limite de pedidos por ciclo: `Era5MaxPedidosPorCiclo` (40).
- O worker corre a cada `Era5IntervaloMinutos` (360 min) e nunca em `Testing`.
- **Copernicus CDS directo:** **FORA DO ÂMBITO** por decisão. Fica só a interface (`IClienteCopernicusCds`) e a opção `FontesExternas:CopernicusCdsChave`, opcional e vazia; sem chave está desactivado. O ERA5 chega pelo Open-Meteo.

## ERA5 por ambiente (importação por ficheiro, F5)

| Ambiente | `FontesExternas:Era5Activo` | Onde |
|---|---|---|
| Development | `true` | `appsettings.Development.json` |
| Staging | `true` | `appsettings.Staging.json` |
| Production | **`false`** | `appsettings.Production.json` |

- Na Render muda-se sem tocar no código com a variável `FontesExternas__Era5Activo` (`true` ou `false`). Não é obrigatória: sem ela vale o ficheiro do ambiente.
- **Porquê desligado em produção:** o plano gratuito do Open-Meteo é só para uso **não comercial** (termos do Open-Meteo; os dados ERA5 em si são Copernicus C3S, CC BY 4.0). Um seguro agrícola vendido é uso comercial. Ligar em produção pede um plano comercial do Open-Meteo, ou o CDS directo, e a confirmação da NOSSA. **[A CONFIRMAR com a NOSSA]**
- Desligado, o ERA5 continua no catálogo; só o worker e o adaptador HTTP não correm.
- **NASA POWER:** fora do âmbito por decisão. A fonte `NASA_POWER` fica semeada, **inactiva** e sem atribuições.
