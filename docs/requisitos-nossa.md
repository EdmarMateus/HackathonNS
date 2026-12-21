# Requisitos da NOSSA: matriz de cumprimento

Fonte: enunciado "Hackathon Nossa Seguros 3.ª Edição" (secções Capacidades obrigatórias, Demonstrações Obrigatórias, Requisitos
Obrigatórios, Requisitos Específicos para Dados Externos e Risco de Base). Cada linha diz onde está e que teste o prova.
Os testes correm sem rede (BD em memória; `PostgresVolumeTests` só com `CADELABS_TESTE_PG`).

## Demonstrações obrigatórias

Todas em `Backend/tests/CadeLabs.Tests/DemonstracoesObrigatoriasTests.cs`, pela API.

| # | Demonstração | Endpoints | Teste |
|---|---|---|---|
| 1 | Registar cliente fictício e localização | `POST /agricultores`, `POST /fazendas` (GPS), `POST /parcelas` | `Demo1a4_…` |
| 2 | Simular cobertura, prémio e possível indemnização | `POST /cotacoes` → `premio` e `niveisIndemnizacao` (nível, limite % da normal, % do capital, AOA) | `Demo1a4_…` |
| 3 | Aceitar condições e simular pagamento do prémio | `POST /propostas`, `/{id}/aceitar`, `/{id}/pagamento`, `POST /pagamentos-premio/{id}/simular-confirmacao` | `Demo1a4_…` |
| 4 | Emitir e consultar a apólice digital | `POST /propostas/{id}/emitir`, `GET /apolices/{id}` (o cliente só vê as suas: 404 nas alheias) | `Demo1a4_…` |
| 5 | Receber ou simular dado climático externo | `POST /eventos/inamet/chuva` (também CHIRPS, ERA5, pacotes) | `Demo5_…` |
| 6 | Cenário sem activação e com activação | `POST /demo/fluxo/SemActivacao` (94 % da normal, sem nível) e `/Seca` (40 %, nível 2) | `Demo6a9_…` |
| 7 | Calcular automaticamente a indemnização | `POST /eventos/gerar` e geração automática ao fechar a janela (`WorkerEventosAutomaticos`, `POST /eventos/gerar-automatico`) | `Demo6a9_…`, `GeracaoAutomatica_Idempotente` |
| 8 | Simular pagamento e notificar o cliente | `POST /eventos/{id}/pagamento-simulado` e `/confirmar`; `GET /notificacoes` | `Demo6a9_…` |
| 9 | Evento, regra aplicada e evidência no painel | `GET /eventos/{id}/evidencia`, `GET /ecras/painel-gestor` (exposição, alertas, indicadores) | `Demo6a9_…` |
| 10 | Falha de dados ou evento duplicado | `POST /demo/fluxo/FalhaDeDados` (Suspenso, sem pagamento) e `/EventoDuplicado` (devolve o mesmo evento) | `Demo10_…`, `GeracaoConcorrente_UmSoEvento` |

## Capacidades obrigatórias

| Área | Capacidade | Onde |
|---|---|---|
| Simulação | cliente, localização, cultura, período, capital, indicador, limiar, prémio, indemnização por nível | `CotacaoResponse` (+ `NiveisIndemnizacao`) |
| Subscrição | registar, elegibilidade, aceitar, pagar (simulado), emitir, consultar | propostas e apólices |
| Monitorização | dados externos, indicador, comparação com os limites, evidências | INAMET, CHIRPS, ERA5, GGPEN; `GET /eventos/monitorizacao`; `EntradasJson` + `/evidencia` |
| Sinistro | geração automática, cálculo, sem duplicados, aprovar ou encaminhar, notificar | `EventoSinistroService.GerarAsync` (chave única + bloqueio por chave), `EventosAutomaticosService`, EmRevisao para o Operador |
| Pagamento | ordem simulada, estado, auditoria | `PagarEventoSinistro` (ordem e confirmação), `ConfirmarPagamentoPremio`; teste `Pagamentos_Auditados` |
| Gestão | apólices, exposição, eventos, indemnizações, alertas, indicadores | `GET /ecras/painel-gestor` (`Exposicao`, `Alertas` novos) e `GET /painel/indicadores` |

## Requisitos específicos para dados externos

| Requisito | Onde |
|---|---|
| Substituir a fonte principal sem reconstruir | atribuições de fonte por província (`docs/substituir-fonte.md`), adaptadores `IFonteClimaticaAdapter` |
| Guardar valor, data, localização, fonte e versão | `ObservacaoPrecipitacao` (+ `ValorBruto`, `UnidadeOriginal`, `LinhaOrigem`, `OrigemDados`), `VersaoConjuntoDados` |
| Regras para atraso, indisponibilidade, falta e conflito | `QualidadeDadosService` (Valida/Suspeita/Rejeitada, quarentena de conflitos), frescura em `GET /dados/estado`, consenso entre fontes |
| Não pagar sem qualidade mínima | fonte decisora Crítica → evento Suspenso; dados simulados ou só ERA5 → no máximo Preliminar |
| Evidência para reproduzir o cálculo | `GET /eventos/{id}/evidencia` e `GET /eventos/{id}/recalculo` |
| Termos de uso e custos de cada serviço | `docs/dados/FONTES-DADOS.md` |
| Não depender de uma só fonte | INAMET decisora + GGPEN confirmação + ERA5 contingência + CHIRPS sombra |

## Risco de base

Documento da proposta: `docs/RISCO_DE_BASE.md`. Medição: `python3 tools/risco_base.py` (testes em `tools/test_risco_base.py`).

| Pedido | Onde |
|---|---|
| Justificar o indicador e as fontes | `RISCO_DE_BASE.md` §1 |
| Testes históricos com cenários positivos e negativos | `RISCO_DE_BASE.md` §2; na API, `POST /backtest` (frequências por nível, perda empírica vs assumida) |
| Pagamento indevido e ausência de pagamento com perda | `RISCO_DE_BASE.md` §3; cenários `Seca` e `PrejuizoAnaliseManual` da demonstração |
| Medidas de redução | `RISCO_DE_BASE.md` §4: localização, fontes alternativas, 3 níveis |
| Linguagem simples para o cliente | `RISCO_DE_BASE.md` §5; na aplicação, `AvisoRiscoBase` e os limites em mm na cotação |
| Reclamações e excepções | `RISCO_DE_BASE.md` §6; `POST /casos`, prazos em `RegrasPaineis.DiasPrazoCaso` |

## A confirmar com a NOSSA

Parâmetros ainda Ilustrativos (`GET /parametros`): limites e percentagens dos níveis, carregamento, tolerâncias entre fontes,
`CALIBRACAO_PENTADA_SECA_MM`. Licença dos ficheiros "Hackthon_Precip-Data" (ficam Restritos, fora do repositório e da demonstração).
