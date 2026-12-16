import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { api, ApiErro } from '../../api'
import type { Apolice } from '../../api/tipos'
import { Carregando, Erro } from '../../componentes/Estados'
import { FaixaPagamentoSimulado } from '../../componentes/Global'
import { Icone } from '../../componentes/Icone'
import { BadgeApolice } from '../../componentes/EstadoBadge'
import { AvisoRiscoBase, Formula, ValorMonetario } from '../../componentes/Texto'
import { usePedido } from '../../hooks/usePedido'
import { armazenamento } from '../../estado/store'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { aoa, data, mm, numero, percentagem } from '../../dominio/formato'
import { useAgricultor } from './contexto'
import { CHAVE_RASCUNHO, type Rascunho } from './Simular'
import { lerNumero } from '../../componentes/Campo'

/** Secção independente de pagamentos: lista apenas prémios ainda por pagar. */
export function Pagamentos() {
  const { pedido } = useAgricultor()
  if (pedido.erro && !pedido.dados) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!pedido.dados) return <Carregando />
  const pendentes = pedido.dados.apolices.filter((a) => a.estado === 'AguardaPagamento')

  return (
    <div className="pilha-g">
      <header className="pagina-topo">
        <div>
          <p className="pagina-kicker">PAGAMENTO SIMULADO</p>
          <p className="secundario">Consulte os prémios pendentes e escolha o pagamento que quer concluir.</p>
        </div>
      </header>
      {pendentes.length ? (
        <ul className="lista-cartoes">
          {pendentes.map((a) => {
            const parcela = pedido.dados!.parcelas.find((p) => p.id === a.parcelaId)
            const fazenda = pedido.dados!.fazendas.find((f) => f.id === parcela?.fazendaId)
            return <li key={a.id}>
              <Link to={`/agricultor/pagar/${a.id}`} className="item-lista">
                <span className="pagamento-resumo">
                  <span className="linha"><strong>Prémio · Apólice {a.numero}</strong><BadgeApolice estado={a.estado} /></span>
                  <span className="secundario">{fazenda?.nome ?? 'Fazenda'} · {parcela?.nome ?? 'Parcela'}</span>
                  <strong className="valor">{aoa(a.premioTotal)}</strong>
                </span>
                <span className="botao">Pagar prémio <Icone nome="avancar" /></span>
              </Link>
            </li>
          })}
        </ul>
      ) : (
        <section className="bloco pagamento-sem-pendencias" role="status">
          <span className="dashboard-status-icon"><Icone nome="certo" /></span>
          <div><h2>Não há prémios por pagar</h2><p className="secundario">Quando uma proposta aguardar pagamento, ela aparecerá nesta secção.</p></div>
        </section>
      )}
    </div>
  )
}

/** Rever condições numa página e enviar o pedido. Caixas SEM pré-selecção. */
export function Contratar() {
  const { pedido } = useAgricultor()
  const navegar = useNavigate()
  const r = armazenamento.ler<Rascunho | null>(CHAVE_RASCUNHO, null)
  const parcela = pedido.dados?.parcelas.find((p) => p.id === r?.parcelaId) ?? pedido.dados?.parcelas[0]
  const capital = r?.capital ? lerNumero(r.capital) : null
  const cot = usePedido(parcela && r ? (signal) => api.cotar({ parcelaId: parcela.id, dataSementeira: r.dataSementeira, capital }, { signal }) : null, [parcela?.id, r?.dataSementeira, capital])
  const [aceites, setAceites] = useState({ condicoes: false, risco: false, pagamento: false })
  const [erro, setErro] = useState("")
  const [aEnviar, setAEnviar] = useState(false)

  if (!r || !parcela) return <div className="pilha"><p>Comece pela simulação para rever as condições do seguro.</p><Link className="botao" to="/agricultor/simular">Simular seguro</Link></div>
  if (cot.erro && !cot.dados) return <Erro mensagem={cot.erro} onRepetir={cot.recarregar} />
  if (!cot.dados || !pedido.dados) return <Carregando />
  const c = cot.dados
  if (!c.elegivel || !c.premio) return <div className="pilha"><p>Esta parcela já não pode ser segurada: {c.motivosRecusa.join(" ")}</p><Link className="botao" to="/agricultor/simular">Voltar à simulação</Link></div>
  const fazenda = pedido.dados.fazendas.find((f) => f.id === parcela.fazendaId)
  const tudo = aceites.condicoes && aceites.risco && aceites.pagamento

  async function enviar() {
    setAEnviar(true); setErro("")
    try {
      const a = await api.criarApolice({ parcelaId: parcela!.id, dataSementeira: r!.dataSementeira, capital })
      dadosMudaram()
      if (a.estado === "Recusada") { setErro(`O pedido ${a.numero} foi recusado: ${a.motivoRecusa ?? ""}`); return }
      mostrarToast({ titulo: `Pedido ${a.numero} enviado`, texto: "Falta pagar o prémio para a cobertura começar." })
      navegar(`/agricultor/pagar/${a.id}`)
    } catch (x) {
      setErro(x instanceof ApiErro ? `${x.message} O pedido não foi criado.` : "Não foi possível enviar. O pedido não foi criado; tente de novo.")
    } finally { setAEnviar(false) }
  }

  return (
    <div className="contrato-pagina">
      <section className="bloco contrato-resumo" aria-labelledby="titulo-revisao">
        <header className="contrato-resumo-topo">
          <p className="pagina-kicker">REVISÃO DA PROPOSTA</p>
          <h2 id="titulo-revisao">Reveja antes de aceitar</h2>
        </header>
        <dl className="contrato-dados">
          <div><dt>Fazenda</dt><dd>{fazenda?.nome ?? "Fazenda"}{fazenda?.localizacao.provinciaNome ? ` · ${fazenda.localizacao.provinciaNome}` : ""}</dd></div>
          <div><dt>Parcela</dt><dd>{parcela.nome} · {numero(parcela.areaHectares)} ha</dd></div>
          <div><dt>Cultura</dt><dd>{parcela.culturaNome}</dd></div>
          <div><dt>Capital seguro</dt><dd>{aoa(c.capital)}</dd></div>
          <div><dt>Prémio</dt><dd>{aoa(c.premio.total)}</dd></div>
          <div><dt>Vigência</dt><dd>{data(c.fases[0]?.dataInicio)} — {data(c.fases[c.fases.length - 1]?.dataFim)}</dd></div>
          <div><dt>Fonte e limite</dt><dd>{c.estacao?.nome ?? "Estação por confirmar"} · {c.fases.map((f) => `${mm(f.gatilhoMm)} em ${f.nome}`).join(" · ")}</dd></div>
        </dl>
        <fieldset className="contrato-aceites">
          <legend>Para continuar, confirme</legend>
          <label className="caixa"><input type="checkbox" checked={aceites.condicoes} onChange={(e) => setAceites({ ...aceites, condicoes: e.target.checked })} /> <span>Li as condições desta proposta e percebo como a chuva afecta o pagamento.</span></label>
          <label className="caixa"><input type="checkbox" checked={aceites.risco} onChange={(e) => setAceites({ ...aceites, risco: e.target.checked })} /> <span>Compreendo que pode haver perda na lavra sem activação do índice.</span></label>
          <label className="caixa"><input type="checkbox" checked={aceites.pagamento} onChange={(e) => setAceites({ ...aceites, pagamento: e.target.checked })} /> <span>Sei que aceitar as condições não confirma o pagamento; a cobertura começa depois de pagar.</span></label>
        </fieldset>
        {erro && <p className="erro-texto" role="alert">{erro}</p>}
        <button className="botao botao-grande contrato-enviar" disabled={!tudo || aEnviar} onClick={enviar}>{aEnviar ? "A enviar o pedido…" : "Aceitar e escolher pagamento"} <Icone nome="avancar" /></button>
        {!tudo && <p className="secundario pequeno contrato-ajuda">Marque as três confirmações para continuar.</p>}
        <Link className="contrato-voltar" to="/agricultor/simular"><Icone nome="voltar" tamanho={16} /> Voltar à simulação</Link>
      </section>

      <aside className="bloco contrato-informacao" aria-labelledby="titulo-aceitacao">
        <span className="contrato-escudo" aria-hidden="true"><Icone nome="escudo" tamanho={23} /></span>
        <h2 id="titulo-aceitacao">Aceitação informada</h2>
        <p>Aceitar as condições não confirma o pagamento. A cobertura depende do pagamento do prémio e da data de início.</p>
        <details className="contrato-condicoes">
          <summary><Icone nome="documento" tamanho={18} /><span>Condições completas</span><Icone nome="avancar" tamanho={17} /></summary>
          <div className="contrato-condicoes-conteudo">
            <h3>Fases da cobertura</h3>
            <div className="tabela-rolar" role="region" aria-label="Fases e limites da cobertura" tabIndex={0}>
              <table className="tabela">
                <thead><tr><th scope="col">Fase</th><th scope="col">Datas</th><th scope="col" className="num">Gatilho</th><th scope="col" className="num">Saída</th><th scope="col" className="num">Peso</th><th scope="col" className="num">Máximo</th></tr></thead>
                <tbody>{c.fases.map((f) => <tr key={f.nome}><td>{f.nome}</td><td>{data(f.dataInicio)} a {data(f.dataFim)}</td><td className="num">{mm(f.gatilhoMm)}</td><td className="num">{mm(f.saidaMm)}</td><td className="num">{percentagem(f.pesoCapital)}</td><td className="num">{aoa(f.valorMaximo)}</td></tr>)}</tbody>
              </table>
            </div>
            <Formula titulo="Como é calculado o prémio" passos={c.premio.passos} />
            <AvisoRiscoBase texto={c.avisoRiscoBase} />
          </div>
        </details>
      </aside>
    </div>
  )
}

/** Pagar prémio (simulado): pendente → confirmado; nunca pede segundo pagamento. */
export function Pagar() {
  const { id = '' } = useParams()
  const ap = usePedido<Apolice>((signal) => api.apolice(id, { signal }), [id])
  const [estado, setEstado] = useState<'parado' | 'pendente' | 'erro'>('parado')
  const [erro, setErro] = useState('')
  if (ap.erro && !ap.dados) return <Erro mensagem={ap.erro} onRepetir={ap.recarregar} />
  if (!ap.dados) return <Carregando />
  const a = ap.dados
  const pago = a.estado === 'Activa' || a.estado === 'Encerrada'

  async function pagar() {
    setEstado('pendente'); setErro('')
    try {
      await api.pagarPremio(a.id)
      dadosMudaram(); mostrarToast({ titulo: 'Pagamento confirmado (simulação)', texto: `Apólice ${a.numero} activa.`, tom: 'folha' })
      setEstado('parado')
    } catch (x) {
      setEstado('erro')
      setErro(x instanceof ApiErro ? x.message : 'Não confirmámos o pagamento.')
      ap.recarregar()
    }
  }

  return (
    <div className="pilha-g">
      <FaixaPagamentoSimulado />
      <header className="pilha"><p className="linha"><span className="secundario">Apólice {a.numero}</span> <BadgeApolice estado={a.estado} /></p></header>
      <section className="bloco pilha pagamento">
        <p>Valor a pagar</p>
        <p className="valor-destaque"><ValorMonetario valor={a.premioTotal} grande /></p>
        <ol className="estados-pagamento" aria-label="Estado do pagamento">
          <li className="feito"><Icone nome="certo" /> Pedido aceite</li>
          <li className={pago ? 'feito' : estado === 'pendente' ? 'actual' : ''}><Icone nome="relogio" /> Pagamento pendente</li>
          <li className={pago ? 'feito' : ''}><Icone nome="escudo" /> Pagamento confirmado · cobertura activa</li>
        </ol>
        {pago ? (
          <div className="pilha" role="status">
            <p><strong>Pagamento confirmado{a.dataActivacao ? ` a ${data(a.dataActivacao)}` : ''}.</strong> A sua cobertura está activa. Não precisa de pagar outra vez.</p>
            <Link className="botao" to="/agricultor">Ir para o início</Link>
          </div>
        ) : a.estado === 'AguardaPagamento' ? (
          <>
            <p className="secundario">Referência Multicaixa (simulada): entidade 01128 · referência {a.numero.replace(/\D/g, '').padStart(9, '0').slice(-9)}</p>
            <button className="botao botao-grande" onClick={pagar} disabled={estado === 'pendente'}>{estado === 'pendente' ? 'A confirmar o pagamento…' : 'Pagar prémio (simulado)'}</button>
            {estado === 'erro' && <p className="erro-texto" role="alert">{erro} O pedido continua guardado: pode tentar de novo.</p>}
          </>
        ) : <p>Esta apólice não está à espera de pagamento ({a.estadoNome}).</p>}
      </section>
    </div>
  )
}
