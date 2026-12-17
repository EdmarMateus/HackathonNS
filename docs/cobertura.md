# Cobertura de dados por província

Mostra que províncias têm dados de chuva e impede a venda onde não há cobertura suficiente. Só nível província (21, Lei 14/24). Ficam para o TODO(P1g): municípios, `RecursoDados`, lacunas e o painel de recursos.

## Regra dos estados (calculada, nunca escrita à mão)

| Estado | Quando | `corToken` |
|---|---|---|
| SemDados | nem estação que conte nem célula de grelha | `sem_dados` |
| SoGrelha | só células da grelha CHIRPS (simuladas ou reais): resultado Preliminar | `so_grelha` |
| EstacaoParcial | pelo menos uma estação **Validada** declarada na província, com série ≥ `COBERTURA_SERIE_ANOS_MIN` anos e completude ≥ `COBERTURA_COMPLETUDE_MIN_PCT` % | `parcial` |
| Calibrada | EstacaoParcial e, na região da província, uma fonte com calibração **e** margem de erro Homologadas (hoje nenhuma, TODO(P11b)) | `calibrada` |

- A série de uma estação é a sua chuva diária (todas as fontes e versões). Anos = do primeiro ao último dia ÷ 365,25. Completude = dias distintos com valor (sem `Suspeito` nem `EmFalta`) ÷ dias desse período.
- A estação liga-se à província **declarada** nos dados. Se a zona tiver polígono, confirma-se que o ponto cai dentro; se não cair, só aparece um aviso no detalhe da zona e o estado não muda.
- Estação Suspensa, ou com mais de `COBERTURA_SUSPEITOS_MAX_PCT` % de observações `Suspeito`: junta um alerta de qualidade ao estado (não o muda).
- Venda: a proposta exige o estado ≥ `COBERTURA_MINIMA_PRODUTO` (3 = EstacaoParcial por omissão, para a demonstração). Com mínimo ≥ EstacaoParcial, exige também uma estação que conte a ≤ `COBERTURA_RAIO_ESTACAO_KM` km da lavra. Códigos: `ZONA_SEM_COBERTURA`, `ZONA_SO_GRELHA`, `ESTACAO_FORA_DO_RAIO`.
- Desde o fecho (T6):
  - a proposta recusada responde **422**;
  - a cotação responde 200 com `elegivel: false` e o código em `motivosRecusa`;
  - `COBERTURA_ACEITA_SO_GRELHA` = 1 deixa vender também em `SoGrelha`;
  - `GET /cobertura/zonas/{codigo}` traz `recursosEmFalta[]` (o dado que falta, o endpoint que o carrega e o estado que desbloqueia);
  - os avisos `ZONA_LIMITE_ANTERIOR_2024` (Luanda, Moxico) e `ZONA_LIMITROFE` (zona sem polígono próprio) não bloqueiam;
  - os endpoints `/cobertura/*` passaram a ser só para o Gestor e o Operador.
- Todos os mínimos são `ParametroActuarial` Provisórios, com a justificação "por confirmar com a NOSSA". Se faltar algum: `PARAMETRO_EM_FALTA` (nunca há valor por omissão).

## Limites provinciais: atribuição

> Limites: geoBoundaries gbOpen AGO ADM1 (simplificado), CC BY 4.0, wmgeolab/geoBoundaries. Atribuição obrigatória.

`FonteLimites` = "geoBoundaries gbOpen ADM1, CC BY 4.0", `Licenca` = "CC BY 4.0". O mapa devolve esta atribuição no campo `atribuicao`. O texto foi copiado do campo `atribuicao` de `Backend/dados/angola-provincias.geojson`, porque o `Backend/dados/FONTES.md` não existe no repositório.

## Limitações dos 18 polígonos

O ficheiro tem 18 polígonos, anteriores à Lei 14/24.
- **Luanda** e **Moxico** recebem o seu polígono com `limiteAnterior2024 = true`: o de Luanda ainda inclui Icolo e Bengo e o de Moxico inclui Moxico Leste. Um ponto "dentro" pode ser, de facto, da província nova.
- **Cuando**, **Cubango**, **Icolo e Bengo** e **Moxico Leste** ficam **sem geometria**: nunca se partilha o polígono de outra província (o "Cuando Cubango" aplica-se às duas e é ignorado). O mapa mostra só o ponto do centroide e a província das estações não se confirma pelo ponto.
- Os centroides são as capitais provinciais do catálogo (`CatalogoProvincias`), que é um ponto de referência e não o centro geométrico. Não faltou nenhuma capital, por isso nenhum ficou "aproximado, a confirmar".
- Os polígonos estão simplificados: servem para "está dentro?", não para áreas nem para pontos em cima da fronteira.

## Passo a passo para alargar a cobertura

1. **Importar a série.** Um ficheiro de cada vez: `POST /ficheiros-dados` com a província, o município e o CSV da estação, ver a prévia (que mostra o estado da cobertura antes e depois) e `POST /lotes/{loteId}/aceitar`. Com coordenadas exactas e aceite pelo Gestor, a estação fica logo validada; senão entra `PorValidar`. Guia: `docs/front/formulario-importacao.md`.
2. **Validar as estações.** `GET /estacoes/nossa?estado=PorValidar`, conferir as coordenadas e a qualidade (`GET /estacoes/{id}/qualidade`) e `PUT /estacoes/{id}/estado` com `Validado` e motivo (Gestor).
3. **Confirmar.** `GET /cobertura/zonas/{codigo}`: a província passa a EstacaoParcial sem tocar em código, se a série cumprir os mínimos. `oQueFaltaParaSubir` diz o que falta, estação a estação.
4. **Calibrar (para chegar a Calibrada).** Homologar uma calibração e uma margem de erro de uma fonte na região (TODO(P11b)).
5. **Limites novos.** Quando houver polígonos da Lei 14/24, substituir `Backend/dados/angola-provincias.geojson` (uma Feature por província, `aplicaA` com um só nome) e reiniciar a API: a importação é idempotente e só actualiza as geometrias que mudaram.
6. **Mudar a exigência.** Por exemplo, `PUT /parametros/COBERTURA_MINIMA_PRODUTO` com o valor 2 (vender também com só grelha), com motivo; fica auditado.

Ficheiros lidos em tempo de execução (a pasta é configurável em `Cobertura:PastaDados`, por omissão `dados`, procurada a subir a partir da aplicação): `Backend/dados/provincias-lei-14-24.txt` e `Backend/dados/angola-provincias.geojson`. O `Dockerfile` copia-os para `/app/dados`.
