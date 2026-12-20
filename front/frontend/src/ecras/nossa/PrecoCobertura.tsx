/** N05 · Preço e cobertura: as regras comerciais por temas, com os valores em vigor já escritos. Só o Gestor altera. */
import { useState } from 'react'
import { regras as api } from '../../api/servicos'
import type { RegraSeguroResponse } from '../../api/openapi-tipos'
import { Conteudo } from '../../componentes/Estados'
import { DialogoConfirmar } from '../../componentes/Dialogo'
import { Icone, type NomeIcone } from '../../componentes/Icone'
import {
  CAPITAL_EXEMPLO, codigoNivel, erroDoCampo, errosDoConjunto, escrever, exemploPremio, GRAUS, GRUPOS, ler, REGRAS_DO_TEMA, TODAS, ZONAS,
  type Grupo, type Regra, type Tema, type Valores, type Zona,
} from '../../dominio/regrasSeguro'
import { dadosMudaram } from '../../estado/dados'
import { temPermissao, useSessao } from '../../estado/sessao'
import { usePedido } from '../../hooks/usePedido'
import { aoa, Bloco, Cabecalho, dataHora, IconeCartao, mensagemDeErro, plural, type TomCartao } from '../kit'

const TEMAS: { id: Tema; nome: string; resumo: string; icone: NomeIcone; tom: TomCartao }[] = [
  { id: 'premio', nome: 'Prémio', resumo: 'Quanto o cliente paga', icone: 'moeda', tom: 'folha' },
  { id: 'indemnizacao', nome: 'Indemnização', resumo: 'Quando e quanto se paga', icone: 'chuva', tom: 'azul' },
  { id: 'capital', nome: 'Capital', resumo: 'Quanto se segura', icone: 'balanca', tom: 'violeta' },
  { id: 'geral', nome: 'Geral', resumo: 'Venda e parcela', icone: 'calendario', tom: 'ambar' },
]

const kz = (n: number) => aoa(n, { casas: false })
const mostrar = (n: number, r: Regra) => r.interruptor ? (n === 1 ? 'sim' : 'não') : `${escrever(n)} ${r.unidade}`.trim()

export function PrecoCobertura() {
  const pedido = usePedido((s) => api.doSeguro({ signal: s }), [])
  const [tema, setTema] = useState<Tema>('premio')
  const [gravado, setGravado] = useState(false)
  // A chave muda quando muda alguma versão: o formulário recomeça com os valores acabados de gravar.
  return <div className="pilha-g">
    <Conteudo pedido={pedido}>{(l) => <Formulario key={l.map((r) => r.versao).join('-')} lista={l} tema={tema} onTema={(t) => { setTema(t); setGravado(false) }}
      onGravado={() => { setGravado(true); pedido.recarregar() }} />}</Conteudo>
    {gravado && <p className="estado" role="status">Gravado. As próximas simulações e cotações já usam os novos valores; os seguros a decorrer não mudaram.</p>}
  </div>
}

type Editor = {
  porCodigo: Map<string, RegraSeguroResponse>
  textos: Record<string, string>
  podeEditar: boolean
  escreverCampo: (codigo: string, texto: string) => void
}

function Formulario({ lista, tema, onTema, onGravado }: { lista: RegraSeguroResponse[]; tema: Tema; onTema: (t: Tema) => void; onGravado: () => void }) {
  const podeEditar = temPermissao(useSessao(), 'PodeConfigurar')
  const [textos, setTextos] = useState<Record<string, string>>(() => Object.fromEntries(lista.map((r) => [r.codigo!, escrever(r.valor ?? 0)])))
  const porCodigo = new Map(lista.map((r) => [r.codigo!, r]))
  const editor: Editor = { porCodigo, textos, podeEditar, escreverCampo: (c, t) => setTextos((a) => ({ ...a, [c]: t })) }

  const actuais: Valores = Object.fromEntries(lista.map((r) => [r.codigo!, r.valor ?? 0]))
  const existentes = TODAS.filter((r) => porCodigo.has(r.codigo))
  const erros = existentes.filter((r) => erroDoCampo(textos[r.codigo], r, porCodigo.get(r.codigo)!))
  // Um campo a meio de ser escrito conta com o valor em vigor, para os exemplos não saltarem.
  const novos: Valores = { ...actuais, ...Object.fromEntries(existentes.filter((r) => !erros.includes(r)).map((r) => [r.codigo, ler(textos[r.codigo], r.unidade)!])) }
  const mudadas = existentes.filter((r) => erros.includes(r) || novos[r.codigo] !== actuais[r.codigo])
  const conjunto = errosDoConjunto(novos)

  return <div className="pilha-g">
    <div className="faixa-regras" role="note">
      <Icone nome="escudo" tamanho={22} />
      <div><strong>As alterações só valem para os próximos seguros.</strong>
        <p>Os seguros a decorrer ficam como foram emitidos: preço, capital, tabela de indemnização, limite de aprovação e prazo de pagamento. As cotações já feitas mantêm o preço e a tabela.</p></div>
    </div>

    <div className="temas-regras" role="tablist" aria-label="Temas">
      {TEMAS.map((t) => {
        const n = REGRAS_DO_TEMA[t.id].filter((r) => mudadas.includes(r)).length
        return <button key={t.id} type="button" role="tab" aria-selected={tema === t.id} className="tema-regras" onClick={() => onTema(t.id)}>
          <IconeCartao nome={t.icone} tom={t.tom} />
          <span><strong>{t.nome}</strong><small>{n ? `${n} por gravar` : t.resumo}</small></span>
        </button>
      })}
    </div>

    {conjunto.filter((e) => e.tema === tema).map((e) => <p key={e.texto} className="estado estado-erro" role="alert">{e.texto}</p>)}
    {tema === 'indemnizacao' && <Niveis editor={editor} novos={novos} />}
    {GRUPOS[tema].map((g) => <GrupoRegras key={g.titulo} grupo={g} editor={editor} />)}
    {tema === 'premio' && <Exemplo actuais={actuais} novos={novos} />}

    {podeEditar
      ? mudadas.length > 0 && <Gravar mudadas={mudadas} comErro={erros} avisos={conjunto.map((e) => e.texto)} editor={editor} novos={novos} onGravado={onGravado}
        onDesfazer={() => setTextos(Object.fromEntries(lista.map((r) => [r.codigo!, escrever(r.valor ?? 0)])))} />
      : <p className="secundario">Só o Gestor pode alterar estes valores.</p>}
  </div>
}

function GrupoRegras({ grupo, editor }: { grupo: Grupo; editor: Editor }) {
  return <Bloco>
    <Cabecalho titulo={grupo.titulo}>{grupo.texto}</Cabecalho>
    <div className="regras-grelha">{grupo.regras.filter((r) => editor.porCodigo.has(r.codigo)).map((r) => <CampoRegra key={r.codigo} regra={r} editor={editor} />)}</div>
  </Bloco>
}

function CampoRegra({ regra, editor }: { regra: Regra; editor: Editor }) {
  const { textos, podeEditar, escreverCampo } = editor
  const r = editor.porCodigo.get(regra.codigo)!
  const texto = textos[regra.codigo]
  if (regra.interruptor) return <div className="campo">
    <span>{regra.rotulo}</span>
    <label className="regra-interruptor"><input type="checkbox" checked={texto === '1'} disabled={!podeEditar} onChange={(e) => escreverCampo(regra.codigo, e.target.checked ? '1' : '0')} />
      {texto === '1' ? 'Vendas suspensas' : 'Vendas abertas'}</label>
    <small className="secundario">{regra.ajuda}</small>
  </div>
  return <div className="campo">
    <label htmlFor={regra.codigo}>{regra.rotulo}</label>
    <EntradaRegra regra={regra} editor={editor} />
    {regra.ajuda && <small className="secundario">{regra.ajuda}</small>}
    <Inicial regra={regra} r={r} editor={editor} />
  </div>
}

function EntradaRegra({ regra, editor, nome }: { regra: Regra; editor: Editor; nome?: string }) {
  const texto = editor.textos[regra.codigo]
  const r = editor.porCodigo.get(regra.codigo)!
  const erro = erroDoCampo(texto, regra, r)
  const mudou = !erro && ler(texto, regra.unidade) !== r.valor
  return <>
    <span className={`entrada-regra${mudou ? ' mudou' : ''}${erro ? ' com-erro' : ''}`}>
      <input id={regra.codigo} aria-label={nome} inputMode="decimal" autoComplete="off" value={texto} disabled={!editor.podeEditar}
        aria-invalid={!!erro} aria-describedby={erro ? `${regra.codigo}-erro` : undefined} onChange={(e) => editor.escreverCampo(regra.codigo, e.target.value)} />
      <span>{regra.unidade}</span>
    </span>
    {erro && <small id={`${regra.codigo}-erro`} className="regra-erro" role="alert">{erro}</small>}
  </>
}

/** Mostra o valor de partida quando o valor escrito é outro, e deixa repô-lo. */
function Inicial({ regra, r, editor }: { regra: Regra; r: RegraSeguroResponse; editor: Editor }) {
  const inicial = r.valorInicial ?? r.valor ?? 0
  const diferente = ler(editor.textos[regra.codigo], regra.unidade) !== inicial
  if (!diferente && !r.alteradaEm) return null
  return <small className="secundario">
    {diferente && <>Valor inicial: {mostrar(inicial, regra)}{editor.podeEditar && <> · <button type="button" className="botao-texto" aria-label={`Repor o valor inicial de ${regra.rotulo}`} onClick={() => editor.escreverCampo(regra.codigo, escrever(inicial))}>repor</button></>}</>}
    {r.alteradaEm && <>{diferente && <br />}Alterado a {dataHora(r.alteradaEm)}{r.alteradaPor ? ` por ${r.alteradaPor}` : ''}</>}
  </small>
}

function Niveis({ editor, novos }: { editor: Editor; novos: Valores }) {
  const regra = (codigo: string) => REGRAS_DO_TEMA.indemnizacao.find((r) => r.codigo === codigo)!
  return <Bloco>
    <Cabecalho titulo="Quando e quanto se paga">
      A chuva do período compara-se com a normal do local (100 %). Estes valores também mexem no prémio: um seguro que paga mais vezes, ou paga mais, custa mais.
    </Cabecalho>
    <div className="niveis-regras">{(['SECA', 'EXCESSO'] as const).map((tipo) => <section key={tipo}>
      <h3>{tipo === 'SECA' ? 'Falta de chuva' : 'Excesso de chuva'}</h3>
      {GRAUS.map(({ grau, nome }) => {
        const limite = regra(codigoNivel(tipo, grau, 'LIMITE')), paga = regra(codigoNivel(tipo, grau, 'INDEMNIZACAO'))
        if (!editor.porCodigo.has(limite.codigo) || !editor.porCodigo.has(paga.codigo)) return null
        return <article key={grau}>
          <strong>{tipo === 'SECA' ? nome : nome.replace(/a$/, 'o')}</strong>
          <div className="campo"><label htmlFor={limite.codigo}>{tipo === 'SECA' ? 'Chove menos de' : 'Chove mais de'}</label><EntradaRegra regra={limite} editor={editor} />
            <Inicial regra={limite} r={editor.porCodigo.get(limite.codigo)!} editor={editor} /></div>
          <div className="campo"><label htmlFor={paga.codigo}>Paga</label><EntradaRegra regra={paga} editor={editor} />
            <Inicial regra={paga} r={editor.porCodigo.get(paga.codigo)!} editor={editor} /></div>
          <small className="secundario">Com {kz(CAPITAL_EXEMPLO)} de capital, recebe {kz(CAPITAL_EXEMPLO * novos[paga.codigo] / 100)}.</small>
        </article>
      })}
    </section>)}</div>
  </Bloco>
}

function Exemplo({ actuais, novos }: { actuais: Valores; novos: Valores }) {
  const [zona, setZona] = useState<Zona>('medio')
  if (novos.ENCARGO_GESTAO_PCT + novos.ENCARGO_DISTRIBUICAO_PCT + novos.ENCARGO_MARGEM_PCT >= 100) return null
  const antes = exemploPremio(CAPITAL_EXEMPLO, zona, actuais), depois = exemploPremio(CAPITAL_EXEMPLO, zona, novos)
  const linhas: [string, number, number][] = [
    ['Custo esperado das indemnizações', antes.puro, depois.puro], ['Margem de segurança', antes.seguranca, depois.seguranca],
    ['Gestão', antes.gestao, depois.gestao], ['Distribuição', antes.distribuicao, depois.distribuicao], ['Margem da seguradora', antes.margem, depois.margem],
    ['Impostos e taxas', antes.impostos, depois.impostos],
  ]
  const nota = (e: typeof antes) => !e.vende ? 'acima da taxa máxima: não se vende assim' : e.minimoAplicado ? 'aplica-se o prémio mínimo' : `${escrever(Math.round(e.taxa * 10) / 10)} % do capital`
  return <Bloco>
    <Cabecalho titulo="Exemplo do efeito no preço" accoes={
      <label className="campo"><span>Zona de exemplo</span><select value={zona} onChange={(e) => setZona(e.target.value as Zona)}>{Object.entries(ZONAS).map(([k, z]) => <option key={k} value={k}>{z.nome}</option>)}</select></label>}>
      Um seguro de {kz(CAPITAL_EXEMPLO)} numa zona inventada, com muitos anos de dados. Muda enquanto escreve. O preço real depende da chuva de cada local.
    </Cabecalho>
    <div className="tabela-rolar"><table className="tabela">
      <thead><tr><th>Parte do preço</th><th className="num">Em vigor</th><th className="num">Com as alterações</th></tr></thead>
      <tbody>{linhas.map(([nome, a, d]) => <tr key={nome}><td>{nome}</td><td className="num">{kz(a)}</td><td className="num">{kz(d)}</td></tr>)}</tbody>
      <tfoot><tr><th>O cliente paga</th>{[antes, depois].map((e, i) => <td key={i} className="num"><strong>{kz(e.aPagar)}</strong><br /><small className="secundario">{nota(e)}</small></td>)}</tr></tfoot>
    </table></div>
  </Bloco>
}

function Gravar({ mudadas, comErro, avisos, editor, novos, onGravado, onDesfazer }: {
  mudadas: Regra[]; comErro: Regra[]; avisos: string[]; editor: Editor; novos: Valores; onGravado: () => void; onDesfazer: () => void
}) {
  const [motivo, setMotivo] = useState('')
  const [documento, setDocumento] = useState('')
  const [confirmar, setConfirmar] = useState(false)
  const [ocupado, setOcupado] = useState(false)
  const [erro, setErro] = useState('')
  const impedido = comErro.length > 0 || avisos.length > 0
  async function gravar() {
    setOcupado(true); setErro('')
    try {
      await api.alterarDoSeguro({
        alteracoes: mudadas.map((r) => ({ codigo: r.codigo, valor: novos[r.codigo], versao: editor.porCodigo.get(r.codigo)!.versao })),
        motivo: motivo.trim(), referenciaDocumento: documento.trim() || null,
      })
      setConfirmar(false); dadosMudaram(); onGravado()
    } catch (x) { setConfirmar(false); setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return <Bloco className="gravar-regras">
    <Cabecalho titulo={plural(mudadas.length, 'alteração por gravar', 'alterações por gravar')} accoes={<button type="button" className="botao-texto" onClick={onDesfazer}>Desfazer tudo</button>} />
    <ul className="lista-mudancas">{mudadas.map((r) => <li key={r.codigo}><span>{r.rotulo}</span>
      <span>{mostrar(editor.porCodigo.get(r.codigo)!.valor ?? 0, r)} → <strong>{comErro.includes(r) ? 'por corrigir' : mostrar(novos[r.codigo], r)}</strong></span></li>)}</ul>
    {avisos.map((a) => <p key={a} className="estado estado-erro" role="alert">{a}</p>)}
    <div className="duas-colunas">
      <label className="campo"><span>Motivo da alteração</span><input value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label>
      <label className="campo"><span>Documento de aprovação (opcional)</span><input value={documento} onChange={(e) => setDocumento(e.target.value)} /></label>
    </div>
    <div className="linha"><button type="button" className="botao" disabled={impedido || motivo.trim().length < 5} onClick={() => setConfirmar(true)}>Gravar para os próximos seguros</button>
      {motivo.trim().length < 5 && !impedido && <small className="secundario">Escreva o motivo para poder gravar.</small>}</div>
    {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
    <DialogoConfirmar aberto={confirmar} titulo="Aplicar aos próximos seguros?" confirmar="Gravar" ocupado={ocupado} onConfirmar={gravar} onCancelar={() => setConfirmar(false)}>
      <p>{plural(mudadas.length, 'regra muda', 'regras mudam')} já nas próximas simulações e cotações. Os seguros a decorrer não mudam.</p>
    </DialogoConfirmar>
  </Bloco>
}
