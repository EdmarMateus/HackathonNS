import { describe, expect, it } from 'vitest'
import { limparTexto, rotulo } from './rotulos'
import { plural } from './formato'

describe('rótulos PT', () => {
  it('nunca devolve enums crus', () => {
    for (const v of ['FuncionarioNossa', 'ConfirmarPagamentoSimulado', 'CenarioDemo', 'B2-ForaDoPrazo', 'B2-CulturaSemProduto', 'UmValorNovoQualquer']) {
      expect(rotulo(v)).not.toMatch(/^[A-Z][a-z]+[A-Z]/)
      expect(rotulo(v)).not.toContain('-ForaDo')
    }
    expect(rotulo('B2-ForaDoPrazo')).toBe('B2 · fora do prazo')
  })
  it('limpa enums dentro de texto livre', () => {
    expect(limparTexto('Cenário B2-ForaDoPrazo criado')).toBe('Cenário B2 · fora do prazo criado')
    expect(limparTexto('PR-0003 (Reclamacao) aberto')).toBe('PR-0003 (reclamação) aberto')
  })
  it('plural correcto', () => {
    expect(plural(1, 'apólice avisada', 'apólices avisadas')).toBe('1 apólice avisada')
    expect(plural(0, 'apólice avisada', 'apólices avisadas')).toBe('0 apólices avisadas')
    expect(plural(1234, 'leitura', 'leituras')).toBe('1\u00a0234 leituras')
  })
})
