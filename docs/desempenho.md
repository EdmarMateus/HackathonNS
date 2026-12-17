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

## Importação por ficheiro (F4, 2026-12-17)

A meta dos 200 mil em 20 s foi **cancelada**: a NOSSA envia um ficheiro de cada vez. O teste do volume (`Importar200MilLinhas`) saiu e entrou `PostgresImportacaoFicheiroTests`, numa base própria para não partilhar a fila nem os dados do volume.

**Método:**
- Um ficheiro de 12 700 linhas (cerca de 35 anos de dias, 188 KB), gerado em memória a partir de uma semente.
- `POST /ficheiros-dados` (prévia) → `POST /lotes/{id}/aceitar` → avaliação de qualidade do local (o mesmo service que o trabalho `AvaliarQualidade` corre).
- Tempos com `Stopwatch` no cliente HTTP do teste, depois de um envio de aquecimento.
- As etapas internas foram medidas com marcas temporárias, já retiradas.
- Postgres 16 em docker, 4 núcleos, 7,5 GB, carga 6–8 e swap em uso. Os números variam ±30 % entre corridas.

| Passo (12 700 linhas) | Antes | Depois |
|---|---|---|
| Prévia | 18,8–21,7 s | **1,6–2,0 s** (meta 3 s: cumprida) |
| Aceitação | 21,6–24,6 s | 3,8–5,1 s |
| Qualidade (`AvaliarQualidade` do local) | 1,5–8,5 s | **0,65–0,77 s** |
| Prévia + aceitação + qualidade | 41,9–47,8 s | 6,3–7,5 s (meta 5 s: **PARCIAL**) |

**O que mudou:**
1. **Contrato `observacao_v1`.** A avaliação JSON Schema custava ~0,7–1,6 ms por documento (9 a 20 s por ficheiro, duas vezes: na prévia e na aceitação).
   - Agora corre primeiro `ValidacaoRapidaObservacaoV1`, uma verificação conservadora: só diz "válido" quando o esquema também o diria. Na dúvida, avalia o esquema (sim/não); a lista de erros só se calcula para os inválidos.
   - `ValidacaoRapidaObservacaoTests` compara os dois em 4 000 documentos gerados e falha se o esquema mudar de propriedades.
   - A construção e a conversão dos documentos correm em paralelo, pela ordem original.
2. **Gravação das observações.** `IObservacaoPrecipitacaoRepository.AddRangeAsync` usa COPY binário no Postgres, na mesma transacção, em vez de 12 700 inserts do EF. Passou de 8,9 s para 1,9 s.
3. **Qualidade.**
   - As observações lêem-se sem o EF as acompanhar. Cada SaveChanges percorria as 12 700 entidades várias vezes: 4,5 s sem nada para gravar.
   - As alteradas gravam-se de uma vez: COPY para uma tabela temporária e um só `UPDATE … FROM`.
4. Nenhum índice novo e nenhum retirado: as migrações continuam aditivas.

**Porque o total não chega aos 5 s nesta máquina:** medido no psql, inserir as 12 700 linhas leva 2,8 s, e 0,54 s com os gatilhos das FKs desligados (só como diagnóstico, numa transacção desfeita). As verificações de chave estrangeira por linha (fonte, versão, local, lote) custam cerca de 2,3 s. Tirá-las não é aditivo e enfraquecia a integridade: fica como está. O teste `…PreviaAceitacaoEQualidadeEmMenosDe5s` está com `Skip` e aponta para aqui; numa máquina sem carga pode passar, e corre-se tirando o `Skip`.

**Testes que antes ficavam ignorados:** com `CADELABS_TESTE_PG`, os 5 de `PostgresVolumeTests` e o novo da prévia passam. Fica 1 ignorado: o total de 5 s.
