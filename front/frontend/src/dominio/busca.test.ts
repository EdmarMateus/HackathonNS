import { describe, expect, it } from 'vitest'
import { contemTexto } from './busca'

describe('contemTexto', () => {
  it('ignora acentos, maiúsculas e espaços a mais', () => {
    expect(contemTexto('  JOAO ', ['João Cassule', 'joao@nossa.ao'])).toBe(true)
    expect(contemTexto('', ['João'])).toBe(true)
  })
  it('exige todas as palavras, em qualquer campo', () => {
    expect(contemTexto('inspector maria', ['Maria Luz', null, 'Inspector'])).toBe(true)
    expect(contemTexto('maria gestor', ['Maria Luz', undefined, 'Inspector'])).toBe(false)
  })
})
