import { describe, expect, it } from 'vitest'
import type { MissaoResponse } from '../api/openapi-tipos'
import { aEsperaDeOutros, etapaActual, etapasDaMissao, ITENS_PREPARACAO, podeAbrir } from './etapas'
import type { OperacaoCampo } from './fila'

const base: MissaoResponse = { id: 'm1', estado: 'Atribuida', propostaId: 'p1', evidencias: 0 }
const confirmada: MissaoResponse = { ...base, estadoVisita: 'Confirmada', dataProposta: '2026-12-22T09:00:00Z' }
const preparada: MissaoResponse = { ...confirmada, preparadaEm: '2026-12-20T09:00:00Z', preparacao: { checklist: ITENS_PREPARACAO } }
const visitada: MissaoResponse = { ...preparada, estado: 'EmCurso', checkIn: { em: '2026-12-22T09:00:00Z' } }
const enviada: MissaoResponse = { ...visitada, estado: 'Concluida', evidencias: 2, estadoRelatorio: 'Enviado' }
const actual = (x: MissaoResponse, ops: OperacaoCampo[] = []) => etapaActual(etapasDaMissao(x, ops)).slug
const etapa = (x: MissaoResponse, slug: string, ops: OperacaoCampo[] = []) => etapasDaMissao(x, ops).find((e) => e.slug === slug)!
const checkIn: OperacaoCampo = { tipo: 'checkIn', corpo: { latitude: -12.7, longitude: 15.7 } }

describe('etapas da missão', () => {
  it('abre uma etapa de cada vez', () => {
    expect(etapasDaMissao(base).map((e) => e.estado)).toEqual(['actual', 'bloqueada', 'bloqueada', 'bloqueada', 'bloqueada', 'bloqueada'])
    expect(actual(confirmada)).toBe('preparacao')
    expect(actual(preparada)).toBe('visita')
    expect(actual(visitada)).toBe('evidencias')
    expect(actual({ ...visitada, evidencias: 1, estadoRelatorio: 'Rascunho' })).toBe('relatorio')
    expect(actual(enviada)).toBe('complementos')
  })

  it('a data proposta não chega: falta o agricultor confirmar', () => {
    const x: MissaoResponse = { ...confirmada, estadoVisita: 'Proposta' }
    expect(actual(x)).toBe('detalhe')
    expect(aEsperaDeOutros(etapasDaMissao(x))).toBe(true)
    expect(actual({ ...x, estadoVisita: 'Recusada' })).toBe('detalhe')
  })

  it('não salta etapas mesmo com dados de etapas seguintes', () => {
    expect(actual({ ...preparada, preparacao: { checklist: ITENS_PREPARACAO.slice(1) } })).toBe('preparacao')
    const x: MissaoResponse = { ...visitada, estadoRelatorio: 'Rascunho' } // rascunho sem fotografias
    expect(actual(x)).toBe('evidencias')
    expect(podeAbrir(etapa(x, 'relatorio'))).toBe(false)
  })

  it('um impedimento obriga a marcar outra vez e bloqueia o resto', () => {
    expect(actual(visitada, [{ tipo: 'impedimento', corpo: { tipo: 'Acesso', descricao: 'Ponte caída' } }])).toBe('detalhe')
    const x: MissaoResponse = { ...preparada, estado: 'EmCurso', estadoVisita: null, impedimento: { tipo: 'Acesso' } }
    expect(actual(x)).toBe('detalhe')
    expect(actual({ ...x, estadoVisita: 'Confirmada' })).toBe('visita')
  })

  it('conta o que está guardado no aparelho, por ordem', () => {
    const ops: OperacaoCampo[] = [{ tipo: 'preparacao', corpo: { checklist: ITENS_PREPARACAO } }, checkIn]
    expect(actual(confirmada, ops)).toBe('evidencias')
    ops.push({ tipo: 'evidencia', ficheiro: new Blob(['x']), nome: 'a.jpg' }, { tipo: 'gravarRelatorio', corpo: {} }, { tipo: 'enviarRelatorio' })
    expect(actual(confirmada, ops)).toBe('complementos')
    const pedida: MissaoResponse = { ...confirmada, estadoVisita: 'Reagendada' }
    expect(actual(pedida, [{ tipo: 'proporVisita', corpo: { data: pedida.dataProposta } }])).toBe('preparacao')
    expect(actual(pedida, [{ tipo: 'proporVisita', corpo: { data: '2026-12-30T09:00:00Z' } }])).toBe('detalhe')
  })

  it('só uma verificação se inicia sem chegada registada', () => {
    expect(actual({ ...preparada, estado: 'EmCurso' })).toBe('visita')
    expect(actual({ ...preparada, propostaId: null, estado: 'EmCurso' })).toBe('evidencias')
  })

  it('rectifica até ao envio, e depois só o que a NOSSA pedir', () => {
    expect(etapa(preparada, 'detalhe').rectificavel).toBe(true)
    expect(etapa(visitada, 'preparacao').rectificavel).toBe(false)
    expect(etapa(visitada, 'visita').rectificavel).toBe(true)
    expect(etapasDaMissao(enviada).some((e) => e.rectificavel)).toBe(false)
    const pedido: MissaoResponse = { ...enviada, estadoRelatorio: 'ComplementoPedido' }
    expect(etapasDaMissao(pedido).filter((e) => e.rectificavel).map((e) => e.slug)).toEqual(['evidencias', 'relatorio'])
    expect(etapasDaMissao(pedido, [{ tipo: 'enviarRelatorio' }]).some((e) => e.rectificavel)).toBe(false)
  })

  it('missão aprovada ou antiga fica toda concluída; cancelada só mostra a ficha', () => {
    expect(etapasDaMissao({ ...enviada, estadoRelatorio: 'Aprovado' }).every((e) => e.estado === 'concluida')).toBe(true)
    expect(etapasDaMissao({ ...base, estado: 'Concluida' }).every((e) => e.estado === 'concluida')).toBe(true)
    const cancelada = etapasDaMissao({ ...base, estado: 'Cancelada' })
    expect(cancelada.filter(podeAbrir).map((e) => e.slug)).toEqual(['detalhe'])
  })
})
