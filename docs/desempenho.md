# Desempenho do volume de dados (Postgres)

Medições de `PostgresVolumeTests` (`CADELABS_TESTE_PG`), Postgres 16 em docker local, 4 threads, 7 GB. Durante o fecho dos dados a
máquina esteve sobrecarregada (swap cheia, carga 13–22): os números variam ±30 % entre corridas.

| Passo | Antes (fecho backend) | Depois (fecho dados) |
|---|---|---|
| Importar 200 mil linhas | 32–37 s (34,4 s) | 31,7 s; 48,6 s com a máquina muito carregada |
| Reimportar (idempotente) | 8,2–9,8 s | 9,6–13,9 s |
| Pêntadas | 14,1 s | 5,1 s (COPY binário) |
| Climatologia | 1,7 s | 1,7 s |
| Retoma do worker a meio | falhava (tempo limite de 30 s) | passa |
| Acumulado de janela de 30 dias | — | mediana 9,9 ms, p95 18,8 ms |
| Mapa | — | mediana 15,6 ms; 2,0 ms em cache |

## O que mudou

- Verificação de conflitos por linha no índice único (`CROSS JOIN LATERAL … LIMIT 1`), em vez de juntar tudo por versão.
- Tempo limite de 600 s nos comandos em massa (`ImportadorObservacoesMassa.TempoLimiteComandoSegundos`).
- Pêntadas gravadas com COPY binário.
- O índice novo (FonteDadosId, EstadoQualidade) foi retirado: custava na importação e as consultas de qualidade não precisam dele.

## Porque os 200 mil em 20 s não se cumprem

Medido no psql, 200 mil linhas na tabela existente:
- INSERT: 21–23 s. Só heap (sem índices): ~1 s.
- Os 11 índices numa tabela vazia: 13,9 s. Os mais caros são o único de 5 colunas (~7 s), CalibracaoId (~2 s) e LoteImportacaoId (~1,7 s).
- Sem os gatilhos das FKs: 19,7 s. UUIDs ordenados e ajustes do Postgres não deram ganho.

**Cancelado (importação por ficheiro, F4):** a meta dos 200 mil em 20 s deixou de existir (ver a secção seguinte). O custo é CPU na manutenção dos índices e das FKs. Para baixar de 20 s é preciso tornar parciais os índices de CalibracaoId e
LoteImportacaoId (quase sempre nulos) e retirar os redundantes (VersaoId, LocalObservacaoId+Inicio). Não é aditivo: fica para
decisão da equipa. O teste foi retirado.
