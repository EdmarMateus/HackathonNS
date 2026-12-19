# Segurança: autenticação, autorização e auditoria

Estado em 15/12/2026 (P13, P13b e os pendentes de autenticação). O código é a fonte de verdade: a matriz de políticas vive em `Backend/src/CadeLabs.Api/Seguranca/Politicas.cs` e cada endpoint refere só o nome da política.

## 1. Perfis e políticas

| Política | Cliente | Gestor | Operador | Inspector |
|---|:-:|:-:|:-:|:-:|
| `PodeVerDadosProprios` (sempre limitado aos seus dados) | ✔ | ✔ | ✔ | |
| `PodeVerCarteira` | | ✔ | ✔ | |
| `PodeCarregarDados` | | ✔ | ✔ | |
| `PodeDecidir` | | | ✔ | |
| `PodeConfigurar` | | ✔ | | |
| `PodeHomologar` | | ✔ | | |
| `PodeGerirUtilizadores` (contas internas e rotação da chave) | | ✔ | | |
| `PodeVerAuditoriaSeguranca` | | ✔ | | |
| `PodeGerirPropriaCarteira` (fazendas e parcelas; o Cliente só as suas, fecho T2) | ✔ | ✔ | ✔ | |
| `PodeEmitirApolice` (o Cliente só nas suas propostas; D3, a confirmar com a NOSSA) | ✔ | ✔ | ✔ | |
| `PodeVerMissoes` (o Inspector só as suas, fecho T3) | | ✔ | ✔ | ✔ |
| `PodeGerirMissoes` (criar e cancelar) | | ✔ | ✔ | |
| `PodeExecutarMissoes` (iniciar e relatório; só o Inspector atribuído) | | | | ✔ |
| `PodeAutorizarPagamentos` (autorizar e rejeitar pagamentos de indemnização, com separação de funções) | | ✔ | | |

- Sem política no endpoint aplica-se a **política de reserva**: só exige um utilizador autenticado. Os endpoints públicos têm `[AllowAnonymous]`.
- **Autorização por objecto** (`AcessoDadosService`): o Cliente só chega aos recursos do seu `agricultorId`. Os recursos de outro agricultor dão **404**, e não 403, para não revelar que existem.

## 2. Acessos por endpoint

| Prefixo `/api/v1/…` | Leitura | Escrita |
|---|---|---|
| `auth/registar`, `auth/entrar`, `auth/renovar`, `auth/token` | público, com limite por IP | — |
| `auth/sair` | público (revoga o que receber) | — |
| `auth/eu`, `auth/alterar-palavra-passe` | autenticado | autenticado |
| `auth/chaves/rodar` | — | `PodeGerirUtilizadores` |
| `utilizadores` (lista paginada e `{id}`, fecho T1; criar, mudar estado) | `PodeGerirUtilizadores` | `PodeGerirUtilizadores` |
| `auditoria` | `PodeVerCarteira` | — |
| `auditoria/seguranca` | `PodeVerCarteira` **e** `PodeVerAuditoriaSeguranca` (só o Gestor) | — |
| `agricultores`, `painel` | `PodeVerCarteira` | `PodeVerCarteira` |
| `fazendas`, `parcelas` (fecho T2) | `PodeGerirPropriaCarteira`: o Cliente só as suas (alheias → 404; o `agricultorId` do corpo é ignorado) | `PodeGerirPropriaCarteira` |
| `propostas` | `PodeVerDadosProprios` | criar, aceitar, pagar: `PodeVerDadosProprios`; vistoria e recusar: `PodeGerirMissoes`; emitir: `PodeEmitirApolice` (verificação por objecto) |
| `notificacoes-equipa` | `PodeGerirMissoes` | marcar lida: `PodeGerirMissoes` |
| `notificacoes-inspector` | `PodeExecutarMissoes` (só os seus; de outro → 404) | marcar lida: `PodeExecutarMissoes` |
| `missoes` (fecho T3) | `PodeVerMissoes` (Inspector: só as suas; outra → 404) | criar, cancelar: `PodeGerirMissoes`; iniciar, relatório: `PodeExecutarMissoes` |
| `cobertura` (resumo, mapa, zonas, fecho T6) | `PodeVerCarteira` | — |
| `ecras/apolice/{id}` (fecho T7) | `PodeVerDadosProprios` (Cliente: só a sua, sem eventos nem indemnizações) | — |
| `ecras/painel-gestor` (fecho T7) | `PodeVerCarteira` | — |
| `apolices` (lista, `{id}`, `{id}/explicacao`) | `PodeVerDadosProprios` | criar e pagar prémio: `PodeVerCarteira`; pagamento da indemnização: `PodeDecidir` |
| `casos` | `PodeVerDadosProprios` | criar e enviar mensagens: `PodeVerDadosProprios`; decisão: `PodeDecidir` |
| `cotacoes`, `notificacoes` | `PodeVerDadosProprios` | `PodeVerDadosProprios` |
| `indemnizacoes` | `PodeVerCarteira` | `PodeDecidir` |
| `produtos` | lista: `PodeVerDadosProprios`; versões: `PodeVerCarteira` | `PodeConfigurar` |
| `parametros` (lista, `{codigo}`, versões, `pendentes`, `pendentes/resumo`) | `PodeVerCarteira`; `modelo.csv`: `PodeConfigurar` | `PodeConfigurar` (o CSV só define Ilustrativo ou Provisorio) |
| `fontes`, `atribuicoes`, `consenso`, `contratos` | `PodeVerCarteira` | margens e papéis: `PodeConfigurar`; estado: `PodeHomologar`; ingerir: `PodeCarregarDados` |
| `lotes`, `pacotes`, `observacoes`, `estacoes/importar`, `camadas` (POST), `trabalhos`, `ficheiros` | `PodeVerCarteira` / `PodeCarregarDados` | `PodeCarregarDados` (mapeamentos: `PodeConfigurar`) |
| `eventos/inamet/chuva`, `eventos/ggpen/alerta` | — | `PodeCarregarDados` (agem como Sistema na auditoria) |
| `demo` | — | `PodeConfigurar` |
| enumerações (`/api/v1/<enum>`), `catalogos` (fecho T7, com ETag), `provincias`, `culturas`, `catalogos/*` | público | — |
| `/health`, `/ready`, `/health/ready` | público | — |
| `painel/evolucao`, `painel/distribuicao`, `fila-trabalho`, `cobrancas`, `referencias/{referencia}` (painéis) | `PodeVerCarteira` | — |
| `pagamentos` (PAY-…) | `PodeVerCarteira` | autorizar e rejeitar: `PodeAutorizarPagamentos` (só o Gestor) |
| `propostas/{id}/pagamento` e `/pagamento/simular` | `PodeVerDadosProprios` (Cliente: só as suas → 404) | `PodeVerDadosProprios`; simular só em Development, Staging e Testing |
| `casos/{id}` (PUT), `/submeter` | — | `PodeVerDadosProprios`, só o agricultor dono e em rascunho (rascunho invisível ao staff → 404) |
| `casos/{id}/triagem` · `/atribuir-missao` | — | `PodeVerCarteira` · `PodeGerirMissoes` |
| `casos/{id}/anexos` | `PodeVerDadosProprios` (dono ou staff) | `PodeVerDadosProprios` (dono ou staff; o agricultor só remove os seus) |
| `apolices/{id}/clima`, `ecras/inicio-agricultor` | `PodeVerDadosProprios` (Cliente: só os seus) | — |
| `ecras/inspector-inicio` | `PodeVerMissoes` (Inspector: o seu; staff indica `inspectorId`) | — |
| `missoes/{id}/proposta-visita`, `/preparacao`, `/check-in`, `/impedimento`, `/evidencias` (POST, DELETE), `/relatorio` (PUT), `/relatorio/enviar`, `/contacto` | — | `PodeExecutarMissoes`, só o Inspector atribuído (outro → 404) |
| `missoes/{id}/visita/responder` | — | `PodeVerDadosProprios` (agricultor dono da parcela, ou staff por ele) |
| `missoes/{id}/evidencias`, `/relatorio`, `/relatorio/versoes`, `/complementos` (GET) | `PodeVerMissoes` | — |
| `missoes/{id}/relatorio/revisao` | — | `PodeGerirMissoes` |
| `sincronizacao/estado` | `PodeExecutarMissoes` | — |

## 3. Contas e sessões

- Palavras-passe guardadas em **PBKDF2-HMAC-SHA256** (600 000 iterações; os hashes antigos sobem ao entrar), com mínimo de 10 caracteres, diferentes do email e fora de uma lista de palavras comuns.
- **Access token** JWT HS256 de 15 min (`sub`, `perfil`, `agricultorId`, `name`, `sid`, `fam`, `kid` no cabeçalho).
- **Refresh token** de 256 bits, válido 7 dias e guardado **só como hash SHA-256**. Cada renovação roda o refresh.
  - Se um refresh já rodado voltar a aparecer, **toda a família é revogada** (`RefreshReutilizado`).
  - Para quem renova em vários separadores ao mesmo tempo, existe `Autenticacao:SegundosToleranciaRenovacao` (por omissão 0, ou seja desligado). Dentro desse intervalo, o refresh antigo recebe `401 RENOVACAO_CONCORRENTE`, sem tokens novos, e a família não é revogada.
- Sair, alterar a palavra-passe, ou bloquear e desactivar a conta revogam as sessões. A partir daí os access tokens dessas sessões são recusados logo, sem esperar que expirem.
- **Bloqueio crescente**: 5 falhas seguidas bloqueiam a conta 1 min, depois 5 min e depois 15 min. Os emails sem conta seguem as mesmas regras, para o comportamento não revelar quais existem.
- **Limite por conta**: no máximo 10 pedidos a `entrar` ou `registar` por minuto e por email, contados a partir do primeiro pedido.
- **Limite por IP**: no máximo 20 pedidos por minuto aos endpoints públicos de `auth`. O IP real vem do `X-Forwarded-For` (`ProxyReverso`).

## 4. Chaves de assinatura

- Origem das chaves, por esta ordem: `Autenticacao__ChaveAssinatura` (e, opcionalmente, `…Anterior`); em Development/Testing, uma chave efémera; nos restantes ambientes, a tabela `segredos_sistema`, gerada no primeiro arranque.
- **Dois arranques em simultâneo** sem chave: a segunda instância apanha o índice único e relê a chave da primeira. Verificado num Postgres 16 com duas instâncias a arrancar ao mesmo tempo.
- **Rotação**: `POST /auth/chaves/rodar` (Gestor). A chave actual passa a anterior e continua a validar os tokens já emitidos. Fica registado o evento `ChaveAssinaturaRodada`.
- **Várias instâncias**: cada instância relê as chaves da BD a cada `Autenticacao:SegundosRecargaChaves` segundos (por omissão 60; 0 desliga). Com a chave na configuração, roda-se lá (`ChaveAssinaturaAnterior` = actual, `ChaveAssinatura` = nova) e reinicia-se.

## 5. Cabeçalhos, cache e CORS

Em todas as respostas:

| Cabeçalho | Valor |
|---|---|
| `X-Content-Type-Options` | `nosniff` |
| `Referrer-Policy` | `no-referrer` |
| `X-Frame-Options` | `DENY` |
| `Content-Security-Policy` | `default-src 'none'; frame-ancestors 'none'` (fora do Swagger) |
| `Strict-Transport-Security` | fora de Development/Testing |

- **Cache**:
  - `/api/v1/auth/*` leva sempre `Cache-Control: no-store`;
  - qualquer pedido autenticado leva `no-store`, ou `private` se o endpoint já tiver cache própria com ETag;
  - os catálogos públicos ficam como o endpoint os deixar.
- **CORS**: as origens vêm de `Cors:AllowedOrigins`. Fora de Development/Testing só se aceitam origens `https`, e localhost ou 127.0.0.1 são sempre retirados, mesmo que estejam na configuração. O `appsettings.json` tem só o front publicado; o `appsettings.Development.json` acrescenta os de localhost.

## 6. Dados pessoais

- **Telefone e NIF** aparecem mascarados nas respostas de `agricultores`: ficam visíveis só os últimos 3 caracteres (`******700`).
  - Vêem os valores completos: o próprio Cliente, o Operador (fala com o agricultor e paga) e o Sistema.
  - Gestor e Inspector vêem a versão mascarada.
  - A regra está em `MascaraDados`.
- **Logs**:
  - em JSON, com o CorrelationId;
  - nunca levam corpos de pedidos nem cabeçalhos, nem palavras-passe ou tokens;
  - os emails aparecem sempre mascarados (`a***@dominio.ao`).
  - **Excepção:** em Development, as palavras-passe geradas para as contas de desenvolvimento aparecem no log uma única vez, quando as contas são criadas.

## 7. Auditoria de segurança

- Os eventos ficam na tabela `eventos_seguranca` (migração `20261215182650_AuditoriaSeguranca`).
- Cada evento guarda:
  - o tipo;
  - a conta afectada;
  - o email mascarado, nas tentativas sem conta;
  - o actor (`Anónimo` nos endpoints públicos);
  - o IP real, o user-agent e o CorrelationId;
  - um detalhe sem segredos.
- Tipos de evento: `EntradaComSucesso`, `EntradaFalhada` (inclui tentativas durante um bloqueio e contas inactivas), `BloqueioTemporario`, `RefreshReutilizado`, `ContaCriada`, `EstadoContaAlterado`, `PalavraPasseAlterada`, `Saida`, `ChaveAssinaturaRodada`.
- Consulta: `GET /api/v1/auditoria/seguranca?tipo=EntradaFalhada&utilizador=<id ou email>&limit=100` (só o Gestor).
- As mudanças de estado das contas continuam também na auditoria geral (`GET /auditoria`).

## 8. O que ainda não existe e porquê

| O quê | Porque não está feito | O que falta |
|---|---|---|
| Adaptador dos serviços de autenticação da NOSSA (`IAutenticacaoProvider`) | não temos a especificação | a NOSSA enviar o protocolo (OIDC, SAML ou outro) e um ambiente de teste |
| Recuperação de palavra-passe e confirmação de email (incluindo antes de ligar uma conta a um agricultor que já existe) | não há serviço de envio de email configurado | escolher o fornecedor (SMTP ou API) e o remetente |
| Segundo factor (TOTP ou SMS) | depende da decisão sobre o canal e, no caso do SMS, de um fornecedor | decisão da NOSSA |
| Credenciais de sistema para as entradas INAMET/GGPEN | hoje usam `PodeCarregarDados` com um utilizador humano | definir se o INAMET e o GGPEN chamam a API directamente; se sim, chave por sistema |
| Contadores de tentativas partilhados entre instâncias | estão em memória do processo; o Render corre uma instância | com mais de uma instância, um armazenamento partilhado (tabela ou Redis). Os bloqueios das contas com email registado já estão na BD |

## 9. Verificar segredos no repositório

```bash
python3 tools/verificar_segredos.py              # ficheiros seguidos pelo git
python3 tools/verificar_segredos.py --historico  # e todos os commits
```

As regras estão em `tools/verificar_segredos.json`. Para aceitar uma linha (um exemplo, não um segredo), acrescenta-lhe o comentário `verificar-segredos: ignorar`. Em 15/12/2026, a árvore de trabalho e o histórico não tinham achados.

**Rotação de segredos:**

- **Chave dos tokens:** ver §4.
- **Base de dados:** mudar a palavra-passe no Render e actualizar `ConnectionStrings__Default`.
- **Gestor inicial e palavras-passe de demonstração:** só por variáveis de ambiente (`Autenticacao__GestorInicial__*`, `Autenticacao__Demo__PalavraPasse`), nunca no repositório.

## 10. Fecho do backend (2026-12-16)

- **Missões**: o Inspector só vê as suas (`sub` do token = `InspectorId`); de uma missão vê só o nome da fazenda, a localização, a cultura e a área. Nunca o telefone nem o NIF do agricultor. O relatório não muda decisões nem eventos.
- **proximasAccoes**: cada resposta de proposta, apólice, evento de sinistro, processo e missão traz o que o utilizador pode fazer agora. Os perfis vêm desta matriz (via `IMatrizPermissoes`), por isso mudar a matriz muda os botões. É só uma sugestão: o servidor volta a verificar tudo quando o pedido chega.
- **Utilizadores**: a listagem nunca devolve hash, tokens, telefone nem NIF (o `UtilizadorResponse` não tem esses campos).
- **Recusas por regra de negócio** (cobertura da zona) dão **422** com `codigo` (`ZONA_SEM_COBERTURA`, `ZONA_SO_GRELHA`, `ESTACAO_FORA_DO_RAIO`).

## 11. Fecho dos dados (2026-12-17)

- **Perfis dos endpoints novos:**
  - leitura (`/dados/estado`, `/qualidade/*`, lacunas, temperaturas, GGPEN, backtest, calibração, evidência): Gestor e Operador;
  - carregar dados (`/fontes/chirps/importar`, `/fontes/ggpen/*` POST, `/qualidade/avaliar`, `/eventos/gerar-automatico`): Gestor e Operador;
  - resolver conflitos, backtest, calibração e propor parâmetros: só o Gestor;
  - Cliente e Inspector: 403. Sem sessão: 401. Ids inexistentes: 404. Testes em `FechoDados*Tests` e `DemonstracoesObrigatoriasTests`.
- **Chamadas externas (ERA5 via Open-Meteo):** só para `archive-api.open-meteo.com` (lista fixa no código), nunca para URLs vindos de pedidos (sem SSRF). Tempo limite, tentativas com recuo, limite de pedidos por ciclo, `User-Agent` genérico. Ligado por omissão, porque o Open-Meteo não pede chave; desliga-se com `FontesExternas:Era5Activo=false`. Nenhuma chave é obrigatória. Os testes usam um `HttpMessageHandler` falso: nunca a rede.
- **CHIRPS:** o importador aceita só os códigos `CHIRPS_PENTADAS` e `CHIRPS` (lista fixa). Os GeoTIFF são lidos offline pela ferramenta Python; a API não descarrega nada.
- **Valores nunca alterados:** a qualidade marca (Valida, Suspeita, Rejeitada) e guarda o motivo; o valor bruto fica sempre. Os conflitos ficam em quarentena até o Gestor decidir, e a decisão é auditada.
- **Origem dos dados:** `origemDados` (`real`, `simulado`, `manual`) em cada observação e evento. Dados simulados nunca levam um evento além de `Preliminar`; uma fonte decisora Crítica suspende o evento.
- **Ficheiros da NOSSA:** ficam `Restrito`: fora de exportações, da demonstração e do repositório.
- **Concorrência:** a geração do mesmo evento em pedidos simultâneos dá um só evento (bloqueio por chave e índice único). No Postgres, a violação de chave única é traduzida para 409 `CHAVE_DUPLICADA` sem expor detalhes da base.

## 12. Importação por ficheiro (2026-12-17)

- **`POST /ficheiros-dados`:** `PodeCarregarDados` (Gestor e Operador). Cliente e Inspector: 403. Sem sessão: 401.
  - Está na matriz (`SegurancaTests.TodosOsEndpoints_TemPoliticaDaMatrizOuSaoPublicos`) e no teste de 401 (`SegurancaEndpointTests.SemToken_401`).
  - Limite de envios por minuto: política `LimiteUploads`.
- **Tamanho:** 5 MB e 50 000 linhas (`Importacao:*`). Os limites do Kestrel (`RequestSizeLimit`) e do formulário (`RequestFormLimits`) neste endpoint são 5 MB + 64 KB, nunca mais. Acima disso, 413 `FICHEIRO_DEMASIADO_GRANDE`.
- **Conteúdo:**
  - um só ficheiro (`FICHEIRO_UNICO`), só CSV de texto;
  - zip, Excel e binários são recusados pela assinatura (`VerificacaoUpload`), não pela extensão;
  - células com fórmulas (`=`, `@`, ou `+`/`-` seguido de letra ou parêntese) são recusadas com `FICHEIRO_COM_FORMULAS`, contra a injecção de fórmulas quando alguém abrir o ficheiro numa folha de cálculo.
- **Formulário:** no máximo 32 campos, de 1 KB cada.
- **Licença:** os ficheiros ficam `Restrito` por omissão: fora de exportações, da demonstração e do repositório.
- **Entrada em massa:** desligada por omissão (`Importacao:EmMassaActiva=false`). As 4 rotas respondem 410 depois da autenticação e da autorização, e saem do Swagger.
- **ERA5:** desligado em produção (`appsettings.Production.json`). O plano gratuito do Open-Meteo é só para uso não comercial.

## 13. Painéis, referências e campo (2026-12-17)

- **Separação de funções (pagamentos PAY-…):** quem gerou o evento (e por isso criou o pagamento) ou o decidiu não o autoriza:
  403 `SEPARACAO_DE_FUNCOES`, registado na auditoria (`SeparacaoFuncoesRecusada`). A identidade é o `sub` do token e o nome.
  - Os `POST /eventos/…` continuam a correr como "Sistema" na auditoria (como antes); a pessoa autenticada fica guardada à parte
    (`NomeAutenticado`) só para esta verificação.
  - O que as demonstrações (`/demo/…`) criam é do Sistema e fica isento.
  - A regra vale também na rota antiga `POST /eventos/{id}/pagamento-simulado`.
  - Configurável: `Pagamentos:SeparacaoDeFuncoes` (por omissão `true`).
- **Contacto do agricultor:**
  - O telefone aparece mascarado em todas as listas.
  - Completo só em `GET /missoes/{id}/contacto`, para o Inspector da missão, enquanto ela está Atribuida ou EmCurso (depois, 403 `CONTACTO_INDISPONIVEL`).
  - Cada leitura fica na auditoria (`RevelarContacto`) e a resposta leva `Cache-Control: no-store`.
  - O NIF nunca sai nestas rotas.
- **Evidências e anexos:**
  - Só JPG, PNG e WebP, reconhecidos pelos primeiros bytes; SVG, HTML e o resto são recusados, mesmo com a extensão certa.
  - Até 2 MB por ficheiro (`Campo:AnexoMaxBytes`; acima, 413) e 6 por recurso (`Campo:AnexosMaxPorRecurso`; o 7.º dá 409).
  - O pedido inteiro tem um tecto de 8 MB e o formulário no máximo 16 campos de 1 KB.
  - Política `LimiteUploads`: 20 envios por minuto por pessoa e IP.
  - O nome do ficheiro é limpo (só letras, dígitos, espaço, `-` e `_`) e a extensão vem do tipo reconhecido.
  - Os ficheiros iguais (sha256) não se repetem.
  - Os bytes ficam numa tabela (`anexos`, bytea), nunca no disco, e saem com `X-Content-Type-Options: nosniff`, CSP `default-src 'none'; sandbox` e cache só privada.
  - Não se alteram depois de o relatório ser enviado ou de o caso ser decidido.
- **Idempotency-Key:**
  - A chave fica guardada por âmbito: método, caminho e pessoa. A mesma chave de outra pessoa não colide.
  - Guarda-se o hash SHA-256 do corpo e a resposta (< 500 e até 1 MB) durante 7 dias (`Campo:IdempotenciaDias`).
  - Duas chamadas iguais em simultâneo executam uma vez: há um semáforo por chave e um índice único na tabela.
- **Rascunhos de casos:** invisíveis ao staff (404 em `GET /casos/{id}` e fora de `GET /casos`); só o agricultor dono os edita.
- **Paginação:** as rotas novas aceitam no máximo 100 por página (`Paineis:TamanhoMaximoPagina`).
- **Painéis:** os agregados são calculados no SQL (sem N+1) e respondem com `Cache-Control: private` de 30 s (15 s na contagem da fila).
