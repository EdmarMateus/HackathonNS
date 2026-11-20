# CADE Labs — preparação do backend

Estado: B01 em `awaiting_human_validation`. Preparação iniciada em 19 de Novembro de 2026. O utilizador autorizou depois implementação faseada, retirando a restrição de datas; isso não comprova autorização da organização. Consultar o estado actual de B01 em [estado por fase](implementation/phase-status.md). Âmbito exclusivo: `Backend/`. Não foi feito commit.

## Inspecção e fontes

O repositório tinha apenas `README.md`, sem código, projectos, configuração, testes ou alterações Git pendentes. Os directórios de ambiente `.agents`, `.aws` e `.codex` não são componentes do produto e não foram alterados. Posteriormente foi fornecido e lido integralmente `Requisitos_Seguro_Parametrico_Agricola (1).pdf`, versão 1.0 de 17/11/2026, 29 páginas e RF01–RF56. O workshop e o regulamento originais continuam ausentes. Ver [alinhamento e rastreabilidade](implementation/requirements-alignment.md).

Fonte desta preparação: pedido CADE Labs anexado pelo utilizador. O plano AntiSpiral anterior refere-se a outro produto; a presente entrega segue o âmbito CADE Labs mais recente. Datas oficiais de 27–29 de Novembro e restrição de código são tratadas como instruções do pedido, sem alegar verificação do regulamento. Não foram consultados fornecedores, executadas APIs ou confirmados contratos externos. A fundação já fixa versões NuGet e possui lockfiles; parâmetros de negócio e integrações climáticas continuam propostas.

## Navegação

- [Arquitectura](architecture/arquitectura.md), [módulos](architecture/modules.md), [decisões](architecture/decisions.md).
- [Modelo de dados](architecture/modelo-dados.md) e [ER](database/erd.md).
- [Contratos REST](api/contratos.md).
- [Regras](business-rules/simulacao-subscricao-premio.md).
- [Inventário de fontes](integrations/inventario-fontes.md), [comparação de fontes](integrations/comparacao-fontes.md) e [continuidade](integrations/continuidade.md).
- [Glossário](GLOSSARIO.md), [resultados de testes](testing/resultados-testes.md) e [roteiro de demonstração](demo/roteiro-demo.md).
- [Testes](testing/test-plan.md).
- [Backlog](implementation/backlog.md) e [questões abertas](implementation/open-questions.md).

## Resultado pretendido

Monólito modular ASP.NET Core 8, PostgreSQL/PostGIS e EF Core. Percurso demonstrável: cliente → parcela → cotação → proposta → prémio simulado → apólice → importação diária → avaliação P30 → decisão com evidências → indemnização e pagamento simulados ou excepção.

Todos os números do produto de exemplo são fictícios. Ausência de dados bloqueia a decisão; nunca significa zero. Importação CSV é a primeira opção demonstrável, sem pressupor APIs autorizadas. SMS, pagamentos reais, SPI, NDVI e integrações automáticas ficam fora do percurso inicial.

## Validação desta entrega

Rever fronteiras dos módulos, estados, modelo, contratos e questões pendentes com negócio e equipa frontend. A preparação documental evoluiu para B01: os comandos de execução, build, testes e migração estão em [Backend/README.md](../README.md). A aprovação documental não equivale a autorização da organização para antecipar código. Os resultados efectivamente medidos constam do estado por fase.

## Verificações documentais realizadas

Verificação local com Python 3: 13 ficheiros Markdown não vazios, links relativos existentes e blocos de código equilibrados. `git status --short` mostrou apenas `?? Backend/`; README inicial preservado. Diagramas Mermaid não foram renderizados e contratos não foram validados por ferramenta OpenAPI, pois são especificações Markdown. Esse era o resultado da preparação inicial; B01 acrescentou build, testes HTTP e migrações verificadas. Integrações climáticas/financeiras externas continuam sem execução.
