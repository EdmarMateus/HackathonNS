import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { api } from '../../api'
import type { Cotacao, Produto } from '../../api/tipos'
import { Campo, lerNumero } from '../../componentes/Campo'
import { Carregando, Erro } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { AvisoRiscoBase } from '../../componentes/Texto'
import { usePedido } from '../../hooks/usePedido'
import { armazenamento } from '../../estado/store'
import { aoa, data, hoje, mm, numero, somarDias } from '../../dominio/formato'
import { useAgricultor } from './contexto'

export type Rascunho = { parcelaId: string; dataSementeira: string; capital: string }
export const CHAVE_RASCUNHO = 'cadelabs.rascunhoSimulacao'

const PASSOS = ['Fazenda', 'Cultura', 'Produto', 'Cobertura', 'Resumo']
const TITULOS_PASSO = ['Escolha a fazenda e parcela', 'Seleccione cultura e campanha', 'Escolha o produto', 'Conheça a sua cobertura', 'A sua simulação']

export function Simular() {
  const { pedido } = useAgricultor()
  const navegar = useNavigate()
  const [passo, setPasso] = useState(0)
  const [r, setR] = useState<Rascunho>(() => armazenamento.ler(CHAVE_RASCUNHO, { parcelaId: '', dataSementeira: hoje(), capital: '' }))
  const [produtoId, setProdutoId] = useState('')
  const campanhaActual = new Date().getFullYear()
  const [campanha, setCampanha] = useState(`${campanhaActual} / ${campanhaActual + 1}`)
  const produtos = usePedido((signal) => api.produtos({ signal }), [])
  useEffect(() => armazenamento.gravar(CHAVE_RASCUNHO, r), [r])

  const d = pedido.dados
  const parcelas = d?.parcelas ?? []
  const parcela = parcelas.find((p) => p.id === r.parcelaId) ?? parcelas[0]
  const produtosCultura = produtos.dados?.filter((p) => p.cultura === parcela?.cultura && p.activo) ?? []
  const produto: Produto | undefined = produtosCultura.find((p) => p.id === produtoId) ?? produtosCultura[0]
  const capitalOmissao = parcela && produto ? parcela.areaHectares * produto.capitalPorHectare : 0
  const capital = r.capital ? lerNumero(r.capital) : capitalOmissao
  const cot = usePedido<Cotacao>(passo >= 3 && parcela ? (signal) => api.cotar({ parcelaId: parcela.id, dataSementeira: r.dataSementeira, capital: r.capital ? capital : null }, { signal }) : null, [passo >= 3, parcela?.id, r.dataSementeira, r.capital])

  if (pedido.erro && !d) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!d) return <Carregando />
  if (parcelas.length === 0) return (
    <div className="pilha-g"><div className="estado estado-vazio"><h2>Primeiro precisa de uma parcela registada.</h2><Link className="botao" to="/agricultor/fazendas">Registar fazenda e parcela</Link></div></div>
  )

  const prazoAte = produto ? somarDias(r.dataSementeira, produto.prazoAdesaoDiasAposSementeira) : null
  const erroCapital = r.capital && !(capital > 0) ? 'O valor tem de ser maior que zero.' : ''
  const podeAvancar = passo === 2 ? !!produto && !erroCapital : passo === 3 ? !!cot.dados?.elegivel : true

  return (
    <div className="pilha-g">
      <header className="simulacao-topo">
        <div className="simulacao-stepper"><ol className="passos" aria-label="Passos da simulação">
          {PASSOS.map((p, i) => <li key={p} aria-current={i === passo ? 'step' : undefined} className={i < passo ? 'feito' : i === passo ? 'actual' : ''}><span className="passo-n">{i + 1}</span><span className="passo-nome">{p}</span></li>)}
        </ol></div>
        <div className="simulacao-conteudo-titulo"><p className="dashboard-kicker">PASSO {passo + 1} DE 5</p><h2>{TITULOS_PASSO[passo]}</h2><p className="secundario">Os valores são fictícios e servem apenas para demonstrar o protótipo.</p></div>
      </header>

      {passo === 0 && (
        <section className="bloco pilha" aria-label="Escolher parcela">
          <h3>Que parcela quer segurar?</h3>
          <div className="simulacao-opcoes">
            {parcelas.map((p) => {
              const fazenda = d.fazendas.find((f) => f.id === p.fazendaId)
              const escolhida = parcela?.id === p.id
              return <button key={p.id} type="button" className={`simulacao-opcao${escolhida ? ' seleccionada' : ''}`} aria-pressed={escolhida} onClick={() => { setR({ ...r, parcelaId: p.id, capital: '' }); setProdutoId('') }}>
                <span className="simulacao-opcao-icone"><Icone nome="planta" tamanho={17} /></span>
                <strong>{fazenda?.nome ?? 'Fazenda'} · {p.nome}</strong>
                <span>{p.culturaNome}</span><small>Parcela activa · {numero(p.areaHectares)} ha</small>
              </button>
            })}
          </div>
          <p className="pequeno"><Link to="/agricultor/fazendas">Registar outra parcela</Link></p>
        </section>
      )}

      {passo === 1 && parcela && (
        <section className="bloco pilha" aria-label="Cultura e data de sementeira">
          <div className="simulacao-campos-campanha"><div><span className="rotulo">Cultura</span><strong className="simulacao-cultura">{parcela.culturaNome}</strong></div><label><span className="rotulo">Campanha</span><select value={campanha} onChange={(e) => setCampanha(e.target.value)} aria-label="Campanha"><option>{campanhaActual} / {campanhaActual + 1}</option><option>{campanhaActual + 1} / {campanhaActual + 2}</option></select></label></div>
          <p className="secundario">{produto ? `Produto disponível: ${produto.nome}` : 'Ainda não há seguro disponível para esta cultura.'}</p>
          <Campo rotulo="Quando semeou (ou vai semear)?" tipo="date" valor={r.dataSementeira} onMudar={(v) => setR({ ...r, dataSementeira: v })} ajuda={prazoAte ? `Pode aderir até ${produto!.prazoAdesaoDiasAposSementeira} dias depois de semear: até ${data(prazoAte)}.` : undefined} />
          {produto && <p className="secundario">As fases contam a partir desta data: {produto.fases.map((f) => `${f.nome} (dias ${f.diaInicio + 1} a ${f.diaFim + 1})`).join('; ')}.</p>}
        </section>
      )}

      {passo === 2 && parcela && (
        <section className="bloco pilha" aria-label="Valor a segurar">
          <h3>Escolha a protecção para {parcela.culturaNome}</h3>
          <div className="simulacao-opcoes simulacao-produtos">
            {produtosCultura.map((p) => {
              const escolhido = produto?.id === p.id
              return <button key={p.id} type="button" className={`simulacao-opcao${escolhido ? ' seleccionada' : ''}`} aria-pressed={escolhido} onClick={() => setProdutoId(p.id)}>
                <span className="simulacao-opcao-icone"><Icone nome="escudo" tamanho={17} /></span><strong>{p.nome}</strong><span>{p.culturaNome}</span><small>Protecção durante as fases da campanha</small>
                {escolhido && <span className="simulacao-marca">✓ Seleccionado</span>}
              </button>
            })}
            {produtosCultura.length === 0 && <p className="aviso-texto">Ainda não há produtos disponíveis para esta cultura.</p>}
          </div>
        </section>
      )}

      {passo === 3 && (
        cot.erro && !cot.dados ? <Erro mensagem={cot.erro} onRepetir={cot.recarregar} />
          : !cot.dados || cot.aCarregar ? <Carregando texto="A calcular o prémio…" />
            : cot.dados.elegivel ? <section className="bloco cobertura-resumo"><div className="cobertura-medidor"><strong>{cot.dados.fases[0] ? mm(cot.dados.fases[0].gatilhoMm) : '—'}</strong><span>limite de precipitação</span></div><div><h3>Limite de precipitação</h3><p>Se a chuva observada na janela for inferior a {cot.dados.fases[0] ? mm(cot.dados.fases[0].gatilhoMm) : '—'}, a regulação calcula automaticamente a possível indemnização.</p><span className="simulacao-marca">✓ Protecção activada</span></div></section> : <Recusa c={cot.dados} onVoltar={() => setPasso(0)} />
      )}

      {passo === 4 && cot.dados?.elegivel && cot.dados.premio && parcela && (
        <section className="bloco pilha" aria-label="Resumo">
          <h2>Resumo</h2>
          <div className="simulacao-metricas"><article><span>Prémio estimado</span><strong>{aoa(cot.dados.premio.total)}</strong></article><article><span>Capital seguro</span><strong>{aoa(cot.dados.capital)}</strong></article><article className="simulacao-metrica-destaque"><span>Indemnização máxima possível</span><strong>{aoa(cot.dados.fases.reduce((total, f) => total + f.valorMaximo, 0))}</strong></article></div>
          <dl className="resumo">
            <div><dt>Parcela</dt><dd>{parcela.nome} · {parcela.culturaNome} · {numero(parcela.areaHectares)} ha</dd></div>
            <div><dt>Campanha e sementeira</dt><dd>{campanha} · {data(r.dataSementeira)}</dd></div>
            <div><dt>Valor a segurar</dt><dd className="valor">{aoa(cot.dados.capital)}</dd></div>
            <div><dt>Prémio a pagar</dt><dd className="valor"><strong>{aoa(cot.dados.premio.total)}</strong></dd></div>
            <div><dt>Estação que mede a chuva</dt><dd>{cot.dados.estacao?.nome}{cot.dados.distanciaEstacaoKm != null ? ` · ${numero(cot.dados.distanciaEstacaoKm)} km` : ''}</dd></div>
            {cot.dados.fases.map((f) => <div key={f.nome}><dt>{f.nome}</dt><dd>começa a pagar abaixo de {mm(f.gatilhoMm)}; máximo {aoa(f.valorMaximo)}</dd></div>)}
          </dl>
          <button className="botao botao-grande" onClick={() => navegar('/agricultor/contratar')}>Rever condições <Icone nome="avancar" /></button>
          <AvisoRiscoBase texto={cot.dados.avisoRiscoBase} />
        </section>
      )}

      <div className="linha entre navegacao-passos">
        <button className="botao botao-sec" disabled={passo === 0} onClick={() => setPasso((p) => p - 1)}><Icone nome="voltar" /> Voltar</button>
        {passo < 4 && <button className="botao" disabled={!podeAvancar} onClick={() => setPasso((p) => p + 1)}>Continuar</button>}
      </div>
    </div>
  )
}

function Recusa({ c, onVoltar }: { c: Cotacao; onVoltar: () => void }) {
  return (
    <section className="bloco pilha recusa" role="alert" aria-labelledby="t-rec">
      <h2 id="t-rec"><Icone nome="cruz" /> Ainda não podemos segurar esta parcela</h2>
      <ul>{(c.motivosRecusa.length ? c.motivosRecusa : ['O pedido não cumpre as regras do produto.']).map((m) => <li key={m}>{m}</li>)}</ul>
      <p className="secundario">Nada foi guardado nem cobrado.</p>
      <div className="linha"><button className="botao" onClick={onVoltar}>Escolher outra parcela ou cultura</button><Link className="botao botao-sec" to="/agricultor/problema">Falar com o apoio</Link></div>
    </section>
  )
}
