# Fecho: importação por ficheiro (um de cada vez) e pendências dos dados

Ramo `feature/importacao-ficheiro`, a partir de `dev`. Data: 2026-12-17.

## Estado das tarefas

| Tarefa | Estado | Resumo |
|---|---|---|
| F1 Entrada em massa fora do contrato | FEITA | `lotes/pacote`, `pacotes/{id}/resumo`, `pacotes/{id}/aceitar` e `observacoes/importar-massa` respondem 410 `IMPORTACAO_EM_MASSA_DESACTIVADA` com `Importacao:EmMassaActiva=false` (por omissão). Saíram do Swagger, do `openapi.json`, do `demo.http`, do roteiro e dos guias do front. 401/403 continuam primeiro. O pipeline, a qualidade, a quarentena e o recálculo ficam. Os testes antigos ligam a opção e verificam o mesmo. |
| F2 `POST /ficheiros-dados` | FEITA | Formulário multipart (fonte, província, município, mapeamento, coordenadas, licença e um ficheiro), prévia com lote `Validado`, aceitar e rejeitar pelos endpoints de lotes, expiração de 24 h, limites de 5 MB e 50 000 linhas (413), formatos reais da NOSSA (422 com colunas encontradas e campos esperados), binários, zips e fórmulas recusados, idempotência, quarentena dos conflitos e auditoria. |
| F3 Local por (província, município) | FEITA | Município normalizado (sem acentos, maiúsculas, espaços); a série acrescenta-se ao local existente; a coluna da estação manda; centroide da província com `coordenadasAproximadas`; aviso `COORDENADA_FORA_DA_PROVINCIA`. A aceitação devolve `trabalhoId` e a cobertura nova. |
| F4 Desempenho | PARCIAL | Prévia de 12 700 linhas em 1,6–2,0 s (meta 3 s: cumprida). Prévia + aceitação + qualidade em 6,3–7,5 s (meta 5 s: não cumprida; ~2,3 s são verificações de FK por linha no Postgres). A qualidade passou de até 8,5 s para 0,7 s. Ver "Desempenho". |
| F5 Pendências dos dados | FEITA | ERA5 desligado em produção e ligado em Development/Staging; NASA POWER e CDS directo FORA DO ÂMBITO; testes intermitentes corrigidos só nos testes; matriz de segurança com o endpoint novo; regra 17 verificada por teste. |
| F6 Contrato e documentação | FEITA | `docs/front/formulario-importacao.md`, `API.md`, `seguranca.md`, `datasets-nossa.md`, `cobertura.md`, `roteiro-demo.md`, `tools/demo.http`, `README.md` e `openapi.json` regenerado. |

## Decisões

- **F1.** A entrada em massa desliga-se com um filtro de recurso (`[ImportacaoEmMassa]`), que corre depois da autenticação e da autorização (401/403 primeiro, depois 410), e sai do Swagger com um filtro de documento. A recomendação "serie_estacao" da cobertura passou a apontar para `POST /ficheiros-dados`.
- **F2.** O formato da NOSSA é aceite com ou sem as colunas da estação: completo (`nossa_estacao_csv`) ou só `Date,Precipitation` (`nossa_serie_csv`). Sem `mapeamentoId`, o preset da NOSSA é copiado para a fonte escolhida como nova versão de mapeamento (auditado).
- **F3.** O mesmo ficheiro (sha256) para outro local dá 409 `FICHEIRO_JA_IMPORTADO_NOUTRO_LOCAL`: um ficheiro pertence a um só local. Um ficheiro rejeitado e reenviado igual dá 409 `LOTE_REJEITADO`.
- **F4.** Quando o ficheiro tem a coluna da estação, as coordenadas do ficheiro mandam sobre as do formulário.
- **F5.** Na aceitação, a estação só fica `Validado` se for o Gestor a aceitar e as coordenadas forem exactas. Com o centroide, ou aceite pelo Operador, fica `PorValidar` e a cobertura não sobe sozinha. A estimativa da prévia assume a estação validada e diz-o na explicação.
- **F6.** Os limites do Kestrel e do formulário neste endpoint são 5 MB + 64 KB (campos e fronteiras do multipart), fixos nos atributos e nunca acima. O service aplica o valor configurado, igual ou menor.
- **F7.** Células com fórmulas de folha de cálculo são recusadas à entrada (`FICHEIRO_COM_FORMULAS`).
- **F8.** A expiração verifica-se na aceitação (409 `PREVIA_EXPIRADA`). Reenviar o mesmo ficheiro renova a prévia.
- **F9.** A licença aplica-se ao ficheiro guardado (`Restrito` por omissão; `Livre` só se pedido).
- **F10.** Desempenho sem mexer em índices nem em FKs:
  - verificação rápida e conservadora do contrato `observacao_v1`, com teste de equivalência contra o esquema;
  - COPY binário para as observações;
  - leitura sem acompanhamento e UPDATE em bloco na qualidade.

  A meta dos 5 s fica PARCIAL em vez de baixar.
- **F11.** O teste de Postgres da importação corre numa base própria: na base partilhada do volume deixava trabalhos na fila e mudava as contagens de outros testes.
- **F12.** Testes intermitentes, corrigidos só nos testes (nenhum limite de produção mudou):
  - o cliente HTTP dos testes deixa de ter prazo (os 100 s por omissão davam falhas com a suite em paralelo numa máquina carregada);
  - a fila de trabalhos é conduzida por `FilaTeste`, que traz para agora as repetições adiadas em vez de esperar por elas.
- **F13.** Regra 17: os códigos das fontes ficam no catálogo `Domain/Catalogos/CatalogoFontes` (e `FontesConhecidas` lê dele). Um teste falha se aparecer um código de fonte escrito à mão fora de catálogos, configuração, seed e migrações.
- **F14.** ERA5 por ambiente: `false` em `appsettings.Production.json` (plano gratuito do Open-Meteo só não comercial), `true` em Development e Staging. Na Render muda-se com `FontesExternas__Era5Activo`, que não é obrigatória.

## Desempenho

Método e números em `docs/desempenho.md` ("Importação por ficheiro"). Resumo para 12 700 linhas, Postgres 16 local, máquina carregada:

| Passo | Antes | Depois |
|---|---|---|
| Prévia | 18,8–21,7 s | 1,6–2,0 s |
| Aceitação | 21,6–24,6 s | 3,8–5,1 s |
| Qualidade | 1,5–8,5 s | 0,65–0,77 s |
| Total | 41,9–47,8 s | 6,3–7,5 s |

## Migração

Uma só, aditiva: `20261217071729_ImportacaoFicheiro`. Tem 8 colunas novas, todas anuláveis:
- `locais_observacao`: `Municipio`, `MunicipioNormalizado`, `OrigemCoordenadas`;
- `lotes_importacao`: `Provincia`, `Municipio`, `CodigoLocal`, `AjusteJson`, `PreviaEm`.

Mais um índice, `(Provincia, MunicipioNormalizado)` em `locais_observacao`. Sem drops nem renomeações. A API aplica-a sozinha no arranque onde `Database:ApplyMigrationsOnStartup=true`.

**Nunca aplicar à mão na base da Render.** Numa base LOCAL:

```bash
cd /home/dosvaldo/Documentos/Hackathons/HackathonNS/Backend
DOTNET_ROLL_FORWARD=Major dotnet ef database update --project src/CadeLabs.Infrastructure --startup-project src/CadeLabs.Api --connection "Host=127.0.0.1;Port=5432;Database=cadelabs_local;Username=postgres;Password=A_TUA_SENHA_LOCAL"
```

## Testes

- **Áreas tocadas** (.NET 8 de `/usr/lib/dotnet`, sem rede):
  - `ImportacaoFicheiroTests`: 14/14;
  - `ValidacaoRapidaObservacaoTests`: 2/2;
  - pacotes, volume, cobertura, onboarding, lotes, segurança e Swagger: 126 aprovados, 2 ignorados;
  - `IngestaoObservacoesTests` e a regra 17: 28/28.
- **Postgres** (`CADELABS_TESTE_PG`, contentor `cadelabs-pg-fecho`, parado no fim): 6 aprovados (os 5 do volume e a prévia de 12 700 linhas) e 1 ignorado (o total de 5 s, PARCIAL).
- **Suite completa: por fazer.** A primeira corrida foi parada pelo sistema por falta de memória. Ia em 563 aprovados com 2 falhas (o teste novo da regra 17 e uma gravação a mais na ingestão), já corrigidas e verificadas acima. A verificação de estabilidade (duas corridas seguidas) também está por fazer.

## A confirmar com a NOSSA

1. **Licença dos ficheiros:** ficam `Restrito`. Algum pode ser `Livre` (usado na demonstração ou em exportações)?
2. **Município:** o formulário pede um município por ficheiro. Há ficheiros com várias estações de municípios diferentes? Hoje, um ficheiro com a coluna da estação usa a estação; sem ela, o município é o local.
3. **Coordenadas:** as estações sem coordenadas ficam no centro da província e "por validar". A NOSSA pode enviar as coordenadas de cada estação?
4. **Tamanho:** 5 MB e 50 000 linhas por ficheiro chegam? Uma estação com 35 anos de dias tem cerca de 12 700 linhas e 190 KB.
5. **ERA5 em produção:** o plano gratuito do Open-Meteo é só não comercial. A NOSSA quer um plano comercial, ou o CDS directo (fora do âmbito por agora)?
6. **Fonte por omissão:** os ficheiros entram como `NOSSA_ESTACOES` em papel Sombra. Que estações passam a decidir, e depois de que validação?
