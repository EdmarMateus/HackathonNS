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

/** Rever condições numa página e enviar o pedido. Caixas SEM pré-selecção. */
export function Contratar() {
  const { pedido } = useAgricultor()
  const navegar = useNavigate()
  const r = armazenamento.ler<Rascunho | null>(CHAVE_RASCUNHO, null)
  const parcela = pedido.dados?.parcelas.find((p) => p.id === r?.parcelaId) ?? pedido.dados?.parcelas[0]
  const capital = r?.capital ? lerNumero(r.capital) : null
  const cot = usePedido(parcela && r ? (signal) => api.cotar({ parcelaId: parcela.id, dataSementeira: r.dataSementeira, capital }, { signal }) : null, [parcela?.id, r?.dataSementeira, capital])
  const [aceites, setAceites] = useState({ condicoes: false, risco: false, pagamento: false })
  const [erro, setErro] = useState('')
  const [aEnviar, setAEnviar] = useState(false)

  if (!r || !parcela) return <div className="pilha"><h1>Rever condições</h1><p>Comece pela simulação.</p><Link className="botao" to="/agricultor/simular">Simular seguro</Link></div>
  if (cot.erro && !cot.dados) return <Erro mensagem={cot.erro} onRepetir={cot.recarregar} />
  if (!cot.dados || !pedido.dados) return <Carregando />
  const c = cot.dados
  if (!c.elegivel || !c.premio) return <div className="pilha"><h1>Rever condições</h1><p>Esta parcela já não pode ser segurada: {c.motivosRecusa.join(' ')}</p><Link className="botao" to="/agricultor/simular">Voltar à simulação</Link></div>
  const fazenda = pedido.dados.fazendas.find((f) => f.id === parcela.fazendaId)
  const tudo = aceites.condicoes && aceites.risco && aceites.pagamento

  async function enviar() {
    setAEnviar(true); setErro('')
    try {
      const a = await api.criarApolice({ parcelaId: parcela!.id, dataSementeira: r!.dataSementeira, capital })
      dadosMudaram()
      if (a.estado === 'Recusada') { setErro(`O pedido ${a.numero} foi recusado: ${a.motivoRecusa ?? ''}`); return }
      mostrarToast({ titulo: `Pedido ${a.numero} enviado`, texto: 'Falta pagar o prémio para a cobertura começar.' })
      navegar(`/agricultor/pagar/${a.id}`)
    } catch (x) {
      setErro(x instanceof ApiErro ? `${x.message} O pedido não foi criado.` : 'Não foi possível enviar. O pedido não foi criado; tente de novo.')
    } finally { setAEnviar(false) }
  }

  return (
    <div className="pilha-g">
      <header className="pilha"><h1>Rever condições e contratar</h1><p className="secundario">Leia com calma. Pode pedir ao agente de campo para ler consigo.</p></header>
      <section className="bloco pilha documento-resumo" aria-label="Condições do seguro">
        <dl className="resumo">
          <div><dt>Quem fica protegido</dt><dd>{pedido.dados.agricultor.nome} (NIF {pedido.dados.agricultor.nif})</dd></div>
          <div><dt>Seguradora</dt><dd>NOSSA Seguros</dd></div>
          <div><dt>O que fica seguro</dt><dd>{parcela.nome} · {parcela.culturaNome} · {numero(parcela.areaHectares)} ha · {fazenda?.nome}, {fazenda?.localizacao.provinciaNome}</dd></div>
          <div><dt>Contra o quê</dt><dd>Falta de chuva medida na estação {c.estacao?.nome}{c.distanciaEstacaoKm != null ? ` (a ${numero(c.distanciaEstacaoKm)} km)` : ''}</dd></div>
          <div><dt>Vigência</dt><dd>{data(c.fases[0]?.dataInicio)} a {data(c.fases[c.fases.length - 1]?.dataFim)}, depois de pagar o prémio</dd></div>
          <div><dt>Valor máximo a receber</dt><dd className="valor">{aoa(c.capital)}</dd></div>
          <div><dt>Prémio (pago uma vez)</dt><dd><ValorMonetario valor={c.premio.total} /></dd></div>
        </dl>
        <div className="tabela-rolar" role="region" aria-label="Fases da cobertura" tabIndex={0}>
          <table className="tabela">
            <thead><tr><th scope="col">Fase</th><th scope="col">Datas</th><th scope="col" className="num">Começa a pagar abaixo de</th><th scope="col" className="num">Paga o máximo com</th><th scope="col" className="num">Peso</th><th scope="col" className="num">Máximo</th></tr></thead>
            <tbody>{c.fases.map((f) => <tr key={f.nome}><td>{f.nome}</td><td>{data(f.dataInicio)} a {data(f.dataFim)}</td><td className="num">{mm(f.gatilhoMm)}</td><td className="num">{mm(f.saidaMm)}</td><td className="num">{percentagem(f.pesoCapital)}</td><td className="num">{aoa(f.valorMaximo)}</td></tr>)}</tbody>
          </table>
        </div>
        <Formula titulo="Como é calculado o prémio" passos={c.premio.passos} />
        <AvisoRiscoBase texto={c.avisoRiscoBase} />
      </section>

      <fieldset className="bloco pilha consentimentos">
        <legend>Para continuar, confirme</legend>
        <label className="caixa"><input type="checkbox" checked={aceites.condicoes} onChange={(e) => setAceites({ ...aceites, condicoes: e.target.checked })} /> <span>Li as condições: o seguro paga conforme a chuva das fases acima.</span></label>
        <label className="caixa"><input type="checkbox" checked={aceites.risco} onChange={(e) => setAceites({ ...aceites, risco: e.target.checked })} /> <span>Percebo que a chuva é medida na estação e não na minha lavra (risco de base).</span></label>
        <label className="caixa"><input type="checkbox" checked={aceites.pagamento} onChange={(e) => setAceites({ ...aceites, pagamento: e.target.checked })} /> <span>Percebo que aceitar não é pagar: a cobertura só começa depois de pagar o prémio.</span></label>
      </fieldset>
      {erro && <p className="erro-texto" role="alert">{erro}</p>}
      <div className="linha">
        <button className="botao botao-grande" disabled={!tudo || aEnviar} onClick={enviar}>{aEnviar ? 'A enviar o pedido…' : 'Enviar pedido'}</button>
        <Link className="botao botao-sec" to="/agricultor/simular">Voltar à simulação</Link>
      </div>
      {!tudo && <p className="secundario pequeno">Marque as três confirmações para enviar o pedido.</p>}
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
      <header className="pilha"><h1>Pagar prémio</h1><p className="linha"><span className="secundario">Apólice {a.numero}</span> <BadgeApolice estado={a.estado} /></p></header>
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
