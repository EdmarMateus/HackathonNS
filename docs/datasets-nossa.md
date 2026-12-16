# Dados entregues pela NOSSA

Só o que está verificado no código e nos testes. Tudo o que não foi verificado está marcado **[A CONFIRMAR]**.

## Formato (verificado)

- Um CSV por estação, numa pasta por província (ex.: `Huila/Mapunda.csv`, `Icolo-e-Bengo/Zango.csv`, `Cuanza-Sul/CaculoVS.csv`).
- Cabeçalho: `Station Name,Lat.,Lon.,Land Id.,Alt.,Date,Precipitation`.
  - É formato longo: uma linha por dia, com os metadados da estação repetidos em cada linha.
  - `Land Id.` é `AGO`.
- Datas em dois formatos: `AAAA-MM-DD` (Zango) e `DD/MM/AAAA` (Calulo).
- Alguns ficheiros terminam as linhas com uma vírgula (coluna vazia, ignorada).
- Há estações virtuais: o nome traz `(Virtual Station)`, como "Calulo (Virtual Station)".
- O preset de leitura é `nossa_estacao_csv_v1`:
  - Africa/Luanda, dia a começar às 00:00, mm, valor em falta = célula vazia, qualidade `Preliminar`;
  - fonte `NOSSA_ESTACOES` em papel **Sombra** (compara, não decide pagamentos).
- Os ficheiros recebidos ficam `Restrito` por omissão: não saem em exportações.

## Resultado com o pacote real (verificado)

- A aceitação `[FactDatasetsNossa]` (`NOSSA_DATASETS` a apontar para a pasta) correu localmente com os **13 ficheiros** e passou em 7 min 33 s.
- Depois de importados e validados, **Cuanza Sul, Huíla e Icolo e Bengo ficam `EstacaoParcial`**. O estado das outras províncias não foi registado nessa corrida.
- No repositório só há dois excertos para os testes automáticos: `Zango.csv`, com 70 dias desde 1991-01-01, e `CaculoVS.csv`, com 40 dias desde 01/01/1991.

## Perguntas à NOSSA

1. Unidade da precipitação (assumimos mm) e hora de início do dia de observação (assumimos 00:00 de Luanda). **[A CONFIRMAR]**
2. Códigos de falta: hoje só a célula vazia conta como falta. Há outros (`-99`, `9999`)? **[A CONFIRMAR]**
3. O que é uma "Virtual Station": interpolação, satélite ou outro método? Pode contar para a cobertura como estação? **[A CONFIRMAR]**
4. A data `DD/MM/AAAA` é sempre dia/mês? **[A CONFIRMAR]**
5. Licença e uso permitido dos dados (hoje `Restrito`). **[A CONFIRMAR]**
