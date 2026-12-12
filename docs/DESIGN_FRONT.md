# Direcção de design do front

**Para quem.** Agricultores com pouca literacia digital, num telemóvel, muitas vezes com sol no ecrã e rede fraca. E também a NOSSA e o júri, que têm de perceber cada decisão sem ler código.

**Ideia central: o pluviómetro.** Tudo gira à volta de um pluviómetro em SVG. Mostra quanto choveu (água), quando começa a pagar (linha do gatilho) e quando paga o máximo (linha tracejada da saída). As zonas são três: "chuva suficiente", "pouca chuva" e "seca grave". Quando a decisão está suspensa por falta de dados, o vidro fica tracejado e diz "sem dados". Nunca mostra zero. Todos os números do pluviómetro estão também em texto ao lado (`figcaption`/`dl`).

**Cores (tokens em `src/estilos/tokens.css`).**

| Token | Cor | Uso |
|---|---|---|
| papel | #F3F6F2 | fundo |
| tinta | #14231B | texto |
| chuva | #0E6A86 | acção principal, água |
| milho | #E0A526 | aviso; texto em tinta por cima |
| folha | #2E7D4F | concluído, pago |
| laterite | #B4432B | erro, suspenso, seca |
| linhas | #C9D3CB | divisórias |

A cor nunca é o único sinal: cada estado tem texto e ícone.

**Tipografia.** Títulos em Bricolage Grotesque e corpo em Atkinson Hyperlegible, uma letra desenhada para baixa visão. As duas vêm por @fontsource e funcionam sem rede externa. Os números são tabulares e as linhas têm menos de 70 caracteres. Não há maiúsculas decorativas, setas em botões, numeração decorativa nem grelhas de cartões iguais.

**Texto.** Frases curtas e verbos concretos: "Quanto choveu", "Quando começa a pagar", "Quanto vai receber". Os milímetros vêm sempre com a equivalência: "1 mm = 1 litro por metro quadrado", "90 mm ≈ 9 baldes de 10 litros por m²". Os formatos são "27 686,40 AOA" e dd/mm/aaaa, com `lang="pt-AO"`.

**Regras de produto que o desenho garante.**
- Calculado, autorizado e pago são três estados visíveis e separados.
- A faixa "PAGAMENTO SIMULADO" aparece sempre que há dinheiro.
- Uma previsão não é uma indemnização: diz "estimativa, não é decisão".
- O risco de base vem explicado antes de contratar.
- Cada número de chuva mostra a fonte, o período e a última leitura.
- O contexto está sempre à vista: fazenda, campanha e apólice nº.
- Cada ecrã tem uma tarefa principal.
- Os erros dizem o que aconteceu, o que ficou guardado e como continuar.

**Movimento.** Há uma única coreografia de entrada: o pluviómetro enche-se na primeira visita. O resto é reactivo: o nível muda quando chega chuva e os avisos aparecem com toast. Com `prefers-reduced-motion`, tudo fica estático.

**Acessibilidade (WCAG 2.2 AA).**
- Alvos de toque com pelo menos 44 px.
- Foco visível e ligação "Saltar para o conteúdo".
- Avisos e feeds anunciados com `aria-live`.
- Gráficos com tabela equivalente.
- Confirmação só para acções com efeito real: pagar, publicar, autorizar.

**Disposição.** Telemóvel primeiro, com navegação em baixo. A partir de 1024 px: menu lateral, coluna principal e painel de contexto. Verificado a 375, 768 e 1280 px.
