# Questões pendentes e bloqueios

O PDF de requisitos foi recebido e lido. O workshop/regulamento originais continuam ausentes; não se afirma verificação independente das suas citações. A matriz inicial está em requirements-alignment.md; conformidade depende de implementação e testes, não apenas de documentação.

| ID | Responsável | Pergunta | Impacto / alternativa de demo |
|---|---|---|---|
| Q01 | Organização | Confirmar regulamento e autorização de código de 27–29 Novembro | Utilizador autorizou código faseado; autorização da organização não comprovada |
| Q02 | Negócio | Entregar workshop e regulamento originais (PDF de requisitos recebido) | Sem validação comercial; especificação proposta |
| Q03 | NOSSA | Culturas, regiões, fases, carência, vigência e elegibilidade? | Produto fictício identificado |
| Q04 | NOSSA | Tarifa, encargos, arredondamento e validade da cotação? | Cálculo demonstrativo determinístico aprovado pela equipa |
| Q05 | NOSSA | Janelas fixas/móveis, acumulação, franquias, limites por fase e capital? | Uma janela fixa, sem acumulação automática |
| Q06 | INAMET | Produto, unidade, dia meteorológico, cobertura e histórico disponíveis? | CSV sintético rotulado; sem alegar dados reais |
| Q07 | INAMET | API ou entrega CSV autorizada, licença, custos, latência, revisões/finalidade? | Não activar integração externa |
| Q08 | NOSSA + INAMET | Tolerância de atraso, qualidade, conflito e revisão após pagamento? | Bloquear liquidação e abrir excepção |
| Q09 | NOSSA | Fontes alternativas homologadas e critérios de substituição? | Sem substituição automática |
| Q10 | GGPEN | Produtos TECH-AGRO, células, resolução, CRS, acesso e licença? | Ponto declarado e sem índices complementares |
| Q11 | NOSSA | Quem pode aprovar, rejeitar, reabrir ou reconciliar? Dupla aprovação? | Sem aprovação automática não autorizada |
| Q12 | Negócio | Beneficiário distinto, identificação mínima e reclamações? | Customer beneficiário explicitamente associado, fluxo avançado adiado |
| Q13 | Equipa + responsável de dados | Retenção, consentimento, logs, exportações e alojamento? | Demo restrita com dados fictícios; sem política legal inventada |
| Q14 | Frontend | Mesmo domínio, campos, paginação, estados e tratamento de erros? | Validar contratos Markdown antes do primeiro bloco |
| Q15 | Organização + equipa | Ambiente, acesso PostGIS, SDK e versões suportadas? | Verificar stack antes de fixar dependências |

As alternativas são propostas para uma demo, não aprovações presumidas. O risco de base (perda real diferente do índice) deve ser explicado; não é resolvido pelo software. Dados em falta, contratos ausentes e regras de acumulação indefinidas são bloqueios financeiros, embora a restante preparação possa avançar.
