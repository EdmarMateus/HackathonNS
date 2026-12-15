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
| `PodeVerMissoes` (ainda sem endpoints, ver §8) | | ✔ | | ✔ |

- Sem política no endpoint aplica-se a **política de reserva**: só exige um utilizador autenticado. Os endpoints públicos têm `[AllowAnonymous]`.
- **Autorização por objecto** (`AcessoDadosService`): o Cliente só chega aos recursos do seu `agricultorId`. Os recursos de outro agricultor dão **404**, e não 403, para não revelar que existem.

## 2. Acessos por endpoint

| Prefixo `/api/v1/…` | Leitura | Escrita |
|---|---|---|
| `auth/registar`, `auth/entrar`, `auth/renovar`, `auth/token` | público, com limite por IP | — |
| `auth/sair` | público (revoga o que receber) | — |
| `auth/eu`, `auth/alterar-palavra-passe` | autenticado | autenticado |
| `auth/chaves/rodar` | — | `PodeGerirUtilizadores` |
| `utilizadores` (criar, mudar estado) | — | `PodeGerirUtilizadores` |
| `auditoria` | `PodeVerCarteira` | — |
| `auditoria/seguranca` | `PodeVerCarteira` **e** `PodeVerAuditoriaSeguranca` (só o Gestor) | — |
| `agricultores`, `fazendas`, `parcelas`, `painel` | `PodeVerCarteira` | `PodeVerCarteira` |
| `apolices` (lista, `{id}`, `{id}/explicacao`) | `PodeVerDadosProprios` | criar e pagar prémio: `PodeVerCarteira`; pagamento da indemnização: `PodeDecidir` |
| `casos` | `PodeVerDadosProprios` | criar e enviar mensagens: `PodeVerDadosProprios`; decisão: `PodeDecidir` |
| `cotacoes`, `notificacoes` | `PodeVerDadosProprios` | `PodeVerDadosProprios` |
| `indemnizacoes` | `PodeVerCarteira` | `PodeDecidir` |
| `produtos` | lista: `PodeVerDadosProprios`; versões: `PodeVerCarteira` | `PodeConfigurar` |
| `parametros` | `PodeVerCarteira` | `PodeConfigurar` |
| `fontes`, `atribuicoes`, `consenso`, `contratos` | `PodeVerCarteira` | margens e papéis: `PodeConfigurar`; estado: `PodeHomologar`; ingerir: `PodeCarregarDados` |
| `lotes`, `pacotes`, `observacoes`, `estacoes/importar`, `camadas` (POST), `trabalhos`, `ficheiros` | `PodeVerCarteira` / `PodeCarregarDados` | `PodeCarregarDados` (mapeamentos: `PodeConfigurar`) |
| `eventos/inamet/chuva`, `eventos/ggpen/alerta` | — | `PodeCarregarDados` (agem como Sistema na auditoria) |
| `demo` | — | `PodeConfigurar` |
| enumerações (`/api/v1/<enum>`), `provincias`, `culturas`, `catalogos/*` | público | — |
| `/health`, `/ready`, `/health/ready` | público | — |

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
| Missões do Inspector (P13c) | é uma funcionalidade nova (entidades `Missao` e `RelatorioMissao` mais uma migração) | o Inspector recebe 403 ou 404 em tudo até lá |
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
