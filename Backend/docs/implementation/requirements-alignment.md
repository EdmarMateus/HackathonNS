# Alinhamento com requisitos do team leader

Fonte recebida: `Requisitos_Seguro_Parametrico_Agricola (1).pdf`, 17/11/2026, v1.0, 29 páginas. Lido através de extracção textual local; não copiado para o repositório. Citações externas do PDF não foram verificadas independentemente. O documento é contexto de requisitos, não autorização para contactos, integrações ou pagamentos reais.

A matriz é um plano de cobertura, não uma declaração de implementação. Todos os RF estão `not_started`; B01 prepara apenas infraestrutura. Os critérios originais, pp. 9–22, devem ser verificados antes de aceitar cada bloco.

| RF | Capacidade / principal evidência futura | Bloco proposto |
|---|---|---|
| RF01 | Sessões e recuperação | B02 |
| RF02 | Perfis, equipa e titular | B02 |
| RF03 | Agricultor e beneficiário | B03 |
| RF04 | Privacidade | piloto |
| RF05 | Parcela e área | B03 |
| RF06 | Culturas/campanhas versionadas | B03/B04 |
| RF07 | Fases e plantio | B04 |
| RF08 | Atribuição meteorológica | B04/B06 |
| RF09 | Configuração de cobertura | B04 |
| RF10 | Aprovação segregada do produto | B04 |
| RF11 | Elegibilidade e antifraude | B05 |
| RF12 | Capacidade da carteira | piloto |
| RF13 | Testes históricos | B07/B11 |
| RF14 | Prémio explicável | B04/B05 |
| RF15 | Simulação e risco de base | B05 |
| RF16 | Aceitação | B05 |
| RF17 | Prémio simulado | B05 |
| RF18 | Emissão e PDF | B05 |
| RF19 | Consulta e documento | B05 |
| RF20 | Endossos/cancelamento | piloto |
| RF21 | Catálogo de fontes | B06 |
| RF22 | Importação INAMET autorizada | B06 |
| RF23 | Complementar verificável | B06 |
| RF24 | Origem e transformação | B06/B07 |
| RF25 | Qualidade | B06/B07 |
| RF26 | Viés/MAE/RMSE e activação | B07 |
| RF27 | Contingência contratual | B07/B08 |
| RF28 | Revisões climáticas | piloto |
| RF29 | Acumulados P10/P30 | B07 |
| RF30 | Indicadores complementares | piloto |
| RF31 | Agendamento de fecho | B07/B08 |
| RF32 | Progresso e alertas | B10 |
| RF33 | Evento automático | B08 |
| RF34 | Pesos/sublimites e saldo incremental | B08 |
| RF35 | Deduplicação | B08/B09 |
| RF36 | Dossier reproduzível | B08/B10 |
| RF37 | Excepções e dupla aprovação | B08 |
| RF38 | Liquidação automática limpa | B08/B09 |
| RF39 | Pagamento simulado | B09 |
| RF40 | Reconciliação | B09 mínimo / piloto |
| RF41 | Notificações | B09 |
| RF42 | Reclamações | piloto |
| RF43 | Adesão assistida | piloto |
| RF44 | Preferências de canais | piloto |
| RF45 | Carteira/exposição | B10 |
| RF46 | Operação/qualidade | B10 |
| RF47 | Auditoria | B01 fundação / B02–B10 |
| RF48 | Exportações CSV/PDF | B10 |
| RF49 | Risco de base | B11 |
| RF50 | Demonstração repetível | B11 |
| RF51 | Adaptadores/configuração | B01 fundação / B06/B09 |
| RF52 | 12 entregáveis | B11 |
| RF53 | Conformidade comercial | piloto |
| RF54 | Retenção e acesso | piloto |
| RF55 | Recuperação | piloto |
| RF56 | Carga/expansão | piloto |

## Correcções obrigatórias do plano anterior

- RF23/26 são MVP: pelo menos uma fonte complementar de origem verificável, alinhamento espacial/temporal, viés, MAE, RMSE, matriz de activação e declaração de linhagem comum. B12 não adia essa exigência; apenas integrações automáticas adicionais. CSV verificável é aceitável. Sem amostra autorizada, marcar bloqueio, não substituir por sintéticos como prova externa.
- B05 inclui PDF de apólice e consulta autorizada; B10 inclui CSV/PDF de gestão, conforme RF18/19/48.
- B04 inclui recuperação de acesso de teste em B02, aprovação segregada em RF10, calendário/plantio e atribuição meteorológica. Detalhes dos contratos e entidades serão revistos nas respectivas fases.
- B08 inclui direitos incrementais, maior severidade em janelas sobrepostas, pesos e sublimites. UNIQUE(event_id) de entitlement e UNIQUE(entitlement_id) de ordem precisam de revisão: separar obrigação acumulada das parcelas incrementais com deduplicação própria; não bloquear aumento legítimo de severidade nem criar pagamento duplicado.
- RF38 requer casos válidos liquidados automaticamente; o endpoint de aprovação manual proposto é apenas para excepções autorizadas e não substitui esse fluxo.
- RF02/45 prevêem âmbito de equipa. Antes de suportar várias equipas, definir Team e membership e testes de isolamento; a demo de equipa única não comprova isolamento multi-equipa.
- RF13/49: pipeline histórico e dois exemplos de risco de base. Sem perdas observadas, declarar risco de base não quantificado; fixtures sintéticas não constituem calibração actuarial.
- RF50/52 incluem amostra externa verificável, custos/licenças, continuidade e pacote de 12 entregáveis; vídeos e frontend pertencem aos responsáveis desses âmbitos.

## Sequência faseada

B01 → validar → B02/B03 em entregas próprias → validar → B04/B05 → validar → B06/B07 → validar → B08/B09 → validar → B10/B11 → validar. Não iniciar bloco seguinte sem aprovação explícita. Não fazer commit sem pedido. RF de piloto permanecem no backlog posterior, não são removidos.
