# Contratos REST iniciais — proposta

As rotas de negócio abaixo ainda são propostas. B01 implementa apenas GET /api/v1/health e GET /api/v1/ready, com OpenAPI em Development. Base `/api/v1`; JSON camelCase; UUID; instantes ISO 8601 com offset convertidos para UTC; valores decimais com unidade explícita. Datas meteorológicas seguem contrato, não fuso do navegador. Não aceitar propriedade, role privilegiada, estado financeiro ou valor indemnizatório arbitrariamente enviados pelo cliente.

## Convenções comuns, aplicáveis a cada linha

Perfis: C = Client apenas próprio; O = Operator no âmbito operacional autorizado; M = Manager. Público não equivale a acesso a dados pessoais. Todos os recursos privados verificam titularidade e contexto no servidor, incluindo evidência e exportação. Operações de gestão/exportação de dados pessoais são auditadas. Roles são capacidades propostas sujeitas à matriz final de negócio.

Listagens aceitam `cursor` opaco e `limit` (proposta: default 20, máximo 100), devolvem `{items,nextCursor}`. Datas de filtro têm limites e intervalo ordenado. UUID inexistente ou de outro titular devolve 404. Valores técnicos inválidos devolvem 422; JSON malformado 400. Outros erros comuns: 401 sessão ausente, 403 capacidade insuficiente, 409 conflito de revisão/estado/idempotência, 429 limite, 503 dependência local indisponível. Cada linha herda estes erros; a última coluna acrescenta validações e códigos específicos.

Envelope de erro: `{error:{code,message,details,correlationId}}`; detalhes não expõem proprietário, credenciais ou stack. Exemplos de códigos: VALIDATION_ERROR, RESOURCE_NOT_FOUND, REVISION_CONFLICT, IDEMPOTENCY_CONFLICT, POLICY_NOT_ELIGIBLE, DATA_QUALITY_BLOCKED, CAPITAL_UNAVAILABLE. Decisão blocked é resultado de negócio consultável, não erro HTTP retroactivo.

POST de criação/efeito exige `Idempotency-Key` por utilizador e operação; mesma chave/payload retorna recurso e código originais, payload diferente dá 409. Prazo de retenção da chave é configurável, a definir; após expiração as restrições de domínio continuam a impedir emissão/pagamento duplicados. PATCH exige `expectedRevision`; versão divergente dá 409. Mutações com cookie exigem CSRF. Ficheiros têm tamanho/tipo máximo configurado antes de exposição.

Formas comuns de resposta: recurso inclui `{id,revision,...}` quando mutável; job `{id,status,statusUrl}`; acções financeiras retornam identidade persistida e estado, nunca sucesso fictício. Respostas omitem dados pessoais desnecessários. Conteúdos exactos serão formalizados em OpenAPI na implementação, evitando schema independente no frontend.

## Identity, clientes e agricultura

| Método e rota | Objectivo / autorização | Request | Response e sucesso | Validação / erros adicionais |
|---|---|---|---|---|
| POST `/auth/register` | Criar Client / público | `{email,password,name}` | 201 `{userId}` | Política de password mantida; sem campo role; erro genérico que não enumera emails |
| POST `/auth/login` | Iniciar sessão / público | `{email,password}` | 200 `{user:{id,roles}}` + cookie HttpOnly | Rate limit; credenciais inválidas 401 genérico; sem tokens em logs |
| POST `/auth/logout` | Revogar sessão / autenticado | Sem body | 204 | Idempotente; revogar sessão e limpar cookie |
| GET `/auth/me` | Perfil corrente / C,O,M | Sem body | 200 `{id,name,roles}` | Nunca devolver password/hash |
| POST `/customers` | Criar perfil agrícola próprio / C | `{name,contact}` | 201 Customer `{id,name,contact}` | Um por User; duplicação 409; titular inferido |
| GET `/customers/me` | Consultar perfil / C | Sem body | 200 Customer | 404 se ainda não existe |
| PATCH `/customers/me` | Actualizar contacto / C | `{name,contact,expectedRevision}` | 200 Customer | Limites de texto; não altera identidade nem beneficiário contratado |
| GET `/parcels` | Listar parcelas / C | Paginação | 200 lista Parcel | Apenas próprias |
| POST `/parcels` | Registar parcela / C | `{name,latitude,longitude,declaredAreaHa}` | 201 `{id,...,coordinateReference:"WGS84"}` | Coordenadas finitas válidas, área > 0; sem área geográfica inventada |
| GET `/parcels/{id}` | Abrir parcela / C | UUID | 200 Parcel | Ownership |
| PATCH `/parcels/{id}` | Corrigir parcela / C | Campos alterados + expectedRevision | 200 Parcel | Não altera snapshots de apólices existentes |
| GET `/crops` | Catálogo / público | Paginação | 200 `{items:[{id,code,name}]}` | Sem catálogo fictício apresentado como homologado |
| POST `/campaigns` | Registar campanha / C | `{parcelId,cropId,startDate,endDate}` | 201 Campaign | Parcela própria, cultura válida e datas ordenadas |
| GET `/campaigns` | Listar campanhas / C | parcelId opcional + paginação | 200 lista Campaign | Filtro de parcela também autorizado |

## Produtos, cotações e apólices

| Método e rota | Objectivo / autorização | Request | Response e sucesso | Validação / erros adicionais |
|---|---|---|---|---|
| GET `/products` | Produtos publicados / público | Paginação | 200 lista `{id,name,demoOnly,currentVersionId}` | Excluir drafts |
| POST `/products` | Criar produto / M | `{code,name,demoOnly}` | 201 Product | code único; duplicação 409 |
| GET `/products/{id}/versions` | Versões / público publicadas; M todas | Paginação | 200 lista ProductVersion | Não expor drafts a público |
| POST `/products/{id}/versions` | Criar versão draft / M | `{tariff,eligibility,phaseRules,sourceContracts}` | 201 ProductVersion | Percentagens válidas, fonte identificada, unidades explícitas |
| POST `/products/{id}/versions/{versionId}/publish` | Validar e publicar / M | `{expectedRevision}` | 200 `{id,status:"published"}` | Bandas sem lacunas/sobreposição, acumulação e qualidade definidas; 409 se incompleta |
| POST `/quotes` | Simular seguro / C | `{campaignId,productVersionId,capitalAoa}` | 201 `{id,premiumAoa,currency,breakdown,expiresAt,demoOnly,termsHash}` | Elegibilidade e capital; prémio determinístico explicável; 422 se inputs inelegíveis |
| GET `/quotes/{id}` | Rever condições / C | UUID | 200 Quote + condições | Próprio; informação de expiração explícita |
| POST `/proposals` | Aceitar cotação / C | `{quoteId,acceptedTermsHash,beneficiaryCustomerId}` | 201 Proposal `{id,status,acceptedAt}` | Quote própria válida; hash igual; beneficiário autorizado; 409 expirado/alterado |
| GET `/proposals/{id}` | Consultar subscrição / C | UUID | 200 Proposal | Própria |
| POST `/proposals/{id}/premium-transactions` | Pagar prémio simulado / C | `{simulationOutcome:"success|failure|unknown"}` | 202 PremiumTransaction `{id,status,simulated:true,statusUrl}` | Valor vem da Quote; modos de simulação só em ambiente demo; sem emissão em unknown |
| GET `/proposals/{id}/premium-transactions/{transactionId}` | Consultar prémio / C | UUIDs | 200 PremiumTransaction | Validar associação das duas identidades |
| GET `/policies` | Listar apólices / C | status + paginação | 200 lista Policy | Próprias; M usa portfolio mínimo |
| GET `/policies/{id}` | Consultar contrato / C; O,M no âmbito operacional | UUID | 200 `{id,status,coverage,capitalAoa,reservedAoa,paidAoa,snapshot,simulated}` | Dados por capacidade; sem editar snapshot |

Emissão é consequência transaccional de prémio confirmado, não POST livre que contorne pagamento. UNIQUE(proposal_id) garante uma apólice. Não oferecer DELETE financeiro nem edição retroactiva. Cadastro de versões futuras não permite forjar termos aceites.

## Clima e indicadores

| Método e rota | Objectivo / autorização | Request | Response e sucesso | Validação / erros adicionais |
|---|---|---|---|---|
| GET `/climate/sources` | Consultar fontes aprovadas/configuradas / O,M | Paginação | 200 `{items:[{sourceKey,variant,accessStatus,licenseRef}]}` | Não implica API disponível; sem credenciais |
| GET `/climate/observations` | Inspeccionar dados / O,M | sourceKey, datasetVersion, cellKey, from,to + paginação | 200 lista Observation com original, normalizado, qualidade e proveniência | Intervalo limitado; acesso conforme licença |
| POST `/climate/imports` | Submeter CSV / O | Multipart file + sourceKey, datasetVersion, importProfileId, originRef, licenseRef | 202 `{id,status,statusUrl}` | Fonte autorizada, checksum; 413 demasiado grande, 415 formato não suportado |
| GET `/climate/imports/{id}` | Consultar importação / O,M | UUID | 200 `{id,status,checksum,rowCounts,issues}` | Erros paginados; linhas sensíveis redigidas; failed distinto de rejected |
| GET `/indices` | Consultar índices calculados / C próprio; O,M | policyId, indicator, from,to + paginação | 200 lista `{id,indicator,valueMm,knownDays,expectedDays,quality,window,version}` | Falta de dados → valueMm null; não devolver zero |

Configuração de fontes da demo pode ser seed/documento validado no bloco oficial; CRUD remoto e adaptadores ao vivo não são necessários no MVP. Importação inválida não publica lote parcial. Índices são produzidos pela avaliação, sem endpoint redundante para modificar resultados.

## Avaliação, eventos, excepções e pagamentos

| Método e rota | Objectivo / autorização | Request | Response e sucesso | Validação / erros adicionais |
|---|---|---|---|---|
| POST `/evaluations` | Enfileirar avaliação / O ou serviço interno | `{policyId,phaseCode,windowStart,windowEnd,datasetVersion,previousEvaluationId?}` | 202 `{id,status,statusUrl}` | Janela/fonte previstas; sem limiar ou indemnização enviados; 409 estado incompatível |
| GET `/evaluations/{id}` | Ver decisão / C próprio; O,M | UUID | 200 `{id,status,outcome,reason,index,threshold,ruleVersion,sourceVersion,evidenceHash}` | queued/failed não têm resultado fictício; blocked inclui motivo |
| GET `/events` | Listar ocorrências / C próprio; O,M | policyId + paginação | 200 lista Event | Filtrar ownership em toda consulta |
| POST `/events/{id}/approvals` | Aprovar direito calculado / O com capacidade validada | `{evaluationId,reason,expectedRevision}` | 201 `{entitlementId,paymentOrderId,status:"reserved",simulated:true}` | Valor vem da avaliação; dados completos, contrato válido, ocorrência única e capital disponível sob lock; 409 se conflito; desactivar até Q11 aprovada |
| GET `/events/{id}/evidence` | Dossier reproduzível / C próprio; O,M | UUID | 200 `{policySnapshot,rule,index,observations,quality,decision,amountAoa,hashes,versions}` | Apenas licença e dados autorizados; artefacto bruto não é link público |
| GET `/exceptions` | Fila operacional / O,M | status + paginação | 200 lista ExceptionCase | Não oferecer fila global a Client |
| GET `/exceptions/{id}` | Consultar caso / O,M | UUID | 200 caso + decisões | Redigir dados sem necessidade operacional |
| POST `/exceptions/{id}/decisions` | Registar resolução / O | `{action,reason,evidenceRefs,expectedRevision}` | 201 ExceptionDecision | Acções: reject / request_data / resolve_for_reevaluation; não aceita limiares nem valores forçados; 409 evidência insuficiente |
| GET `/payments` | Consultar pagamentos simulados / C próprio; O,M | policyId, status + paginação | 200 lista PaymentOrder | Nunca mostrar conta/dados de outro titular |
| GET `/payments/{id}` | Consultar ordem / C próprio; O,M | UUID | 200 `{id,status,amountAoa,simulated,reference}` | unknown claramente distinto de failed |
| POST `/payments/{id}/reconciliations` | Reconciliar simulador / O | `{expectedRevision}` | 202 `{id,status,statusUrl}` | Não aceita status financeiro arbitrário; consulta evidência do simulador; 409 se não aplicável |
| GET `/notifications` | Caixa interna / C | Paginação | 200 lista `{id,type,message,status,createdAt}` | Próprias; não contém efeitos executáveis |

Aprovação manual chama o mesmo caso de uso transaccional que a aprovação automática: criar entitlement, reservar capital e criar PaymentOrder. Nenhuma rota aceita montante escolhido pelo cliente ou operador. Autoaprovação só se configuração de negócio autorizada; aprovação manual só depois de Q11 validada. Sem nenhuma destas autorizações, o MVP mantém pendência. Resolução de excepção apenas permite nova avaliação, não altera contrato.

## Gestão e operação

| Método e rota | Objectivo / autorização | Request | Response e sucesso | Validação / erros adicionais |
|---|---|---|---|---|
| GET `/management/portfolio` | Indicadores de carteira / M | from,to | 200 `{policyCount,capitalAoa,reservedAoa,paidAoa,blockedCount,simulated:true}` | Filtros limitados; sem expor PII desnecessária |
| GET `/management/audit` | Consultar auditoria / M | resourceType, resourceId, from,to + paginação | 200 lista AuditEntry redigida | Sem PATCH/DELETE; acesso auditado |
| POST `/management/exports` | Exportação de gestão / M | `{type:"portfolio|audit",from,to,format:"csv|json"}` | 202 `{id,status,statusUrl}` | Escopo permitido, limites e licença; sem paths arbitrários |
| GET `/management/exports/{id}` | Estado/download autorizado / M criador | UUID | 200 `{id,status,downloadUrl?,expiresAt}` | URL privada autenticada; 410 expirado; nunca artefacto público permanente |
| GET `/health` | Liveness / público | Sem body | 200 `{status:"ok"}` | Sem fornecedor/base e sem detalhes internos |
| GET `/ready` | Readiness local / operação | Sem body | 200 `{status:"ready"}` | 503 se base/migrações indisponíveis; não depende de clima ao vivo |

Exports exigem job persistido auxiliar ManagementExport na implementação caso B10 inclua exportação assíncrona; campos mínimos: id, requested_by, scope_json, status, artifact_ref, expires_at. Não é necessário antes desse consumidor. CSV neutraliza células de texto que possam ser interpretadas como fórmulas; preservar unidades e precisão em campos numéricos. Endpoints de Complaint, atribuição de roles, cancelamento, SMS e configurações avançadas ficam adiados até regras aprovadas.

## Revisão após recepção do PDF

Os contratos de negócio serão revistos por fase com RF01–RF56. Em particular: recuperação de acesso (RF01); revisão/aprovação segregada de produto (RF10); documento PDF da apólice (RF18/19); comparação de fontes (RF23/26); autorização automática de casos limpos (RF38); exportação PDF (RF48). Aprovação manual de evento não pode ser gate geral da liquidação. Ver implementation/requirements-alignment.md para lacunas e dependências. Não declarar estes contratos finais antes dessas revisões.

## Entrega Agricultor (20/11/2026)

O pedido específico de fundação acrescenta POST/GET `/api/v1/farmers` e GET `/api/v1/farmers/{id}`. A rota e os nomes JSON em inglês mantêm compatibilidade; o controlador, agregado, serviços e DTOs internos usam nomes portugueses. Este contrato implementado está documentado em [farmer-foundation](../implementation/farmer-foundation.md) e no OpenAPI executável. As restantes rotas deste documento continuam propostas. O Agricultor ainda não se liga ao utilizador previsto; essa relação exige uma decisão na entrega de identidade.

Erros da fundação agora seguem ProblemDetails, com `correlationId` e `code` nos erros de readiness, em vez do envelope legado `error`. Corpo inválido e validação de contactos devolvem 400. Esta mudança é específica da API implementada; os contratos futuros devem ser alinhados quando implementados.
