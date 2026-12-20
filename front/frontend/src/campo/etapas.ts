/**
 * Ordem das etapas da missão: uma etapa só abre quando a anterior está concluída, e o que está concluído não se repete, rectifica-se.
 * Junta o estado do servidor ao que este aparelho já registou e ainda não chegou lá, para a regra ser a mesma sem rede.
 */
import type { MissaoResponse } from '../api/openapi-tipos'
import type { OperacaoCampo } from './fila'

export type SlugEtapa = 'detalhe' | 'preparacao' | 'visita' | 'evidencias' | 'relatorio' | 'complementos'
export type EstadoEtapa = 'concluida' | 'actual' | 'bloqueada'
export type Etapa = {
  slug: SlugEtapa; nome: string; estado: EstadoEtapa; rotulo: string
  /** Concluída, mas ainda se pode corrigir. */
  rectificavel: boolean
}

export const ETAPAS: { slug: SlugEtapa; nome: string }[] = [
  { slug: 'detalhe', nome: 'Detalhe da missão' },
  { slug: 'preparacao', nome: 'Preparação da visita' },
  { slug: 'visita', nome: 'Visita de campo' },
  { slug: 'evidencias', nome: 'Evidências' },
  { slug: 'relatorio', nome: 'Relatório' },
  { slug: 'complementos', nome: 'Complementos' },
]

export const ITENS_PREPARACAO = ['Contacto confirmado', 'Acesso ao local validado', 'Colete e identificação', 'Telemóvel com bateria', 'Pacote offline da missão']
export const preparacaoCompleta = (checklist?: string[] | null) => ITENS_PREPARACAO.every((i) => checklist?.includes(i))

export const missaoActiva = (x: MissaoResponse) => x.estado === 'Atribuida' || x.estado === 'EmCurso'
/** Ainda dá trabalho ao inspector ou espera resposta: por acabar ou com complemento pedido. */
export const missaoAberta = (x: MissaoResponse) => missaoActiva(x) || (x.estado === 'Concluida' && x.estadoRelatorio === 'ComplementoPedido')

/** Situação da missão depois das operações locais, pela ordem em que foram registadas. */
function situacao(x: MissaoResponse, ops: OperacaoCampo[]) {
  const legado = x.estado === 'Concluida' && !x.estadoRelatorio // relatório pela rota antiga
  const s = {
    confirmada: x.estadoVisita === 'Confirmada',
    preparada: !!x.preparadaEm && preparacaoCompleta(x.preparacao?.checklist),
    // Sem GPS, uma verificação pode ser iniciada sem chegada; validar uma proposta exige-a sempre.
    visitada: !x.impedimento && (!!x.checkIn || (x.estado === 'EmCurso' && !x.propostaId)),
    fotos: x.evidencias ?? 0,
    rascunho: !!x.estadoRelatorio,
    entregue: legado || x.estadoRelatorio === 'Enviado' || x.estadoRelatorio === 'Aprovado' || x.estadoRelatorio === 'ComplementoPedido',
    porResponder: x.estadoRelatorio === 'ComplementoPedido',
    aprovada: legado || x.estadoRelatorio === 'Aprovado',
    dataPorEnviar: false,
  }
  for (const op of ops) {
    if (op.tipo === 'proporVisita') { s.confirmada = x.estadoVisita === 'Reagendada' && op.corpo.data === x.dataProposta; s.dataPorEnviar = true }
    else if (op.tipo === 'preparacao') s.preparada = preparacaoCompleta(op.corpo.checklist)
    else if (op.tipo === 'checkIn') s.visitada = true
    else if (op.tipo === 'iniciar') s.visitada = s.visitada || !x.propostaId
    else if (op.tipo === 'impedimento') { s.visitada = false; s.confirmada = false; s.dataPorEnviar = false }
    else if (op.tipo === 'evidencia') s.fotos++
    else if (op.tipo === 'gravarRelatorio') s.rascunho = true
    else if (op.tipo === 'enviarRelatorio') { s.entregue = true; s.porResponder = false }
  }
  return s
}

export function etapasDaMissao(x: MissaoResponse, ops: OperacaoCampo[] = []): Etapa[] {
  const s = situacao(x, ops)
  const visita = s.entregue || s.visitada
  const feitas: Record<SlugEtapa, boolean> = {
    detalhe: visita || s.confirmada,
    preparacao: visita || s.preparada,
    visita,
    evidencias: s.entregue || (s.fotos > 0 && s.rascunho),
    relatorio: s.entregue,
    complementos: s.aprovada,
  }
  const porFazer: Record<SlugEtapa, string> = {
    detalhe: s.dataPorEnviar ? 'Data por enviar' : x.estadoVisita === 'Proposta' ? 'À espera do agricultor' : x.estadoVisita === 'Reagendada' ? 'Responder à nova data'
      : x.estadoVisita === 'Recusada' || x.impedimento ? 'Propor outra data' : 'Marcar a visita',
    preparacao: 'Preparar a visita', visita: 'Registar a chegada', evidencias: 'Juntar fotografias', relatorio: 'Escrever e enviar',
    complementos: s.porResponder ? 'Complemento pedido' : 'À espera da NOSSA',
  }
  const activa = missaoActiva(x)
  const rectificavel: Record<SlugEtapa, boolean> = {
    // Depois de chegar à fazenda, a data e a preparação já não mudam nada.
    detalhe: activa && !visita, preparacao: activa && !visita,
    visita: activa && !s.entregue,
    evidencias: (activa && !s.entregue) || s.porResponder,
    relatorio: s.porResponder,
    complementos: false,
  }
  let aberta = true
  return ETAPAS.map(({ slug, nome }) => {
    const feita = aberta && feitas[slug]
    const actual = aberta && !feita && x.estado !== 'Cancelada'
    if (!feita) aberta = false
    return {
      slug, nome, estado: feita ? 'concluida' : actual ? 'actual' : 'bloqueada',
      rotulo: feita ? 'Concluída' : actual ? porFazer[slug] : x.estado === 'Cancelada' ? 'Cancelada' : 'Bloqueada', rectificavel: feita && rectificavel[slug],
    }
  })
}

/** A etapa por onde a missão continua; numa missão fechada, a última concluída. */
export const etapaActual = (etapas: Etapa[]): Etapa => etapas.find((e) => e.estado === 'actual') ?? etapas.findLast((e) => e.estado === 'concluida') ?? etapas[0]
/** O detalhe abre sempre: é a ficha da missão. */
export const podeAbrir = (e: Etapa) => e.estado !== 'bloqueada' || e.slug === 'detalhe'
/** A missão não avança sem outra pessoa: o agricultor confirma a data ou a NOSSA revê o relatório. */
export const aEsperaDeOutros = (etapas: Etapa[]) => /^À espera/.test(etapaActual(etapas).rotulo)
