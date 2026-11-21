# Organização do frontend

## Onde colocar cada coisa

- `App.tsx`: liga o estado da demonstração às telas. Não deve conter o desenho completo das telas.
- `screens/agricultor`: telas que o agricultor usa no protótipo actual.
- `screens/operador`: futuras telas para qualidade de dados, exceções e liquidação.
- `screens/gestor`: futuras telas para carteira, risco, produtos e relatórios.
- `components/layout`: estruturas repetidas, como cabeçalho e barra de estado.
- `components/ui`: peças pequenas reutilizáveis, como campos e escala de chuva.
- `components/domain`: peças com significado do seguro, como estação, cotação e prova de cálculo.
- `features/auth`: futuro login, criação e recuperação de conta.
- `features/audit`: futuro trilho de auditoria das operações.
- `types` e `data`: tipos e configurações partilhados, sem JSX de tela.
- `styles`: estilos separados por responsabilidade. `index.css` apenas junta os
  ficheiros; `tokens.css` guarda as cores; `layout.css` trata da estrutura da
  app; `components.css` dos blocos reutilizáveis; `screens.css` dos ajustes das
  telas; e `home.css` dos detalhes exclusivos da página inicial.

## Regra simples

Se uma peça aparece em mais de uma tela, deve ser um componente. Se representa uma tela inteira, deve ficar dentro do perfil do utilizador correspondente. O `App.tsx` apenas coordena navegação e estado da demonstração.

Esta estrutura segue a separação de perfis e módulos indicada no PDF de requisitos do Seguro Paramétrico Agrícola.
