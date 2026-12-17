/**
 * Caminhos tipados a partir de docs/openapi.json: `rota('/api/v1/missoes/{id}/check-in', { id })`
 * só compila com caminhos que existem no backend (não inventar endpoints).
 */
import { CAMINHOS_API, METODOS_API, type CaminhoApi } from './openapi-tipos'

type Params<C extends string> = C extends `${string}{${infer P}}${infer Resto}` ? { [K in P | keyof Params<Resto>]: string | number } : Record<never, never>

export function rota<C extends CaminhoApi>(caminho: C, ...[params]: keyof Params<C> extends never ? [] : [Params<C>]): string {
  const valores = (params ?? {}) as Record<string, string | number>
  return caminho.replace(/\{([^}]+)\}/g, (_, nome: string) => {
    const v = valores[nome]
    if (v === undefined || v === '') throw new Error(`Falta o parâmetro "${nome}" em ${caminho}.`)
    return encodeURIComponent(String(v))
  })
}

const PADROES = CAMINHOS_API.map((c) => ({ c, re: new RegExp(`^${c.replace(/[.*+?^$()|[\]\\]/g, '\\$&').replace(/\{[^}]+\}/g, '[^/]+')}$`) }))

/** Caminhos do contrato que correspondem a um caminho concreto (sem query); os literais primeiro. */
export function caminhosDoContrato(concreto: string): CaminhoApi[] {
  const semQuery = concreto.split('?')[0]
  return PADROES.filter((p) => p.re.test(semQuery)).map((p) => p.c).sort((a, b) => a.split('{').length - b.split('{').length)
}

/** true se o método+caminho concreto existe no contrato. */
export function existeNoContrato(metodo: string, concreto: string) {
  const m = metodo.toUpperCase() as 'GET'
  return caminhosDoContrato(concreto).some((c) => METODOS_API[c].includes(m))
}
