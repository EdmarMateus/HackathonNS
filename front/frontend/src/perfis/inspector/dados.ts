import { api, ApiErro } from '../../api'
import type { Missao } from '../../api/tipos'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { definirContingencia, modoStore } from '../../estado/modo'

function activarDemonstracaoInspector() {
  if (modoStore.get().contingencia) return
  definirContingencia(true)
  dadosMudaram()
  mostrarToast({ titulo: 'Inspector em modo de demonstração', texto: 'As missões do servidor não estão disponíveis. Foram carregadas tarefas de exemplo.', tom: 'milho' })
}

function podeUsarDemonstracao(erro: unknown): erro is ApiErro {
  return erro instanceof ApiErro && (erro.naoDisponivel || erro.status === 0 || erro.status >= 500)
}

export async function carregarMissoesInspector(signal: AbortSignal): Promise<Missao[]> {
  const usarMock = modoStore.get().contingencia
  if (!usarMock && !navigator.onLine) {
    activarDemonstracaoInspector()
    return api.missoes({ signal })
  }
  try {
    return await api.missoes({ signal })
  } catch (erro) {
    if (usarMock || !podeUsarDemonstracao(erro)) throw erro
    if (!modoStore.get().contingencia) activarDemonstracaoInspector()
    return api.missoes({ signal })
  }
}

export async function carregarMissaoInspector(id: string, signal: AbortSignal): Promise<Missao | null> {
  const usarMock = modoStore.get().contingencia
  if (!usarMock && !navigator.onLine) {
    activarDemonstracaoInspector()
    const missoes = await api.missoes({ signal })
    return missoes.find((missao) => missao.id === id) ?? missoes[0] ?? null
  }
  try {
    return await api.missao(id, { signal })
  } catch (erro) {
    if (usarMock || !podeUsarDemonstracao(erro)) throw erro
    if (!modoStore.get().contingencia) activarDemonstracaoInspector()
    const missoes = await api.missoes({ signal })
    return missoes.find((missao) => missao.id === id) ?? missoes[0] ?? null
  }
}
