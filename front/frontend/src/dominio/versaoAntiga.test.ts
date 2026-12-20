import { describe, expect, it } from 'vitest'
import { falhouFicheiro, podeRecarregar } from './versaoAntiga'

const firefox = new TypeError('error loading dynamically imported module: https://x/assets/Seguro-CdkdRnHR.js')
function armazem() {
  const m = new Map<string, string>()
  return { getItem: (k: string) => m.get(k) ?? null, setItem: (k: string, v: string) => { m.set(k, v) } }
}

describe('ficheiros de uma versão anterior', () => {
  it('reconhece a falha nos vários browsers e não a confunde com outros erros', () => {
    for (const m of [firefox.message, 'Failed to fetch dynamically imported module: https://x/a.js', 'Importing a module script failed.', "'text/html' is not a valid JavaScript MIME type.", 'Unable to preload CSS for /assets/a.css'])
      expect(falhouFicheiro(new TypeError(m))).toBe(true)
    expect(falhouFicheiro(new TypeError("can't access property id of undefined"))).toBe(false)
    expect(falhouFicheiro(undefined)).toBe(false)
  })

  it('recarrega uma vez por ficheiro, sem ciclo', () => {
    const a = armazem()
    expect(podeRecarregar(firefox, a, 0)).toBe(true)
    expect(podeRecarregar(firefox, a, 5_000)).toBe(false)
    expect(podeRecarregar(new TypeError(firefox.message.replace('Seguro', 'Apoio')), a, 6_000)).toBe(true)
    expect(podeRecarregar(firefox, armazem(), 0)).toBe(true)
    expect(podeRecarregar(firefox, null, 0)).toBe(false)
    expect(podeRecarregar(new Error('outro'), a, 0)).toBe(false)
  })
})
