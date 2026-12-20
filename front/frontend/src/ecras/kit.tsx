/**
 * Peças comuns dos ecrãs ligados à API: cabeçalho, lista paginada (carregar, vazio, erro, plural), etiquetas de estado,
 * faixa de pagamento simulado e etiqueta "valores ilustrativos". Mesmo estilo do protótipo (classes de estilos/*.css).
 */
import { useState, type ReactNode } from 'react'
import { Conteudo, Vazio } from '../componentes/Estados'
import { Icone, type NomeIcone } from '../componentes/Icone'
import { usePedido } from '../hooks/usePedido'
import { totalPaginas, type Pagina } from '../api/paginacao'
import { plural } from '../dominio/formato'

export { aoa, data, dataHora, mm, numero, percentagem, plural } from '../dominio/formato'
export { mensagemDeErro } from '../api/erros'

export function Cabecalho({ kicker, titulo, children, accoes }: { kicker?: string; titulo: string; children?: ReactNode; accoes?: ReactNode }) {
  return (
    <div className="nossa-tabela-cabeca">
      <div>{kicker && <p className="pagina-kicker">{kicker}</p>}<h2>{titulo}</h2>{children && <p className="secundario">{children}</p>}</div>
      {accoes}
    </div>
  )
}

export function Bloco({ children, className = '' }: { children: ReactNode; className?: string }) {
  return <section className={`bloco nossa-tabela-bloco ${className}`}>{children}</section>
}

/** Tom da etiqueta pelo nome do estado (sempre com texto, nunca só cor). */
const TONS: [RegExp, 'folha' | 'milho' | 'laterite' | 'chuva' | 'neutro', NomeIcone][] = [
  [/^(Activa|Pago|Paga|Recebida|Aprovad|Concluid|Confirmad|Valida|Emitida|Calibrada|Oficial|Saudavel|Lida|Autorizada|Decidido)/i, 'folha', 'certo'],
  [/(Pendente|AAutorizar|Aguarda|Reservada|Enviada|EmCurso|EmRevisao|Proposta|Avaliacao|Provisori|Atribuida|Rascunho|Reagendada|Parcial|Suspeita|Atrasad|Triagem|Aberto|EmAnalise|Cotada|Aceite|ProntaAEmitir|SoGrelha|Preliminar)/i, 'milho', 'relogio'],
  [/(Rejeitad|Recusad|Cancelad|Expirad|Excepcao|Falhad|Suspens|SemDados|Critic|Erro|Bloquead|Inactiv)/i, 'laterite', 'aviso'],
  [/(Ilustrativ)/i, 'chuva', 'info'],
]

export function Etiqueta({ estado, nome }: { estado?: string | null; nome?: string | null }) {
  const e = estado ?? ''
  const [, tom, icone] = TONS.find(([re]) => re.test(e)) ?? [null, 'neutro', 'info']
  return <span className={`badge badge-${tom}`}><Icone nome={icone} tamanho={16} />{nome || e || '—'}</span>
}

/** Estação medida ou virtual (série estimada, não medida). Mostra-se sempre que se nomeia uma estação. */
export function MarcaEstacao({ virtual }: { virtual?: boolean }) {
  return virtual
    ? <span className="badge badge-milho" title="Série estimada para este ponto, não medida por um aparelho"><Icone nome="info" tamanho={16} />virtual</span>
    : <span className="badge badge-folha" title="Chuva medida por um aparelho do INAMET"><Icone nome="certo" tamanho={16} />medida</span>
}

/** Para as listas que só trazem o código do local: sufixo VS (ou "VIRTUAL") é virtual; uma célula de satélite não leva marca. */
export function MarcaLocal({ codigo }: { codigo?: string | null }) {
  if (!codigo || codigo.startsWith('CHIRPS:')) return null
  return <MarcaEstacao virtual={/-VS$|VIRTUAL/i.test(codigo)} />
}

export function FaixaSimulado({ texto }: { texto?: string }) {
  return <div className="faixa faixa-pagamento" role="note"><Icone nome="moeda" tamanho={18} /> PAGAMENTO SIMULADO · {texto ?? 'nenhum dinheiro real é movimentado nesta demonstração'}</div>
}

/** Só "pago/recebido" quando o estado o diz; o resto descreve o passo real. */
export function estadoPagamentoTexto(estado?: string | null, nome?: string | null) {
  if (estado === 'Pago' || estado === 'Recebida' || estado === 'PagaSimulada') return `${nome || estado} (simulado)`
  return nome || estado || '—'
}

export function EtiquetaIlustrativa({ estado }: { estado?: string | null }) {
  if (estado !== 'Ilustrativo') return null
  return <span className="badge badge-chuva" title="Parâmetro ainda não calibrado nem aprovado pela NOSSA"><Icone nome="info" tamanho={16} />valores ilustrativos</span>
}

export function Paginacao({ pagina, total, tamanho, onMudar, singular, pluralNome }: { pagina: number; total: number; tamanho: number; onMudar: (p: number) => void; singular: string; pluralNome: string }) {
  const n = totalPaginas({ total, tamanho })
  return (
    <nav className="linha paginacao" aria-label="Paginação">
      <span className="secundario">{plural(total, singular, pluralNome)}{n > 1 && ` · página ${pagina} de ${n}`}</span>
      {n > 1 && <span className="linha">
        <button className="botao botao-sec" disabled={pagina <= 1} onClick={() => onMudar(pagina - 1)}><Icone nome="voltar" /> Anterior</button>
        <button className="botao botao-sec" disabled={pagina >= n} onClick={() => onMudar(pagina + 1)}>Seguinte <Icone nome="avancar" /></button>
      </span>}
    </nav>
  )
}

/** Lista paginada no servidor: envia sempre pagina e tamanho; carregar, erro, vazio e plural correcto. */
export function ListaPaginada<I>({ carregar, deps = [], tamanho = 20, vazio, singular, pluralNome, children }: {
  carregar: (pagina: number, tamanho: number, signal: AbortSignal) => Promise<Pagina<I>>
  deps?: unknown[]
  tamanho?: number
  vazio: { titulo: string; texto?: ReactNode }
  singular: string
  pluralNome: string
  children: (itens: I[], recarregar: () => void) => ReactNode
}) {
  const [pagina, setPagina] = useState(1)
  const pedido = usePedido((s) => carregar(pagina, tamanho, s), [pagina, tamanho, ...deps])
  return (
    <Conteudo pedido={pedido} vazio={(p) => (p.total === 0 ? <Vazio titulo={vazio.titulo}>{vazio.texto}</Vazio> : null)}>
      {(p) => <>
        {children(p.itens, pedido.recarregar)}
        <Paginacao pagina={p.pagina} total={p.total} tamanho={p.tamanho} onMudar={setPagina} singular={singular} pluralNome={pluralNome} />
      </>}
    </Conteudo>
  )
}

/** Linha de pares rótulo/valor. */
export function Campos({ itens }: { itens: [string, ReactNode][] }) {
  return <dl className="contexto">{itens.map(([k, v]) => <div key={k}><dt>{k}</dt><dd>{v ?? '—'}</dd></div>)}</dl>
}

export type TomCartao = 'folha' | 'terra' | 'azul' | 'violeta' | 'ambar' | 'coral'
export type Cartao = { rotulo: string; valor: ReactNode; nota?: ReactNode; icone: NomeIcone; tom?: TomCartao }

/** Quadrado colorido com o ícone de um cartão de valor. */
export function IconeCartao({ nome, tom = 'folha' }: { nome: NomeIcone; tom?: TomCartao }) {
  return <i className={`nossa-destaque-icone ${tom}`}><Icone nome={nome} tamanho={24} /></i>
}

/** Cartões de rótulo e valor. O ícone é obrigatório e segue o assunto do cartão; a cor nunca é a única pista. */
export function Metricas({ itens, className = 'nossa-mini-metricas' }: { itens: Cartao[]; className?: string }) {
  return <div className={className}>{itens.map((i) => <article className="cartao-valor" key={i.rotulo}>
    <IconeCartao nome={i.icone} tom={i.tom} />
    <div><span>{i.rotulo}</span><strong>{i.valor}</strong>{i.nota && <small>{i.nota}</small>}</div>
  </article>)}</div>
}

export function Separadores<K extends string>({ abas, activa, onMudar }: { abas: [K, string][]; activa: K; onMudar: (k: K) => void }) {
  return (
    <div className="separadores linha" role="tablist">
      {abas.map(([k, r]) => <button key={k} role="tab" aria-selected={activa === k} className={`botao ${activa === k ? '' : 'botao-sec'}`} onClick={() => onMudar(k)}>{r}</button>)}
    </div>
  )
}
