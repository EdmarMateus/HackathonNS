/** Última leitura boa de cada pedido de campo, em memória: sem rede, o inspector continua a ver as missões que já abriu. */
import { ApiErro } from '../api/erros'

const copias = new Map<string, unknown>()

export async function comCopia<T>(chave: string, ler: () => Promise<T>): Promise<T> {
  if (typeof navigator !== 'undefined' && navigator.onLine === false && copias.has(chave)) return copias.get(chave) as T
  try {
    const dados = await ler()
    copias.set(chave, dados)
    return dados
  } catch (e) {
    if (e instanceof ApiErro && (e.status === 0 || e.status >= 500) && copias.has(chave)) return copias.get(chave) as T
    throw e
  }
}

/** Ao sair ou mudar de utilizador. */
export const limparCopias = () => copias.clear()
