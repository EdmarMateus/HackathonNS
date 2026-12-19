import { describe, expect, it } from 'vitest'
import { ApiErro } from '../api/erros'
import { armazemMemoria, criarFila, validarEvidencia, type ItemFila } from './fila'

const erro = (status: number) => new ApiErro(status, 'x')

describe('fila de campo', () => {
  it('reenvia com a mesma Idempotency-Key em todas as tentativas', async () => {
    const chaves: string[] = []
    let falhar = true
    const fila = criarFila(armazemMemoria(), async (i: ItemFila) => { chaves.push(i.chave); if (falhar) throw erro(503) })
    await fila.enfileirar('m1', { tipo: 'checkIn', corpo: { latitude: -12.7, longitude: 15.7 } })
    expect((await fila.reenviarPendentes()).falharam).toBe(1)
    expect((await fila.listar())[0].estado).toBe('pendente')
    falhar = false
    expect((await fila.reenviarPendentes()).enviadas).toBe(1)
    expect(chaves).toHaveLength(2)
    expect(chaves[0]).toBe(chaves[1])
    expect(await fila.listar()).toHaveLength(0)
  })

  it('envia item a item por ordem e marca 4xx como rejeitada sem a repetir', async () => {
    const ordem: string[] = []
    const fila = criarFila(armazemMemoria(), async (i: ItemFila) => { ordem.push(i.tipo); if (i.tipo === 'preparacao') throw erro(422) })
    await fila.enfileirar('m1', { tipo: 'proporVisita', corpo: { data: '2026-12-20T09:00:00Z' } })
    await new Promise((r) => setTimeout(r, 2))
    await fila.enfileirar('m1', { tipo: 'preparacao', corpo: { checklist: [] } })
    await new Promise((r) => setTimeout(r, 2))
    await fila.enfileirar('m1', { tipo: 'enviarRelatorio' })
    const r = await fila.reenviarPendentes()
    expect(ordem).toEqual(['proporVisita', 'preparacao', 'enviarRelatorio'])
    expect(r).toEqual({ enviadas: 2, falharam: 1 })
    const resto = await fila.listar()
    expect(resto.map((i) => i.estado)).toEqual(['rejeitada'])
    await fila.reenviarPendentes()
    expect(ordem).toHaveLength(3)
  })

  it('pára a volta ao primeiro 429 (limite de uploads)', async () => {
    let n = 0
    const fila = criarFila(armazemMemoria(), async () => { n++; throw erro(429) })
    for (let k = 0; k < 3; k++) await fila.enfileirar('m1', { tipo: 'evidencia', ficheiro: new Blob(['x'], { type: 'image/jpeg' }), nome: `f${k}.jpg` })
    await fila.reenviarPendentes()
    expect(n).toBe(1)
    expect((await fila.listar()).every((i) => i.estado === 'pendente')).toBe(true)
  })

  it('o relatório não segue antes do rascunho e das fotografias da mesma missão', async () => {
    const ordem: string[] = []
    let rede = false
    const fila = criarFila(armazemMemoria(), async (i) => { if (!rede) throw erro(503); ordem.push(`${i.missaoId}:${i.tipo}`) })
    const pausa = () => new Promise((r) => setTimeout(r, 2))
    await fila.enfileirar('m1', { tipo: 'gravarRelatorio', corpo: { observacoes: 'antigo' } }); await pausa()
    await fila.enfileirar('m1', { tipo: 'gravarRelatorio', corpo: { observacoes: 'novo' } }); await pausa()
    await fila.enfileirar('m1', { tipo: 'enviarRelatorio' }); await pausa()
    await fila.enfileirar('m2', { tipo: 'iniciar' })
    // Só o rascunho mais recente fica: o antigo não pode chegar depois e apagá-lo.
    expect((await fila.listar()).map((i) => i.tipo)).toEqual(['gravarRelatorio', 'enviarRelatorio', 'iniciar'])
    await fila.reenviarPendentes()
    expect((await fila.listar()).find((i) => i.tipo === 'enviarRelatorio')!.tentativas).toBe(0)
    rede = true
    await fila.reenviarPendentes()
    expect(ordem).toEqual(['m1:gravarRelatorio', 'm1:enviarRelatorio', 'm2:iniciar'])
  })

  it('valida tipo, tamanho e máximo por missão antes de pôr na fila', () => {
    expect(validarEvidencia({ size: 10, type: 'application/pdf' }, 0)).toMatch(/JPG/)
    expect(validarEvidencia({ size: 3 * 1024 * 1024, type: 'image/png' }, 0)).toMatch(/2 MB/)
    expect(validarEvidencia({ size: 10, type: 'image/webp' }, 6)).toMatch(/máximo/)
    expect(validarEvidencia({ size: 10, type: 'image/jpeg' }, 5)).toBeNull()
  })
})
