import { api } from '../../api'
import type { Explicacao } from '../../api/tipos'
import { usePedido } from '../../hooks/usePedido'
import type { Carteira } from '../../dominio/indicadores'

/** Carrega a carteira inteira (a demo é pequena; explicações limitadas a 40 apólices). */
export function useCarteira(comExplicacoes = true) {
  return usePedido<Carteira>(async (signal) => {
    const o = { signal }
    const [agricultores, fazendas, parcelas, apolices, painel, indemnizacoes, casos] = await Promise.all([
      api.agricultores(o), api.fazendas(undefined, o), api.parcelas(undefined, o), api.apolices(undefined, o), api.painel(o), api.indemnizacoes(o), api.casos(undefined, o),
    ])
    const vigor = apolices.filter((a) => a.estado === 'Activa' || a.estado === 'Encerrada').slice(0, 40)
    const explicacoes: Explicacao[] = comExplicacoes ? (await Promise.all(vigor.map((a) => api.explicacao(a.id, o).catch(() => null)))).filter((e): e is Explicacao => !!e) : []
    return { agricultores, fazendas, parcelas, apolices, painel, indemnizacoes, casos, explicacoes, comAutorizacao: api.disponivel('indemnizacoes') }
  }, [comExplicacoes])
}
