import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { api } from '../../api'
import type { Cotacao, FaseCotacao, Produto } from '../../api/tipos'
import { Campo, lerNumero, Seleccao } from '../../componentes/Campo'
import { Carregando, Erro } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { Pluviometro } from '../../componentes/Pluviometro'
import { AvisoRiscoBase, Equivalencia, Formula, MensagemSimples, ValorMonetario } from '../../componentes/Texto'
import { usePedido } from '../../hooks/usePedido'
import { armazenamento } from '../../estado/store'
import { calcularPremio, severidade, valorFase } from '../../dominio/calculadores'
import { aoa, data, hoje, mm, numero, percentagem, somarDias, valor } from '../../dominio/formato'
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
  const produtos = usePedido((signal) => api.produtos({ signal }), [])
  useEffect(() => armazenamento.gravar(CHAVE_RASCUNHO, r), [r])

  const d = pedido.dados
  const parcelas = d?.parcelas ?? []
  const parcela = parcelas.find((p) => p.id === r.parcelaId) ?? parcelas[0]
  const produto: Produto | undefined = produtos.dados?.find((p) => p.cultura === parcela?.cultura)
  const capitalOmissao = parcela && produto ? parcela.areaHectares * produto.capitalPorHectare : 0
  const capital = r.capital ? lerNumero(r.capital) : capitalOmissao
  const cot = usePedido<Cotacao>(passo >= 3 && parcela ? (signal) => api.cotar({ parcelaId: parcela.id, dataSementeira: r.dataSementeira, capital: r.capital ? capital : null }, { signal }) : null, [passo >= 3, parcela?.id, r.dataSementeira, r.capital])

  if (pedido.erro && !d) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!d) return <Carregando />
  if (parcelas.length === 0) return (
    <div className="pilha-g"><h1>Simular seguro</h1><div className="estado estado-vazio"><h3>Primeiro precisa de uma parcela registada.</h3><Link className="botao" to="/agricultor/fazendas">Registar fazenda e parcela</Link></div></div>
  )

  const prazoAte = produto ? somarDias(r.dataSementeira, produto.prazoAdesaoDiasAposSementeira) : null
  const erroCapital = r.capital && !(capital > 0) ? 'O valor tem de ser maior que zero.' : ''
  const podeAvancar = passo === 2 ? !erroCapital : passo === 3 ? !!cot.dados?.elegivel : true

  return (
    <div className="pilha-g">
      <header className="simulacao-topo">
        <div className="simulacao-stepper"><ol className="passos" aria-label="Passos da simulação">
          {PASSOS.map((p, i) => <li key={p} aria-current={i === passo ? 'step' : undefined} className={i < passo ? 'feito' : i === passo ? 'actual' : ''}><span className="passo-n">{i + 1}</span><span className="passo-nome">{p}</span></li>)}
        </ol></div>
        <div className="simulacao-conteudo-titulo"><p className="dashboard-kicker">PASSO {passo + 1} DE 5</p><h1>{TITULOS_PASSO[passo]}</h1><p className="secundario">Os valores são fictícios e servem apenas para demonstrar o protótipo.</p></div>
      </header>

      {passo === 0 && (
        <section className="bloco pilha" aria-label="Escolher parcela">
          <Seleccao rotulo="Que parcela quer segurar?" valor={parcela?.id ?? ''} onMudar={(v) => setR({ ...r, parcelaId: v, capital: '' })} opcoes={parcelas.map((p) => ({ valor: p.id, nome: `${p.nome} · ${p.culturaNome} · ${numero(p.areaHectares)} ha (${d.fazendas.find((f) => f.id === p.fazendaId)?.nome ?? ''})` }))} />
          <p className="pequeno"><Link to="/agricultor/fazendas">Registar outra parcela</Link></p>
        </section>
      )}

      {passo === 1 && parcela && (
        <section className="bloco pilha" aria-label="Cultura e data de sementeira">
          <p><strong>Cultura:</strong> {parcela.culturaNome} {produto ? <span className="secundario">· produto “{produto.nome}”</span> : <span className="aviso-texto"> · ainda não há seguro para esta cultura</span>}</p>
          <Campo rotulo="Quando semeou (ou vai semear)?" tipo="date" valor={r.dataSementeira} onMudar={(v) => setR({ ...r, dataSementeira: v })} ajuda={prazoAte ? `Pode aderir até ${produto!.prazoAdesaoDiasAposSementeira} dias depois de semear: até ${data(prazoAte)}.` : undefined} />
          {produto && <p className="secundario">As fases contam a partir desta data: {produto.fases.map((f) => `${f.nome} (dias ${f.diaInicio + 1} a ${f.diaFim + 1})`).join('; ')}.</p>}
        </section>
      )}

      {passo === 2 && parcela && (
        <section className="bloco pilha" aria-label="Valor a segurar">
          <p>O valor a segurar (capital) é o máximo que o seguro pode pagar nesta parcela.</p>
          {produto && <p className="secundario">Sugestão: {numero(parcela.areaHectares)} ha × {aoa(produto.capitalPorHectare, { casas: false })} por hectare = <strong className="valor">{aoa(capitalOmissao, { casas: false })}</strong>.</p>}
          <Campo rotulo="Valor a segurar" valor={r.capital || String(capitalOmissao)} onMudar={(v) => setR({ ...r, capital: v })} sufixo="AOA" inputMode="numeric" erro={erroCapital} ajuda="Deixe a sugestão se não tiver a certeza." />
          {produto && capital > 0 && <p>Prémio estimado: <ValorMonetario valor={calcularPremio(capital, { taxa: produto.taxaPremio, margemPercentual: produto.margemPercentual, impostoPercentual: produto.impostoPercentual }).total} qualificador="estimativa" /></p>}
        </section>
      )}

      {passo === 3 && (
        cot.erro && !cot.dados ? <Erro mensagem={cot.erro} onRepetir={cot.recarregar} />
          : !cot.dados || cot.aCarregar ? <Carregando texto="A calcular o prémio…" />
            : cot.dados.elegivel ? <ResultadoCotacao c={cot.dados} /> : <Recusa c={cot.dados} onVoltar={() => setPasso(0)} />
      )}

      {passo === 4 && cot.dados?.elegivel && cot.dados.premio && parcela && (
        <section className="bloco pilha" aria-label="Resumo">
          <h2>Resumo</h2>
          <dl className="resumo">
            <div><dt>Parcela</dt><dd>{parcela.nome} · {parcela.culturaNome} · {numero(parcela.areaHectares)} ha</dd></div>
            <div><dt>Sementeira</dt><dd>{data(r.dataSementeira)}</dd></div>
            <div><dt>Valor a segurar</dt><dd className="valor">{aoa(cot.dados.capital)}</dd></div>
            <div><dt>Prémio a pagar</dt><dd className="valor"><strong>{aoa(cot.dados.premio.total)}</strong></dd></div>
            <div><dt>Estação que mede a chuva</dt><dd>{cot.dados.estacao?.nome}{cot.dados.distanciaEstacaoKm != null ? ` · ${numero(cot.dados.distanciaEstacaoKm)} km` : ''}</dd></div>
            {cot.dados.fases.map((f) => <div key={f.nome}><dt>{f.nome}</dt><dd>começa a pagar abaixo de {mm(f.gatilhoMm)}; máximo {aoa(f.valorMaximo)}</dd></div>)}
          </dl>
          <AvisoRiscoBase texto={cot.dados.avisoRiscoBase} />
          <button className="botao botao-grande" onClick={() => navegar('/agricultor/contratar')}>Rever condições e contratar</button>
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

function ResultadoCotacao({ c }: { c: Cotacao }) {
  const p = c.premio!
  return (
    <div className="pilha-g">
      <section className="bloco pilha" aria-labelledby="t-premio">
        <h2 id="t-premio">Quanto paga</h2>
        <p className="valor-destaque"><ValorMonetario valor={p.total} grande /> <span className="secundario">uma vez, por campanha</span></p>
        {c.capitalExplicacao && <p className="secundario">Valor a segurar: {c.capitalExplicacao}</p>}
        <Formula titulo="Como calculamos o prémio" passos={p.passos} />
      </section>
      <AvisoRiscoBase texto={c.avisoRiscoBase} />
      <section className="pilha" aria-labelledby="t-cen">
        <h2 id="t-cen">E se chover pouco? Experimente</h2>
        <Equivalencia />
        {c.fases.map((f) => <CenarioFase key={f.nome} f={f} capital={c.capital} />)}
      </section>
    </div>
  )
}

/** Selector deslizante: "se chover X mm nesta fase, receberia…", com a fórmula visível. */
function CenarioFase({ f, capital }: { f: FaseCotacao; capital: number }) {
  const [chuva, setChuva] = useState(Math.round(f.gatilhoMm * 0.5))
  const fase = { pesoCapital: f.pesoCapital, gatilhoMm: f.gatilhoMm, saidaMm: f.saidaMm }
  const v = valorFase(capital, fase, chuva)
  const s = severidade(chuva, f.gatilhoMm, f.saidaMm)
  const id = `deslizar-${f.nome.replace(/\W/g, '')}`
  return (
    <article className="bloco cenario-fase">
      <h3>{f.nome} <span className="secundario pequeno">· {data(f.dataInicio)} a {data(f.dataFim)}</span></h3>
      <MensagemSimples>{f.mensagemSimples}</MensagemSimples>
      <p className="secundario">{f.equivalenciaChuva}</p>
      <div className="cenario-grelha">
        <Pluviometro milimetros={chuva} gatilhoMm={f.gatilhoMm} saidaMm={f.saidaMm} capital={capital} pesoCapital={f.pesoCapital} />
        <div className="pilha">
          <label htmlFor={id} className="rotulo-deslizar">Se chover <strong className="valor">{mm(chuva)}</strong> nesta fase</label>
          <input id={id} type="range" min={0} max={Math.round(f.gatilhoMm * 1.4)} step={1} value={chuva} onChange={(e) => setChuva(Number(e.target.value))} aria-valuetext={`${chuva} milímetros`} />
          <p aria-live="polite">Receberia <ValorMonetario valor={v} qualificador="estimativa" /></p>
          <Formula titulo="A conta" formula="Valor = capital × peso da fase × severidade" passos={[
            chuva >= f.gatilhoMm ? `Choveu ${numero(chuva)} mm, igual ou acima de ${numero(f.gatilhoMm)} mm: severidade 0` : chuva <= f.saidaMm ? `Choveu ${numero(chuva)} mm, igual ou abaixo de ${numero(f.saidaMm)} mm: severidade 1 (máximo)` : `Severidade = (${numero(f.gatilhoMm)} − ${numero(chuva)}) ÷ (${numero(f.gatilhoMm)} − ${numero(f.saidaMm)}) = ${s.toFixed(2).replace('.', ',')}`,
            `${valor(capital)} × ${percentagem(f.pesoCapital)} × ${s.toFixed(2).replace('.', ',')} = ${valor(v)} AOA`,
          ]} />
        </div>
      </div>
    </article>
  )
}
