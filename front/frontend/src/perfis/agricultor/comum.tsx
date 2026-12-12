import { Link } from 'react-router'
import { api } from '../../api'
import type { AvaliacaoFase, Explicacao } from '../../api/tipos'
import { usePedido } from '../../hooks/usePedido'
import { Pluviometro } from '../../componentes/Pluviometro'
import { BadgeFase } from '../../componentes/EstadoBadge'
import { data } from '../../dominio/formato'
import { useAgricultor } from './contexto'

export function useExplicacao(apoliceId: string | null | undefined) {
  return usePedido<Explicacao>(apoliceId ? (signal) => api.explicacao(apoliceId, { signal }) : null, [apoliceId])
}

/** A fase a mostrar: a que está em observação; senão a última com decisão. */
export function faseEmFoco(fases: AvaliacaoFase[]) {
  return fases.find((f) => f.estado === 'EmObservacao' && f.diasComDados > 0) ?? [...fases].reverse().find((f) => f.estado !== 'EmObservacao') ?? fases[0]
}

export function PluviometroFase({ fase, capital, encher }: { fase: AvaliacaoFase; capital: number; encher?: boolean }) {
  return (
    <div className="pluvio-fase">
      <div className="linha entre"><h3>{fase.nome}</h3><BadgeFase estado={fase.estado} /></div>
      <p className="secundario pequeno">{data(fase.dataInicio)} a {data(fase.dataFim)} · {fase.diasComDados} de {fase.diasJanela} dias com leitura</p>
      <Pluviometro milimetros={fase.diasComDados > 0 ? fase.acumuladoMm : null} gatilhoMm={fase.gatilhoMm} saidaMm={fase.saidaMm} capital={capital} pesoCapital={fase.pesoCapital} estado={fase.estado} valorApi={fase.valorCalculado} encher={encher} />
    </div>
  )
}

/** Quando o agricultor ainda não tem apólice activa, cada ecrã diz o próximo passo. */
export function SemApolice({ texto = 'Ainda não tem seguro activo.' }: { texto?: string }) {
  const { pedido } = useAgricultor()
  const temFazenda = (pedido.dados?.fazendas.length ?? 0) > 0
  return (
    <div className="estado estado-vazio">
      <h3>{texto}</h3>
      <p>{temFazenda ? 'Simule o seguro para a sua parcela: demora 2 minutos.' : 'Comece por registar a sua fazenda e as parcelas.'}</p>
      <Link className="botao" to={temFazenda ? '/agricultor/simular' : '/agricultor/fazendas'}>{temFazenda ? 'Simular seguro' : 'Registar fazenda'}</Link>
    </div>
  )
}

export const fonteLegivel = (f: string) => (f === 'Simulada' ? 'Simulada (demonstração)' : f === 'Inamet' ? 'INAMET' : f === 'Ggpen' ? 'GGPEN' : f)
