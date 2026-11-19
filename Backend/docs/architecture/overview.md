# Arquitectura geral

## Forma e dependências

Um monólito modular, uma base PostgreSQL e um processo de trabalho em segundo plano inicialmente alojado na mesma aplicação. Trabalhos ficam persistidos; reiniciar o processo não perde importações, avaliações ou efeitos pendentes. Sem microserviços, Redis ou mensageria obrigatória.

Estrutura futura, ainda não criada:

| Camada | Responsabilidade | Dependências permitidas |
|---|---|---|
| CadeLabs.Domain | Regras, valores, estados e invariantes | Nenhuma camada da solução; sem EF/HTTP |
| CadeLabs.Application | Casos de uso, autorização por recurso, transacções e portas necessárias | Domain |
| CadeLabs.Infrastructure | EF, PostGIS, ficheiros, adaptadores, relógio e outbox | Application, Domain |
| CadeLabs.Api | HTTP, autenticação, validação de fronteira e composição | Application; Infrastructure apenas no arranque |
| UnitTests / IntegrationTests | Domínio e comportamento com PostgreSQL real | Camadas sob teste |

Manter organização interna por módulo. As quatro camadas não implicam onze projectos por módulo. Uma unidade de trabalho partilhada permite transacção entre indemnização, reserva de capital, ordem de pagamento, auditoria e outbox. Módulos chamam casos de uso explícitos; não alteram tabelas de outro módulo arbitrariamente.

```mermaid
flowchart LR
    Client[Cliente / gestão] --> Api[API e autorização]
    Api --> UseCases[Casos de uso]
    UseCases --> Domain[Domínio determinístico]
    UseCases --> Db[(PostgreSQL / PostGIS)]
    Worker[Worker persistente] --> Db
    Worker --> Adapters[CSV / simulador / notificações]
```

## Consistência e efeitos

A avaliação fixa inputs, versões, relógio de referência, fonte seleccionada, observações e algoritmo. Produz resultado activado, sem activação ou bloqueado. Só o primeiro, com critérios satisfeitos e autorização de aprovação, pode originar entitlement e reserva.

Na transacção de aprovação: bloquear saldo da apólice, verificar capital, deduplicar ocorrência, reservar valor, criar ordem, auditoria e outbox. Não manter transacção aberta durante IO externo. Worker reclama outbox por lease com tentativas limitadas; entrega pode repetir e o consumidor deve deduplicar. Pagamentos em estado desconhecido exigem reconciliação antes de nova ordem.

## Segurança e operação propostas

Autenticação com componentes mantidos ASP.NET Core Identity; cookies seguros no mesmo domínio, protecção CSRF para mutações e CORS restrito se houver origens diferentes. Não inventar criptografia ou armazenar tokens/passwords em logs. Client acede só a recursos próprios; Manager gere configuração e relatórios; Operator resolve excepções, sem modificar contrato. Não existe auto-cadastro privilegiado.

Secrets fora do Git; configuração por ambiente; logs estruturados com correlation ID, sem dados pessoais desnecessários. Erros públicos estáveis e detalhes internos redigidos. Health de processo separado de readiness da base. Fontes climáticas indisponíveis não derrubam liveness. Backups, retenção, limites de ficheiros, utilizadores e tentativas precisam de valores acordados antes da exposição pública.
