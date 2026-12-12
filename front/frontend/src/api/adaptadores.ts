/**
 * Tradução entre os DTOs do back (CasoResponses, IndemnizacaoListaResponse,
 * ProdutoResponse, SimulacaoImpactoResponse, RegistoAuditoriaResponse) e os
 * tipos que os ecrãs usam. Assim o mock e o servidor falam a mesma língua.
 */
import type * as T from './tipos'

// ---------- Formas devolvidas pelo back (só o que usamos) ----------

type Ref = { id: string; nome: string }
export type CasoEventoB = { id: string; autor: string; perfil: string; texto: string; visivelAgricultor: boolean; tipo: string; em: string }
export type CasoB = {
  id: string; numero: string; tipo: string; tipoNome: string; estado: string; estadoNome: string; prioridade: string; origem: string
  assunto: string; descricao?: string; agricultor: Ref; apoliceId: string | null; apoliceNumero: string | null; criadoEm: string
  linhaDoTempo?: CasoEventoB[]; decisoesPossiveis?: { tipo: string; rotulo: string; exigeMotivo: boolean }[]
}
export type IndemnizacaoListaB = {
  id: string; apolice: { id: string; numero: string }; agricultor: Ref; valorCalculado: number; estado: string; estadoNome: string
  autorizadoPor: string | null; autorizadoEm: string | null; pagoEm: string | null; explicacao: string; calculadaEm: string
}
type FaseB = { nome: string; diaInicio: number; diaFim: number; pesoCapital: number; gatilhoMm: number; saidaMm: number }
export type ProdutoB = {
  id: string; versao: number; activo: boolean; taxaPremio: number; margemPercentual: number; impostoPercentual: number; capitalPorHectare: number
  prazoAdesaoDiasAposSementeira: number; minimoCoberturaDadosPercentual: number; limiteAutorizacaoAutomatica: number
  motivoAlteracao: string | null; criadoPor: string; criadoEm: string; apolicesEmVigor: number; fases: FaseB[]
}
export type ImpactoB = {
  valido: boolean; erros: string[]; aviso: string
  premioExemplo: { capital: number; actual: { total: number }; proposto: { total: number } } | null
  impactoApolices: { apoliceId: string; numero: string; valorActual: number; valorProposto: number }[]
  resumo: { apolices: number; totalActual: number; totalProposto: number } | null
}
export type AuditoriaB = { id: string; em: string; perfil: string; actor: string; accao: string; entidade: string; detalhe: string }

// ---------- Casos ----------

const TIPO_CASO: Record<string, T.TipoCaso> = {
  DadosInsuficientes: 'QualidadeDados', IndemnizacaoAcimaDoLimite: 'AutorizarIndemnizacao', Reclamacao: 'ReclamacaoAgricultor', Outro: 'ReclamacaoAgricultor',
}
const ESTADO_CASO: Record<string, T.EstadoCaso> = { Aberto: 'Aberto', EmAnalise: 'EmAnalise', AguardaInformacao: 'AguardaAgricultor', Decidido: 'Decidido', Concluido: 'Fechado' }
const AUTOR: Record<string, T.MensagemCaso['autor']> = { Agricultor: 'Agricultor', FuncionarioNossa: 'NOSSA', Inspector: 'Inspector', Sistema: 'Sistema' }

const inverso = <K extends string, V extends string>(m: Record<K, V>, v: V | undefined) => (v ? (Object.keys(m) as K[]).find((k) => m[k] === v) : undefined)

/** Filtros do ecrã → query do back. */
export function filtroCasosParaServidor(f?: T.FiltroCasos) {
  return {
    agricultorId: f?.agricultorId,
    tipo: f?.tipo === 'ReclamacaoAgricultor' ? 'Reclamacao' : inverso(TIPO_CASO, f?.tipo),
    estado: inverso(ESTADO_CASO, f?.estado),
    prioridade: f?.prioridade === 'Media' ? 'Normal' : f?.prioridade,
  }
}

export function casoDoServidor(c: CasoB): T.Caso {
  const linha = c.linhaDoTempo ?? []
  const decisao = [...linha].reverse().find((e) => e.tipo === 'Decisao')
  return {
    id: c.id,
    protocolo: c.numero,
    tipo: TIPO_CASO[c.tipo] ?? 'ReclamacaoAgricultor',
    tipoNome: c.tipoNome,
    estado: ESTADO_CASO[c.estado] ?? 'Aberto',
    prioridade: c.prioridade === 'Normal' ? 'Media' : (c.prioridade as T.Prioridade),
    titulo: c.assunto,
    descricao: c.descricao ?? '',
    agricultorId: c.agricultor.id,
    agricultorNome: c.agricultor.nome,
    apoliceId: c.apoliceId,
    numeroApolice: c.apoliceNumero,
    criadoEm: c.criadoEm,
    actualizadoEm: linha.at(-1)?.em ?? c.criadoEm,
    mensagens: linha.map((e) => ({ id: e.id, autor: AUTOR[e.perfil] ?? 'Sistema', nome: e.autor, texto: e.texto, quando: e.em, visivelAgricultor: e.visivelAgricultor })),
    decisao: decisao ? { codigo: 'Decisao', nome: decisao.texto, motivo: null, quando: decisao.em, por: decisao.autor } : null,
    decisoesPossiveis: (c.decisoesPossiveis ?? []).map((d) => ({ codigo: d.tipo, nome: d.rotulo, exigeMotivo: d.exigeMotivo })),
  }
}

// ---------- Indemnizações ----------

/** No ecrã, "a aguardar autorização" e "calculada" são o mesmo passo: calculado, por autorizar. */
export const estadoIndemnizacao = (e: string): T.EstadoIndemnizacao => (e === 'AguardaAutorizacao' ? 'Calculada' : (e as T.EstadoIndemnizacao))

type IndemnizacaoQualquer = T.Indemnizacao & { autorizadoPor?: string | null; autorizadoEm?: string | null; pagoEm?: string | null }

export function indemnizacaoDoServidor(i: IndemnizacaoQualquer): T.Indemnizacao {
  return {
    ...i,
    estado: estadoIndemnizacao(i.estado),
    autorizadaPor: i.autorizadaPor ?? i.autorizadoPor ?? null,
    autorizadaEm: i.autorizadaEm ?? i.autorizadoEm ?? null,
    pagaEm: i.pagaEm ?? i.pagoEm ?? null,
  }
}

/** A explicação (e as respostas da demo) trazem a indemnização com os nomes do back. */
export function explicacaoDoServidor(e: T.Explicacao): T.Explicacao {
  const ind = e.decisao?.indemnizacao
  return ind ? { ...e, decisao: { ...e.decisao, indemnizacao: indemnizacaoDoServidor(ind) } } : e
}

export function indemnizacaoListaDoServidor(i: IndemnizacaoListaB): T.IndemnizacaoDetalhe {
  return {
    id: i.id,
    valorCalculado: i.valorCalculado,
    estado: estadoIndemnizacao(i.estado),
    estadoNome: i.estadoNome,
    explicacao: i.explicacao,
    calculadaEm: i.calculadaEm,
    autorizadaPor: i.autorizadoPor,
    autorizadaEm: i.autorizadoEm,
    pagaEm: i.pagoEm,
    apoliceId: i.apolice.id,
    numeroApolice: i.apolice.numero,
    agricultorId: i.agricultor.id,
    agricultorNome: i.agricultor.nome,
    casoId: null,
  } as T.IndemnizacaoDetalhe
}

// ---------- Produtos e parâmetros ----------

export function versaoDoServidor(p: ProdutoB): T.VersaoProduto {
  return {
    versao: p.versao,
    publicadaEm: p.criadoEm,
    publicadaPor: p.criadoPor,
    motivo: p.motivoAlteracao ?? 'Versão inicial',
    activa: p.activo,
    apolicesNestaVersao: p.apolicesEmVigor,
    parametros: {
      taxaPremio: p.taxaPremio, margemPercentual: p.margemPercentual, impostoPercentual: p.impostoPercentual, capitalPorHectare: p.capitalPorHectare,
      prazoAdesaoDiasAposSementeira: p.prazoAdesaoDiasAposSementeira, qualidadeMinimaDados: p.minimoCoberturaDadosPercentual,
      limiteAutorizacaoAutomatica: p.limiteAutorizacaoAutomatica,
      fases: p.fases.map((f) => ({ nome: f.nome, diaInicio: f.diaInicio, diaFim: f.diaFim, pesoCapital: f.pesoCapital, gatilhoMm: f.gatilhoMm, saidaMm: f.saidaMm })),
    },
  }
}

export function parametrosParaServidor(p: T.ParametrosProduto) {
  const { qualidadeMinimaDados, ...resto } = p
  return { ...resto, minimoCoberturaDadosPercentual: qualidadeMinimaDados }
}

export function impactoDoServidor(r: ImpactoB, versaoActual: number): T.ImpactoParametros {
  return {
    capitalExemplo: r.premioExemplo?.capital ?? 0,
    premioExemploActual: r.premioExemplo?.actual.total ?? 0,
    premioExemploProposto: r.premioExemplo?.proposto.total ?? 0,
    // O back não recalcula o prémio das apólices já contratadas: só a indemnização.
    porApolice: r.impactoApolices.map((a) => ({ apoliceId: a.apoliceId, numero: a.numero, premioActual: null, premioProposto: null, indemnizacaoActual: a.valorActual, indemnizacaoProposta: a.valorProposto })),
    totalPremioActual: null,
    totalPremioProposto: null,
    totalIndemnizacaoActual: r.resumo?.totalActual ?? 0,
    totalIndemnizacaoProposta: r.resumo?.totalProposto ?? 0,
    versaoActual,
    apolicesNaVersaoActual: r.resumo?.apolices ?? r.impactoApolices.length,
    aviso: r.erros.length ? r.erros.join(' ') : r.aviso,
  }
}

export const auditoriaDoServidor = (r: AuditoriaB): T.RegistoAuditoria => ({ id: r.id, quando: r.em, quem: r.actor, perfil: r.perfil, accao: r.accao, entidade: r.entidade, detalhe: r.detalhe })
