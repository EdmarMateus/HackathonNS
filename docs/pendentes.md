# Pendentes

- P1e, medições no Postgres 16 local (docker; 4 threads, 7 GB RAM), 200 mil linhas diárias (33,5 MB):
  - importação 32–37 s (orçamento 20 s, por cumprir; leitura+COPY ~10 s, INSERT ~23 s);
  - reimportação idempotente 9,8 s;
  - pêntadas 15–19 s e climatologia ~2 s;
  - janela de 30 dias por HTTP: mediana 15,8 ms e p95 42 ms (orçamento 100 ms, cumprido);
  - mapa com 16 estações: mediana 21,8 ms sem cache e 1,7 ms com cache.
  - TODO(P1e): testes ignorados `Importar200MilLinhas_EmMenosDe20Segundos` e `WorkerParadoAMeioDaImportacao_RetomaNoArranqueSeguinte_SemDuplicar`. A retoma passa o tempo limite de 30 s na verificação de conflitos (o join escolhe juntar só por VersaoId); a correcção candidata é `CROSS JOIN LATERAL … LIMIT 1` no índice único.
