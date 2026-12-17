import { describe, expect, it } from 'vitest'
import { errosDoServidor, validarRegisto, CAMPOS_REGISTO } from './validacao'

const ok = { nomeCompleto: 'Ana Muteba', email: 'ana@exemplo.ao', palavraPasse: 'chuva-no-planalto', nif: '005123456LA041', telefone: '' }

describe('validação do registo', () => {
  it('aceita dados válidos (telefone opcional)', () => {
    expect(Object.values(validarRegisto(ok)).filter(Boolean)).toEqual([])
  })
  it('explica cada campo em falta ou inválido', () => {
    const e = validarRegisto({ nomeCompleto: '', email: 'ana@', palavraPasse: 'curta', nif: '12 34', telefone: '12' })
    expect(e.nomeCompleto).toMatch(/nome completo/)
    expect(e.email).toMatch(/não parece válido/)
    expect(e.palavraPasse).toMatch(/pelo menos 10 caracteres \(tem 5\)/)
    expect(e.nif).toMatch(/letras e números/)
    expect(e.telefone).toMatch(/9 dígitos/)
  })
  it('mapeia ProblemDetails.errors da API para os campos, em PT-AO', () => {
    const e = errosDoServidor({ erros: { Nif: ['The Nif field is required.'], nomeCompleto: ['Indique o nome completo (2 a 120 caracteres).'], Outro: ['x'] } }, CAMPOS_REGISTO)
    expect(e).toEqual({ nif: 'Campo obrigatório.', nomeCompleto: 'Indique o nome completo (2 a 120 caracteres).' })
  })
})
