/**
 * Erros da API (ProblemDetails com `codigo` UPPER_SNAKE) → ApiErro com mensagem legível em PT-AO.
 * A mensagem do servidor (`detail`) prevalece quando existe; o mapa abaixo cobre os códigos
 * em que o ecrã precisa de dizer o que fazer a seguir.
 */

export type ErrosPorCampo = Record<string, string[]>

export type ProblemDetails = {
  status?: number
  title?: string
  detail?: string
  codigo?: string
  errors?: ErrosPorCampo
  traceId?: string
}

/** Mensagens por código estável do backend (Backend/src, docs/front/paineis.md, docs/seguranca.md). */
export const MENSAGENS_CODIGO: Record<string, string> = {
  SEPARACAO_DE_FUNCOES: 'Não pode autorizar este pagamento porque gerou ou decidiu o evento que o originou. Peça a outro gestor.',
  IDEMPOTENCY_CONFLICT: 'Este pedido já foi enviado com dados diferentes. Recarregue a página antes de tentar de novo.',
  IDEMPOTENCY_KEY_INVALIDA: 'O pedido não pôde ser identificado. Recarregue a página e tente de novo.',
  CONTACTO_INDISPONIVEL: 'O contacto só está disponível enquanto a missão está atribuída ou em curso.',
  FICHEIRO_DEMASIADO_GRANDE: 'O ficheiro passa o tamanho máximo (2 MB por fotografia).',
  FICHEIRO_GRANDE_DEMAIS: 'O ficheiro passa o tamanho máximo permitido.',
  LIMITE_ANEXOS: 'Já atingiu o máximo de 6 ficheiros neste registo.',
  ANEXOS_FECHADOS: 'Já não é possível juntar ou remover ficheiros: o relatório foi enviado ou o caso foi decidido.',
  TIPO_FICHEIRO_INVALIDO: 'Só são aceites fotografias JPG, PNG ou WebP.',
  RELATORIO_INCOMPLETO: 'Falta a causa provável, a extensão dos danos ou as observações (mínimo 20 caracteres).',
  ZONA_SEM_COBERTURA: 'A zona desta parcela ainda não tem cobertura de dados para emitir seguro.',
  ZONA_SO_GRELHA: 'A zona só tem dados de satélite; ainda não é possível emitir seguro aqui.',
  ESTACAO_FORA_DO_RAIO: 'A estação mais próxima está longe demais desta parcela.',
  REFERENCIA_INVALIDA: 'A referência não é válida (ex.: AGP-2026-00001, PAY-001).',
  CHAVE_DUPLICADA: 'Este registo já existe.',
  RENOVACAO_CONCORRENTE: 'A sessão foi renovada noutro separador. Tente de novo.',
  LIMITE_PEDIDOS: 'Demasiados pedidos seguidos. Espere um minuto e tente de novo.',
  SEM_PERMISSAO: 'O seu perfil não tem permissão para esta acção.',
  NAO_AUTENTICADO: 'A sua sessão terminou. Entre de novo.',
  NAO_ENCONTRADO: 'Não encontrámos este registo.',
}

/** Códigos em que a mensagem do front (diz o que fazer) prevalece sobre o `detail` do servidor. */
const PREFERIR_MAPA = new Set(['SEPARACAO_DE_FUNCOES', 'IDEMPOTENCY_CONFLICT', 'IDEMPOTENCY_KEY_INVALIDA', 'RENOVACAO_CONCORRENTE', 'LIMITE_PEDIDOS', 'NAO_AUTENTICADO'])

const POR_ESTADO:Record<number, string> = {
  400: 'O pedido tem dados inválidos.',
  401: 'A sua sessão terminou. Entre de novo.',
  403: 'O seu perfil não tem permissão para esta acção.',
  404: 'Não encontrámos este registo.',
  409: 'O registo mudou entretanto. Recarregue e tente de novo.',
  410: 'Esta funcionalidade está desligada no servidor.',
  413: 'O ficheiro ou o pedido é grande demais.',
  422: 'O pedido não cumpre uma regra de negócio.',
  429: 'Demasiados pedidos seguidos. Espere um minuto e tente de novo.',
}

export class ApiErro extends Error {
  readonly status: number
  readonly codigo: string | null
  readonly erros: ErrosPorCampo
  readonly detalheServidor: string | null

  constructor(status: number, mensagem: string, extra: { codigo?: string | null; erros?: ErrosPorCampo; detalhe?: string | null } = {}) {
    super(mensagem)
    this.name = 'ApiErro'
    this.status = status
    this.codigo = extra.codigo ?? null
    this.erros = extra.erros ?? {}
    this.detalheServidor = extra.detalhe ?? null
  }

  /** O endpoint não existe neste servidor. */
  get naoDisponivel() {
    return this.status === 404 || this.status === 405 || this.status === 501
  }
  get semSessao() { return this.status === 401 }
  get proibido() { return this.status === 403 }
  get separacaoDeFuncoes() { return this.codigo === 'SEPARACAO_DE_FUNCOES' }
  get conflitoIdempotencia() { return this.codigo === 'IDEMPOTENCY_CONFLICT' }
  /** Falha de rede ou servidor a dormir: nada foi alterado. */
  get semLigacao() { return this.status === 0 }
}

/** Constrói o ApiErro de uma resposta não-OK (lê ProblemDetails se houver). */
export async function erroDaResposta(r: Response): Promise<ApiErro> {
  let p: ProblemDetails = {}
  try {
    const texto = await r.text()
    if (texto) p = JSON.parse(texto) as ProblemDetails
  } catch {
    /* corpo não-JSON: fica a mensagem por estado */
  }
  const codigo = typeof p.codigo === 'string' ? p.codigo : null
  const validacao = p.errors ? Object.values(p.errors).flat().join(' ') : ''
  const doMapa = codigo ? MENSAGENS_CODIGO[codigo] ?? null : null
  const mensagem = (codigo && PREFERIR_MAPA.has(codigo) ? doMapa : null)
    ?? p.detail
    ?? (validacao || null)
    ?? doMapa
    ?? p.title
    ?? POR_ESTADO[r.status]
    ?? `O servidor respondeu ${r.status}.`
  return new ApiErro(r.status, mensagem, { codigo, erros: p.errors, detalhe: p.detail ?? null })
}

/** Mensagem para mostrar ao utilizador, qualquer que seja o erro. */
export function mensagemDeErro(e: unknown, omissao = 'Não foi possível concluir. Tente de novo.') {
  if (e instanceof ApiErro) return e.message
  if (e instanceof DOMException && e.name === 'AbortError') return ''
  return omissao
}
