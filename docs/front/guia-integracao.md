# Guia de integração do front

Baseado no código da API (`Backend/src/CadeLabs.Api`). O contrato completo está em `docs/openapi.json` (gerado com `tools/gerar-openapi.sh`); a sequência da demonstração está em `tools/demo.http`.

## 1. Base e formato

- Base: `/api/v1`. JSON em camelCase; os enums vão como texto (`"Huila"`, `"EmRevisao"`).
- Datas: `AAAA-MM-DD` para dias (`DateOnly`), ISO 8601 em UTC para instantes.
- Dinheiro em AOA com 2 casas; chuva em mm com 1 casa.

## 2. Entrar, renovar e sair

| Pedido | Corpo | Resposta |
|---|---|---|
| `POST /auth/registar` (público, Cliente) | `{ email, nomeCompleto, palavraPasse, nif, telefone? }` | 201 `UtilizadorResponse` (fica ligado a um agricultor) |
| `POST /auth/entrar` | `{ email, palavraPasse }` | 200 `{ accessToken, tipo: "Bearer", expiraEm, perfil, refreshToken, refreshExpiraEm }` |
| `POST /auth/renovar` | `{ refreshToken }` | 200, novo par (o refresh muda em cada renovação) |
| `POST /auth/sair` | sem corpo (sessão do access token) ou `{ refreshToken }` | 204 |
| `GET /auth/eu` | — | `{ id, email, nomeCompleto, perfil, agricultorId, permissoes[] }` |

- O access token dura 15 minutos (`Autenticacao:MinutosValidade`); o refresh 7 dias (`Contas:DiasValidadeRefresh`).
- Guarde o access token **só em memória**. Envie-o em `Authorization: Bearer <token>`.
- Com 401 `NAO_AUTENTICADO` ou `SESSAO_INVALIDA`, chame `/auth/renovar` **uma vez**. Se falhar, volte ao ecrã de entrada. Dois `renovar` em paralelo com o mesmo refresh dão `RENOVACAO_CONCORRENTE`, por isso serialize-os.
- `permissoes[]` em `/auth/eu` são os nomes das políticas do perfil (ex.: `PodeVerCarteira`). Servem para esconder menus. Os botões de cada recurso vêm em `proximasAccoes` (§5).

## 3. Catálogos

`GET /catalogos` (público) devolve todos os enums de uma vez: `codigo`, `rotulo`, `descricao`, `corToken`, `ordem`. Guarde o `ETag` e envie `If-None-Match`: com 304 não muda nada. Use o `corToken` (`sucesso`, `info`, `aviso`, `erro`, `neutro`; cobertura: `sem_dados`, `so_grelha`, `parcial`, `calibrada`) para escolher a cor na sua paleta. O backend não define cores.

## 4. Ecrãs por perfil

| Perfil | Ecrãs e pedidos principais |
|---|---|
| Cliente | `GET/POST /fazendas`, `GET/POST /parcelas` (só as suas), `POST /cotacoes`, `POST /propostas`, `…/aceitar`, `…/pagamento`, `…/emitir`, `GET /apolices`, `GET /ecras/apolice/{id}`, `GET /notificacoes`, `GET/POST /casos` |
| Gestor | `GET /ecras/painel-gestor`, `GET /cobertura/mapa`, `GET /cobertura/zonas/{codigo}`, `GET /parametros/pendentes`, `POST /parametros/importar?modo=previa`, `GET /utilizadores`, `POST /missoes`, `POST /ficheiros-dados` |
| Operador | `GET /ecras/painel-gestor`, `GET /eventos/monitorizacao`, `POST /eventos/{id}/decisao`, `POST /missoes`, `POST /ficheiros-dados` |
| Inspector | `GET /missoes` (só as suas), `POST /missoes/{id}/iniciar`, `POST /missoes/{id}/relatorio` |

- **Importar dados (Gestor e Operador):** um ficheiro de cada vez em `POST /ficheiros-dados`, com prévia, aceitar e rejeitar. Campos, erros e cores: [`formulario-importacao.md`](formulario-importacao.md).
- `GET /ecras/apolice/{id}` traz a apólice, a proposta, a parcela e a fazenda, os pagamentos, os eventos, o resumo da explicação, os avisos e `proximasAccoes`. Uma secção `null` quer dizer que o perfil não a pode ver: o Cliente não recebe `eventos` nem `pagamentos.indemnizacoes`.
- `GET /ecras/painel-gestor` traz o resumo, os indicadores, a cobertura, a monitorização, os eventos em revisão, os parâmetros pendentes, as missões abertas e os avisos dos parâmetros ilustrativos.

## 5. Estados e botões

Cada proposta, apólice, evento de sinistro, processo e missão traz `proximasAccoes: [{ accao, rotulo, metodo, href }]`. Mostre só esses botões, com o `rotulo`, e chame `metodo href`. Se a lista vier vazia, não há nada a fazer naquele estado. O servidor volta a verificar tudo, por isso um botão antigo pode dar 403, 404 ou 409.

- **Proposta**: `Cotada` → `aceitar` → `Aceite` → vistoria presencial (`atribuirVistoria`, visita e relatório do Inspector, aprovação) → `pagamento` → `PremioPendente` → (confirmação do pagamento, simulada) → `ProntaAEmitir` → `emitir` → `Emitida`. Passa a `Expirada` depois de `expiraEm`.
- **Evento de sinistro**: `Avaliacao` → `Confirmado`/`EmRevisao` → (Operador) `Aprovado`/`Rejeitado` → `pagamentoSimulado` → `confirmarPagamento` → `Pago`.
- **Missão**: `Atribuida` → `iniciar` → `EmCurso` → `relatorio` → `Concluida`; `cancelar` → `Cancelada`.

## 6. Erros

Todos os erros vêm em `application/problem+json`, com `status`, `detail` e, quase sempre, `codigo`. Decida pelo `codigo`, não pelo texto.

| Status | Quando | Exemplo de `codigo` |
|---|---|---|
| 400 | pedido inválido; `errors` por campo | `DADOS_CONTA_INVALIDOS`, `FILTRO_INVALIDO`, `MISSAO_INVALIDA`, `IMPORTACAO_PARAMETROS_INVALIDA`, `PARAMETRO_EM_FALTA` |
| 401 | sem token, token inválido ou credenciais erradas | `NAO_AUTENTICADO`, `CREDENCIAIS_INVALIDAS`, `SESSAO_INVALIDA` |
| 403 | o perfil não tem a política | `SEM_PERMISSAO` |
| 404 | não existe **ou é de outro agricultor/inspector** (não se distingue) | — |
| 409 | conflito com o estado actual | `PROPOSTA_JA_EMITIDA`, `MISSAO_ESTADO_INVALIDO`, `EVENTO_ESTADO_INVALIDO` |
| 422 | recusado por uma regra do produto | `ZONA_SEM_COBERTURA`, `ZONA_SO_GRELHA`, `ESTACAO_FORA_DO_RAIO` |
| 429 | demasiadas tentativas (`Retry-After` em segundos) | `CONTA_BLOQUEADA_TEMPORARIAMENTE`, `LIMITE_PEDIDOS` |

## 7. Avisos que o ecrã deve mostrar

`avisos[]` (cotação, proposta, apólice) traz textos que começam pelo código:
- `PARAMETRO_ILUSTRATIVO`: o valor ainda é um exemplo.
- `IMPOSTO_POR_DEFINIR`: o prémio por níveis não inclui imposto.
- `ZONA_LIMITE_ANTERIOR_2024` e `ZONA_LIMITROFE`: o limite da província é incerto.

Não esconda estes avisos: a demonstração depende de os mostrar.

## 8. Linguagem

Use "chuva acumulada", "limite da apólice", "valor calculado" e "pagamento recebido". Só diga "recebido" quando o evento estiver `Pago`; antes disso é um valor calculado.
