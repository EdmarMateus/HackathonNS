import type { Api } from './contrato'
import { clientReal } from './client'
import { clientMock } from './mock'
import { modoStore } from '../estado/modo'

/**
 * `api` decide em cada chamada entre servidor e mock, para o interruptor
 * "Modo contingência" ter efeito imediato sem recarregar a página.
 */
export const api: Api = new Proxy({} as Api, {
  get(_alvo, prop: keyof Api) {
    const alvo = modoStore.get().contingencia ? clientMock : clientReal
    const v = alvo[prop]
    return typeof v === 'function' ? (v as (...a: unknown[]) => unknown).bind(alvo) : v
  },
})

export { ApiErro, acordarServidor, BASE_URL } from './http'
export type { Api, FuncaoOpcional } from './contrato'
export type * from './tipos'
