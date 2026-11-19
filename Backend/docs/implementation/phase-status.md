# Estado por fase

| Fase | Estado | Evidência | Validação humana | Commit |
|---|---|---|---|---|
| Preparação | awaiting_human_validation | Arquitectura, modelo, API, testes, backlog; PDF recebido e matriz RF01–RF56 | pending | — |
| B01 — fundação | awaiting_human_validation | Solução .NET 8, EF/PostGIS, migration, health/readiness, Swagger e testes | pending | — |
| B02–B03 — identidade e agricultura | not_started | Dependem de B01 validada | pending | — |
| B04–B05 — produto até emissão | not_started | Inclui revisão de contratos, aprovação segregada e PDF | pending | — |
| B06–B07 — dados e indicadores | not_started | Inclui fonte externa verificável e comparação | pending | — |
| B08–B09 — direitos e pagamentos | not_started | Inclui liquidação automática limpa e excepções segregadas | pending | — |
| B10–B11 — gestão e entrega | not_started | Inclui exportação, risco de base e 12 entregáveis | pending | — |

## Evidências B01

- SDK local 8.0.424; restore NuGet concluído e lockfiles gerados; ferramenta EF 8.0.22 restaurada.
- Build após alinhamento EF: zero erros e zero warnings.
- xUnit HTTP: 2 passaram, 0 falharam. Cobrem base indisponível/liveness, correlação, redacção de credenciais, OpenAPI em Development e Swagger ausente em Production.
- PostgreSQL/PostGIS real iniciado em Compose; migração inicial aplicada à base nova e repetida sem erro.
- API local na porta 5081: health 200, ready 200, OpenAPI 200.
- Base parada: health 200, ready 503 com correlation ID correspondente. Após reinício, o primeiro probe encontrou uma ligação interrompida e devolveu 503; o seguinte recuperou para 200 sem reiniciar a API.
- `docker compose config --quiet` passou. Build completo e publish das imagens passaram; serviço migrate terminou com exit 0, API iniciou após a migração.
- API em Docker na porta 5080: health 200, ready 200 e OpenAPI 200. Base healthy. API local temporária 5081 parada; Compose deixado activo para validação humana.
- Restore com `--locked-mode` passou. Formatação `dotnet format whitespace --verify-no-changes --no-restore` passou. Links locais, blocos Markdown e matriz com exactamente 56 RF verificados.
- Nenhum ficheiro fora de Backend foi alterado. `.env` e binários são ignorados pelo Git.

## Limites

Sem autenticação ou tabelas de negócio; nenhum RF de negócio marcado concluído. A documentação anterior continua proposta e deve ser revista por bloco segundo requirements-alignment.md. A autorização do utilizador para código não comprova autorização da organização. Nada foi publicado ou enviado para remoto. Não há commit.
