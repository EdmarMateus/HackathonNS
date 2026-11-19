# Backlog e execução proposta

Estado global: `awaiting_human_validation`; B01 em `awaiting_human_validation`; restantes itens `not_started`. Nenhum commit autorizado nesta fase. O utilizador autorizou iniciar código por fases, retirando a restrição de datas; não se afirma autorização da organização. Cada bloco termina em demonstração e validação humana antes de commit.

| ID | Prioridade / bloco | Dependências | Entrega e aceitação |
|---|---|---|---|
| B01 | P0 / H1 | autorização do utilizador, ambiente | Criar solução, PostgreSQL/PostGIS, migração, Compose, health/ready; arranque vazio reproduzível |
| B02 | P0 / H1 | B01 | Identity e autorização por recurso; Client não se promove; acesso cruzado negado |
| B03 | P0 / H1 | B02 | Customer, parcela, cultura/campanha; coordenadas e ownership válidos |
| B04 | P0 / H1 | B01, Q03–05 | Produto fictício versionado, fonte e tarifa explícitas; intervalos validados |
| B05 | P0 / H1 | B03–04 | Cotação → aceitação → prémio simulado → emissão única e snapshot imutável |
| B06 | P0 / H2 | B01, Q06–10 | Importação CSV, hash, qualidade e versões; faltas não viram zero |
| B07 | P0 / H2 | B04–06 | P30 e P10, selecção diária, evidência e resultados determinísticos |
| B08 | P0 / H2 | B07, Q05/Q11 | Evento, excepção e entitlement; dedup e reserva concorrente preservam capital |
| B09 | P0 / H2 | B08 | Outbox, pagamentos simulados, reconciliação e caixa interna; retry não duplica |
| B10 | P0 / H3 | B05–09 | Portfolio mínimo, auditoria e evidências autorizadas; três cenários repetíveis |
| B11 | P0 / H3 | B10 | Integração/E2E, reinício, falhas e demonstração; documentar resultados reais |
| B12 | P1 / após percurso | Contratos externos | Adaptador real autorizado e dados geoespaciais adicionais |
| B13 | P2 | Validação de negócio | SMS/email, polígonos, SPI/NDVI, reclamações avançadas e relatórios extensos |

## Primeiro bloco oficial: plano concreto

1. Confirmar autorização, referências e questões que bloqueiam produto/dados; aprovar variante fictícia se não houver condições oficiais.
2. Verificar SDK .NET 8, pacotes compatíveis EF/Npgsql/PostGIS, Docker e PostgreSQL; fixar versões e dependências, sem alegar checks antecipados.
3. Criar apenas fundação B01, migração mínima e smoke tests de liveness/readiness e base vazia.
4. Executar B02/B03 com testes de titularidade; combinar contratos com frontend.
5. Entregar o primeiro percurso B04/B05: cotação explicável e emissão única após prémio simulado; repetir pedido e conferir snapshot.
6. Registar comandos, resultados e limitações dentro de Backend; aguardar validação antes de commit.

H1, H2 e H3 são blocos de sequência, não promessa de duração. Reservar o último bloco para estabilização; cortar integrações ao vivo e acabamento antes de cortar evidências, idempotência ou qualidade. Se B08/B09 não forem seguros, demonstrar decisão bloqueada em vez de simular liquidação como concluída.
