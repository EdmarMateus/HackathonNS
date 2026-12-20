/**
 * Fila offline-first do Inspector. Cada escrita de campo ganha UMA Idempotency-Key quando é criada e guarda-a com a
 * operação: reenviar depois de uma falha (rede, 5xx, 429) usa a mesma chave, por isso o servidor nunca aplica duas vezes.
 * Persistência em IndexedDB (sobrevive a recarregar a página); nos testes usa-se o armazém em memória.
 * Reenvio item a item, por ordem de criação: um 4xx (excepto 408/429) marca a operação como rejeitada e não volta a ser
 * tentada sozinha (o inspector vê o motivo e decide); um 429 pára a volta para respeitar o limite de uploads.
 */
import { ApiErro } from '../api/erros'
import { novaChaveIdempotencia } from '../api/idempotencia'
import { campo } from '../api/servicos'
import type { CheckInRequest, ImpedimentoVisitaRequest, PreparacaoVisitaRequest, ProporVisitaRequest, RelatorioMissaoV2Request } from '../api/openapi-tipos'

/** Limites do servidor (Campo:AnexoMaxBytes, AnexosMaxPorRecurso; política "uploads": 20 por minuto). */
export const LIMITES_CAMPO = { anexoMaxBytes: 2 * 1024 * 1024, anexosPorRecurso: 6, pedidoMaxBytes: 8 * 1024 * 1024, uploadsPorMinuto: 20, tipos: ['image/jpeg', 'image/png', 'image/webp'] }

export type OperacaoCampo =
  | { tipo: 'proporVisita'; corpo: ProporVisitaRequest }
  | { tipo: 'preparacao'; corpo: PreparacaoVisitaRequest }
  | { tipo: 'checkIn'; corpo: CheckInRequest }
  | { tipo: 'iniciar' }
  | { tipo: 'impedimento'; corpo: ImpedimentoVisitaRequest }
  | { tipo: 'evidencia'; ficheiro: Blob; nome: string; legenda?: string; capturadoEm?: string; latitude?: number; longitude?: number }
  | { tipo: 'gravarRelatorio'; corpo: RelatorioMissaoV2Request }
  | { tipo: 'enviarRelatorio' }

export type EstadoItem = 'pendente' | 'a-enviar' | 'rejeitada'
export type ItemFila = OperacaoCampo & { id: string; missaoId: string; chave: string; criadaEm: string; tentativas: number; estado: EstadoItem; erro?: string; ultimaTentativa?: string }

export interface ArmazemFila {
  todos(): Promise<ItemFila[]>
  gravar(i: ItemFila): Promise<void>
  apagar(id: string): Promise<void>
}

export const ROTULO_OPERACAO: Record<OperacaoCampo['tipo'], string> = {
  proporVisita: 'Proposta de data de visita', preparacao: 'Preparação da visita', checkIn: 'Chegada ao local',
  iniciar: 'Início da visita', impedimento: 'Impedimento da visita',
  evidencia: 'Fotografia', gravarRelatorio: 'Rascunho do relatório', enviarRelatorio: 'Envio do relatório',
}

/** Valida antes de pôr na fila: falha cedo, sem gastar a quota de uploads. */
export function validarEvidencia(f: { size: number; type: string }, jaNaMissao: number): string | null {
  if (!LIMITES_CAMPO.tipos.includes(f.type)) return 'Só fotografias JPG, PNG ou WebP.'
  if (f.size > LIMITES_CAMPO.anexoMaxBytes) return 'A fotografia passa de 2 MB. Reduza a resolução e tente de novo.'
  if (jaNaMissao >= LIMITES_CAMPO.anexosPorRecurso) return `Esta missão já tem ${LIMITES_CAMPO.anexosPorRecurso} fotografias (o máximo).`
  return null
}

/** As câmaras passam facilmente dos 2 MB: reduz para 2000 px em JPEG. Se não conseguir, fica o original e a validação explica. */
export async function reduzirFotografia(f: File): Promise<Blob> {
  if (f.size <= LIMITES_CAMPO.anexoMaxBytes || !LIMITES_CAMPO.tipos.includes(f.type)) return f
  try {
    const img = await createImageBitmap(f)
    const escala = Math.min(1, 2000 / Math.max(img.width, img.height))
    const tela = document.createElement('canvas')
    tela.width = Math.round(img.width * escala); tela.height = Math.round(img.height * escala)
    tela.getContext('2d')!.drawImage(img, 0, 0, tela.width, tela.height)
    return await new Promise<Blob>((ok) => tela.toBlob((b) => ok(b ?? f), 'image/jpeg', 0.85))
  } catch { return f }
}

export function criarFila(armazem: ArmazemFila, enviar: (i: ItemFila) => Promise<unknown> = enviarItem) {
  const ouvintes = new Set<() => void>()
  const ouvintesEnvio = new Set<(i: ItemFila) => void>()
  const avisar = () => ouvintes.forEach((f) => f())
  let aCorrer = false

  async function listar() {
    return (await armazem.todos()).sort((a, b) => a.criadaEm.localeCompare(b.criadaEm))
  }

  async function enfileirar(missaoId: string, op: OperacaoCampo): Promise<ItemFila> {
    const item = { ...op, id: novaChaveIdempotencia('fila'), missaoId, chave: novaChaveIdempotencia(op.tipo), criadaEm: new Date().toISOString(), tentativas: 0, estado: 'pendente' } as ItemFila
    // Uma versão mais recente substitui a que ainda não seguiu; senão a antiga podia chegar depois e apagar a nova.
    if (op.tipo !== 'evidencia' && op.tipo !== 'impedimento')
      for (const i of await armazem.todos()) if (i.missaoId === missaoId && i.tipo === op.tipo && i.estado !== 'a-enviar') await armazem.apagar(i.id)
    await armazem.gravar(item); avisar()
    return item
  }

  /** Tenta um item; devolve 'enviada', 'pendente' (tentar mais tarde), 'rejeitada' ou 'limite' (429: parar a volta). */
  async function tentar(item: ItemFila): Promise<'enviada' | 'pendente' | 'rejeitada' | 'limite'> {
    const emCurso: ItemFila = { ...item, estado: 'a-enviar', tentativas: item.tentativas + 1, ultimaTentativa: new Date().toISOString() }
    await armazem.gravar(emCurso); avisar()
    try {
      await enviar(emCurso) // mesma chave em todas as tentativas
      ouvintesEnvio.forEach((f) => f(emCurso))
      await armazem.apagar(item.id); avisar()
      return 'enviada'
    } catch (e) {
      const repetivel = !(e instanceof ApiErro) || e.status === 0 || e.status === 408 || e.status === 429 || e.status >= 500
      const final: ItemFila = { ...emCurso, estado: repetivel ? 'pendente' : 'rejeitada', erro: e instanceof Error ? e.message : 'Falha desconhecida.' }
      await armazem.gravar(final); avisar()
      if (e instanceof ApiErro && e.status === 429) return 'limite'
      return repetivel ? 'pendente' : 'rejeitada'
    }
  }

  /** Reenvia os pendentes, um de cada vez, por ordem. Pára ao primeiro 429 ou sem rede. */
  async function reenviarPendentes() {
    if (aCorrer) return { enviadas: 0, falharam: 0 }
    aCorrer = true
    let enviadas = 0, falharam = 0
    // A ordem importa dentro da missão: o que falhou por rede trava o que vem depois; um rascunho recusado trava só o envio do relatório.
    const presas = new Set<string>(), semRascunho = new Set<string>()
    try {
      for (const item of await listar()) {
        if (item.estado === 'rejeitada') { if (item.tipo === 'gravarRelatorio') semRascunho.add(item.missaoId); continue }
        if (presas.has(item.missaoId) || (item.tipo === 'enviarRelatorio' && semRascunho.has(item.missaoId))) { falharam++; continue }
        const r = await tentar(item)
        if (r === 'enviada') enviadas++
        else {
          falharam++
          if (r !== 'rejeitada') presas.add(item.missaoId)
          else if (item.tipo === 'gravarRelatorio') semRascunho.add(item.missaoId)
          if (r === 'limite' || (r === 'pendente' && typeof navigator !== 'undefined' && navigator.onLine === false)) break }
      }
    } finally { aCorrer = false }
    return { enviadas, falharam }
  }

  async function descartar(id: string) { await armazem.apagar(id); avisar() }
  /** Devolve uma operação rejeitada à fila (por ex., depois de corrigir os dados no servidor); mantém a chave. */
  async function repor(id: string) {
    const i = (await armazem.todos()).find((x) => x.id === id)
    if (i) { await armazem.gravar({ ...i, estado: 'pendente', erro: undefined }); avisar() }
  }

  function ouvir(f: () => void) { ouvintes.add(f); return () => { ouvintes.delete(f) } }
  /** Avisa quando o servidor aceita uma operação, antes de ela sair da fila. */
  function ouvirEnvios(f: (i: ItemFila) => void) { ouvintesEnvio.add(f); return () => { ouvintesEnvio.delete(f) } }
  return { listar, enfileirar, tentar, reenviarPendentes, descartar, repor, ouvir, ouvirEnvios }
}

export async function enviarItem(i: ItemFila): Promise<unknown> {
  switch (i.tipo) {
    case 'proporVisita': return campo.proporVisita(i.missaoId, i.corpo, i.chave)
    case 'preparacao': return campo.preparacao(i.missaoId, i.corpo, i.chave)
    case 'checkIn': return campo.checkIn(i.missaoId, i.corpo, i.chave)
    case 'iniciar': return campo.iniciar(i.missaoId, i.chave)
    case 'impedimento': return campo.impedimento(i.missaoId, i.corpo, i.chave)
    case 'gravarRelatorio': return campo.gravarRelatorio(i.missaoId, i.corpo, i.chave)
    case 'enviarRelatorio': return campo.enviarRelatorio(i.missaoId, i.chave)
    case 'evidencia': {
      const fd = new FormData()
      fd.append('ficheiro', i.ficheiro, i.nome)
      if (i.legenda) fd.append('legenda', i.legenda)
      if (i.capturadoEm) fd.append('capturadoEm', i.capturadoEm)
      if (i.latitude != null) fd.append('latitude', String(i.latitude))
      if (i.longitude != null) fd.append('longitude', String(i.longitude))
      return campo.enviarEvidencia(i.missaoId, fd, i.chave)
    }
  }
}

// ---------- Armazéns ----------
export function armazemMemoria(): ArmazemFila {
  const m = new Map<string, ItemFila>()
  return { todos: async () => [...m.values()], gravar: async (i) => { m.set(i.id, i) }, apagar: async (id) => { m.delete(id) } }
}

export function armazemIndexedDb(nome = 'cadelabs-campo', loja = 'fila'): ArmazemFila {
  let db: Promise<IDBDatabase> | null = null
  const abrir = () => (db ??= new Promise((ok, falha) => {
    const r = indexedDB.open(nome, 1)
    r.onupgradeneeded = () => { r.result.createObjectStore(loja, { keyPath: 'id' }) }
    r.onsuccess = () => ok(r.result)
    r.onerror = () => falha(r.error)
  }))
  const pedido = <T>(modo: IDBTransactionMode, f: (s: IDBObjectStore) => IDBRequest<T>) => abrir().then((d) => new Promise<T>((ok, falha) => {
    const r = f(d.transaction(loja, modo).objectStore(loja))
    r.onsuccess = () => ok(r.result)
    r.onerror = () => falha(r.error)
  }))
  return {
    todos: () => pedido<ItemFila[]>('readonly', (s) => s.getAll() as IDBRequest<ItemFila[]>),
    gravar: async (i) => { await pedido('readwrite', (s) => s.put(i)) },
    apagar: async (id) => { await pedido('readwrite', (s) => s.delete(id)) },
  }
}

/** Fila do browser (uma por separador; o IndexedDB é partilhado). Sem IndexedDB (modo privado antigo): memória. */
export const filaCampo = criarFila(typeof indexedDB !== 'undefined' ? armazemIndexedDb() : armazemMemoria())
