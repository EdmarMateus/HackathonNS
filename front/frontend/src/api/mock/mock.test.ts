// @vitest-environment happy-dom
import { beforeEach, describe, expect, it } from 'vitest'
import { _paraTestes, clientMock as api } from './index'

beforeEach(() => _paraTestes.reset())

describe('mock: cenários A, B, B2 e C de ponta a ponta', () => {
  it('A: três blocos de chuva → 230 000 AOA calculados, autorizados pela regra (limite 250 000)', async () => {
    const c = await api.criarCenario('A')
    expect(c.apolice.estado).toBe('Activa')
    expect(c.apolice.premioTotal).toBe(27_686.4)
    for (let i = 0; i < 3; i++) await api.avancarCenario('A')
    const e = await api.explicacao(c.apolice.id)
    expect(e.fases[0].acumuladoMm).toBe(74)
    expect(e.fases[1].acumuladoMm).toBe(44)
    expect(e.decisao.estado).toBe('ComIndemnizacao')
    expect(e.decisao.valor).toBe(230_000)
    expect(e.decisao.indemnizacao?.estado).toBe('Autorizada')
  })

  it('A com limite baixado: o caso aparece na fila para autorizar', async () => {
    const [p] = await api.produtos()
    const v = (await api.versoesProduto(p.id))[0]
    await api.publicarVersao(p.id, { ...v.parametros, limiteAutorizacaoAutomatica: 200_000 }, 'Teste')
    await api.criarCenario('A')
    for (let i = 0; i < 3; i++) await api.avancarCenario('A')
    const casos = await api.casos({ tipo: 'AutorizarIndemnizacao' })
    expect(casos).toHaveLength(1)
    const [ind] = await api.indemnizacoes()
    expect(ind.estado).toBe('Calculada')
    await expect(api.pagarIndemnizacaoPorId(ind.id)).rejects.toThrow(/autorizar/)
    await api.decidirCaso(casos[0].id, 'Autorizar', null)
    const pago = await api.pagarIndemnizacaoPorId(ind.id)
    expect(pago.estado).toBe('PagaSimulada')
    await expect(api.pagarIndemnizacaoPorId(ind.id)).rejects.toThrow(/segundo pagamento/)
  })

  it('B: 112 mm na floração → sem indemnização', async () => {
    const c = await api.criarCenario('B')
    for (let i = 0; i < 3; i++) await api.avancarCenario('B')
    const e = await api.explicacao(c.apolice.id)
    expect(e.fases[1].acumuladoMm).toBe(112)
    expect(e.decisao.estado).toBe('SemIndemnizacao')
    expect(e.apolice.estado).toBe('Encerrada')
  })

  it('B2: recusas com justificação', async () => {
    const cultura = await api.criarCenario('B2', 'CulturaSemProduto')
    expect(cultura.apolice.estado).toBe('Recusada')
    expect(cultura.apolice.motivoRecusa).toMatch(/Mandioca/)
    const prazo = await api.criarCenario('B2', 'ForaDoPrazo')
    expect(prazo.apolice.motivoRecusa).toMatch(/prazo/)
  })

  it('C: dados insuficientes → suspensa, nunca zero, e caso de qualidade aberto', async () => {
    const c = await api.criarCenario('C')
    for (let i = 0; i < 3; i++) await api.avancarCenario('C')
    const e = await api.explicacao(c.apolice.id)
    expect(e.fases[1].estado).toBe('SuspensaDadosInsuficientes')
    expect(e.fases[1].valorCalculado).toBeNull()
    expect(e.decisao.estado).toBe('Suspensa')
    expect((await api.casos({ tipo: 'QualidadeDados' })).length).toBe(1)
    expect((await api.missoes()).length).toBe(1)
  })

  it('cotação do mock dá os números de ouro', async () => {
    const ag = await api.criarAgricultor({ nome: 'Teste', email: 't@t.ao', nif: 'X1' })
    const f = await api.criarFazenda({ agricultorId: ag.id, nome: 'F', areaHectares: 3, localizacao: { provincia: 'Huila', municipio: 'Lubango', comuna: null, referencia: null, latitude: null, longitude: null, precisaoMetros: null, origem: null } })
    const p = await api.criarParcela({ fazendaId: f.id, nome: 'P', cultura: 'Milho', areaHectares: 2 })
    await expect(api.criarParcela({ fazendaId: f.id, nome: 'P2', cultura: 'Milho', areaHectares: 2 })).rejects.toThrow(/soma/)
    const c = await api.cotar({ parcelaId: p.id, dataSementeira: new Date().toISOString().slice(0, 10) })
    expect(c.elegivel).toBe(true)
    expect(c.premio).toMatchObject({ puro: 21_000, margem: 5_880, imposto: 806.4, total: 27_686.4 })
  })
})
