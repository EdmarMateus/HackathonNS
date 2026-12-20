/** Peças partilhadas pelos ecrãs da NOSSA: acções com erro, janela modal, busca e filtros. */
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Vazio } from '../../componentes/Estados'
import { PROVINCIAS_MVP_OPCOES } from '../../dominio/mvp'
import { Icone } from '../../componentes/Icone'
import { Paginado } from '../../componentes/Paginar'
import { dadosMudaram } from '../../estado/dados'
import { mensagemDeErro, numero, plural } from '../kit'

export function useAccao() {
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  async function correr(f: () => Promise<unknown>, depois?: () => void) {
    setErro(''); setOcupado(true)
    try { await f(); depois?.(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return { erro, ocupado, correr, setErro }
}
export const Erro = ({ texto }: { texto: string }) => (texto ? <p className="estado estado-erro" role="alert">{texto}</p> : null)

/** Janela modal nativa: o browser prende o foco, Esc fecha e o foco volta ao botão que a abriu. */
export function JanelaModal({ tituloId, onFechar, children }: { tituloId: string; onFechar: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const d = ref.current
    d?.showModal()
    return () => d?.close()
  }, [])
  return <dialog ref={ref} className="nossa-modal" aria-labelledby={tituloId} onCancel={(e) => { e.preventDefault(); onFechar() }} onMouseDown={(e) => { if (e.target === e.currentTarget) onFechar() }}>{children}</dialog>
}

export type FiltroLista = { nome: string; todos: string; valor: string; opcoes: (string | { valor: string; nome: string })[]; onMudar: (v: string) => void }
export const opcoesDe = (valores: (string | null | undefined)[]) => [...new Set(valores.filter((v): v is string => !!v))].sort((a, b) => a.localeCompare(b, 'pt'))

/** Caixa de pesquisa e selectores; serve listas filtradas no ecrã ou no servidor. */
export function BarraFiltros({ rotulo, texto, onTexto, filtros }: { rotulo: string; texto: string; onTexto: (v: string) => void; filtros: FiltroLista[] }) {
  return <div className="relatorios-ferramentas">
    <label className="avisos-pesquisa"><Icone nome="lupa" tamanho={18} /><span className="sr-only">{rotulo}</span><input type="search" value={texto} onChange={(e) => onTexto(e.target.value)} placeholder={rotulo} /></label>
    {filtros.map((f) => <label className="avisos-tipo" key={f.nome}><span className="sr-only">{f.nome}</span><select value={f.valor} onChange={(e) => f.onMudar(e.target.value)}><option value="">{f.todos}</option>{f.opcoes.map((o) => (typeof o === 'string' ? { valor: o, nome: o } : o)).map((o) => <option key={o.valor} value={o.valor}>{o.nome}</option>)}</select></label>)}
  </div>
}

/** Busca, estado e província das listas paginadas no servidor. A busca espera 280 ms para não pedir a cada tecla. */
export function useFiltrosServidor(estados: { valor: string; nome: string }[], estadoFixo?: string) {
  const [texto, setTexto] = useState('')
  const [q, setQ] = useState('')
  const [estado, setEstado] = useState('')
  const [provincia, setProvincia] = useState('')
  useEffect(() => {
    const t = window.setTimeout(() => setQ(texto.trim()), 280)
    return () => window.clearTimeout(t)
  }, [texto])
  const selectores: FiltroLista[] = [
    ...(estadoFixo ? [] : [{ nome: 'Filtrar por estado', todos: 'Todos os estados', valor: estado, opcoes: estados, onMudar: setEstado }]),
    { nome: 'Filtrar por província', todos: 'Todas as províncias', valor: provincia, opcoes: PROVINCIAS_MVP_OPCOES.map((p) => ({ valor: p.codigo, nome: p.nome })), onMudar: setProvincia },
  ]
  const filtros = { estado: estadoFixo ?? (estado || undefined), provincia: provincia || undefined, q: q || undefined }
  return {
    filtros,
    /** Muda com os filtros: usada como key, leva a lista de volta à página 1. */
    chave: JSON.stringify(filtros),
    barra: { texto, onTexto: setTexto, filtros: selectores },
    vazio: (titulo: string) => (q || estado || provincia ? { titulo: 'Nenhum resultado', texto: 'Experimente outra palavra ou outro filtro.' } : { titulo }),
  }
}

/** Lista já carregada, com busca e filtros no ecrã, com a contagem de resultados e o estado vazio. */
export function ListaFiltrada<I>({ rotulo, texto, onTexto, filtros, itens, total, singular, pluralNome, children }: {
  rotulo: string; texto: string; onTexto: (v: string) => void; filtros: FiltroLista[]; itens: I[]; total: number; singular: string; pluralNome: string; children: (visiveis: I[]) => ReactNode
}) {
  const filtrado = !!texto.trim() || filtros.some((f) => f.valor)
  const limpar = () => { onTexto(''); filtros.forEach((f) => f.onMudar('')) }
  return <>
    <BarraFiltros rotulo={rotulo} texto={texto} onTexto={onTexto} filtros={filtros} />
    <p className="secundario pequeno" role="status">{plural(itens.length, singular, pluralNome)}{filtrado && ` de ${numero(total)}`}</p>
    {itens.length === 0
      ? <div className="avisos-sem-resultados"><Vazio titulo="Nenhum resultado">Experimente outra palavra ou outro filtro.</Vazio><button type="button" className="botao botao-sec" onClick={limpar}>Limpar filtros</button></div>
      : <Paginado key={[texto, ...filtros.map((f) => f.valor)].join('|')} lista={itens}>{children}</Paginado>}
  </>
}
