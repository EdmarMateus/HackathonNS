# Registo de decisões propostas

Todas as decisões aguardam validação humana e confronto com os documentos ausentes.

| ID | Decisão | Motivo / custo / revisão |
|---|---|---|
| ADR-01 | Monólito modular e PostgreSQL único | Prazo curto e transacções locais; requer disciplina de módulos |
| ADR-02 | ASP.NET Core 8 / EF Core conforme pedido | Não escolher versões de pacotes sem verificar suporte e compatibilidade antes do código |
| ADR-03 | PostGIS, ponto geography SRID 4326 | Dados terrestres WGS84; polígonos e cálculo de área adiados; área declarada não é área calculada |
| ADR-04 | CSV diário primeiro, adaptadores por fonte | Não existe contrato de API confirmado; reduz dependência na demo |
| ADR-05 | Snapshots e versões imutáveis | Permite reproduzir contratos e decisões; exige armazenar proveniência e rever retenção |
| ADR-06 | Dinheiro decimal AOA e chuva decimal mm | Evitar ponto flutuante e arredondamentos implícitos; política de arredondamento por aprovar |
| ADR-07 | Outbox e leases PostgreSQL | Evitar efeitos perdidos; entrega pelo menos uma vez, não promessa de exactly-once |
| ADR-08 | Pagamento exclusivamente simulado | Sem rede financeira ou transferências reais; timeout implica unknown |
| ADR-09 | Identidade mantida e autorização por recurso | Evitar implementação caseira; roles não substituem ownership |
| ADR-10 | Sem compensação automática de chuva ausente | Bloqueio é explicável; qualquer substituição exige contrato homologado |
| ADR-11 | Reavaliação cria nova versão, não apaga decisão | Correcções de dados não autorizam segundo pagamento nem reversão automática |

Não se infere uma tarifa, licença de dados ou autorização regulatória a partir desta arquitectura. Não há homologação científica/actuarial efectuada.

## Verificação técnica B01

A distinção entre liveness e readiness segue a [documentação Microsoft](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/health-checks?view=aspnetcore-8.0). O provider Npgsql pertence à [família EF Core 8](https://www.npgsql.org/efcore/release-notes/8.0.html); o plugin espacial segue a [configuração NetTopologySuite](https://www.npgsql.org/efcore/mapping/nts.html). As versões efectivas estão nos csproj/lockfiles; restore, build e teste com PostgreSQL/PostGIS foram executados. Compatibilidade verificada nesta fundação não equivale a validação do motor de seguros.
