import { dataHora, data as fData } from '../dominio/formato'
import type { ItemLinhaTempo } from '../api/tipos'
import { Icone, type NomeIcone } from './Icone'

const TIPO: Record<string, [NomeIcone, string]> = {
  Adesao: ['documento', 'Pedido de adesão'],
  Recusa: ['cruz', 'Pedido recusado'],
  Activacao: ['escudo', 'Cobertura activa'],
  Chuva: ['chuva', 'Leituras de chuva (INAMET)'],
  AlertaSeca: ['aviso', 'Alerta de seca (GGPEN)'],
  FaseFechada: ['certo', 'Fase fechada: índice calculado'],
  FaseSuspensa: ['pausa', 'Fase suspensa: faltam dados'],
  Decisao: ['balanca', 'Decisão'],
  Autorizacao: ['certo', 'Autorização da NOSSA'],
  Pagamento: ['moeda', 'Pagamento simulado'],
}

type Grupo = { tipo: string; itens: ItemLinhaTempo[] }

/**
 * Linha do tempo: leitura INAMET → índice → decisão → autorização → pagamento.
 * Leituras diárias seguidas juntam-se numa linha, que se abre para ver o detalhe.
 */
export function LinhaDoTempo({ itens }: { itens: ItemLinhaTempo[] }) {
  const grupos: Grupo[] = []
  for (const it of itens) {
    const ultimo = grupos[grupos.length - 1]
    if (it.tipo === 'Chuva' && ultimo?.tipo === 'Chuva') ultimo.itens.push(it)
    else grupos.push({ tipo: it.tipo, itens: [it] })
  }
  return (
    <ol className="linha-tempo">
      {grupos.map((g, i) => {
        const [icone, nome] = TIPO[g.tipo] ?? ['info', g.tipo]
        const primeiro = g.itens[0]
        return (
          <li key={i} className={`lt-${g.tipo}`}>
            <span className="lt-marca"><Icone nome={icone} tamanho={18} /></span>
            <div>
              <p className="lt-titulo"><strong>{nome}</strong> <span className="secundario pequeno">· {g.tipo === 'Chuva' && g.itens.length > 1 ? `${g.itens.length} leituras recebidas até ${fData(g.itens[g.itens.length - 1].quando)}` : `${dataHora(primeiro.quando)} · ${primeiro.fonte}`}</span></p>
              {g.itens.length === 1 ? <p>{primeiro.descricao}</p> : (
                <details><summary>Ver as {g.itens.length} leituras</summary><ul className="lt-detalhe">{g.itens.map((x, k) => <li key={k}>{x.descricao}</li>)}</ul></details>
              )}
            </div>
          </li>
        )
      })}
    </ol>
  )
}
