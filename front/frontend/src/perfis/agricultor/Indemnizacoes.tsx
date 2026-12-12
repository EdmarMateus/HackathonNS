import { Link } from 'react-router'
import { Carregando, Erro } from '../../componentes/Estados'
import { BadgeFase, BadgeIndemnizacao } from '../../componentes/EstadoBadge'
import { LinhaDoTempo } from '../../componentes/LinhaDoTempo'
import { Formula, MensagemSimples, ValorMonetario } from '../../componentes/Texto'
import { Icone } from '../../componentes/Icone'
import { aoa, dataHora, mm } from '../../dominio/formato'
import { useAgricultor } from './contexto'
import { SemApolice, useExplicacao } from './comum'

/** Porque recebe (ou não), em passos legíveis; calculado ≠ autorizado ≠ pago. */
export function Indemnizacoes() {
  const { pedido, apoliceActual: a } = useAgricultor()
  const activa = a && (a.estado === 'Activa' || a.estado === 'Encerrada')
  const exp = useExplicacao(activa ? a!.id : null)
  if (pedido.erro && !pedido.dados) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!pedido.dados) return <Carregando />
  if (!activa) return <div className="pilha-g"><h1>Quanto vou receber</h1><SemApolice /></div>
  if (exp.erro && !exp.dados) return <Erro mensagem={exp.erro} onRepetir={exp.recarregar} />
  if (!exp.dados) return <Carregando />
  const { decisao: d, fases, linhaTempo } = exp.dados
  const i = d.indemnizacao
  const etapas = [
    { nome: 'Calculado', feito: !!i && i.valorCalculado > 0, quando: i?.calculadaEm, nota: 'A plataforma fez a conta com a chuva da estação.' },
    { nome: 'Autorizado', feito: !!i && (i.estado === 'Autorizada' || i.estado === 'PagaSimulada'), quando: i?.autorizadaEm, nota: i?.autorizadaPor ? `Por ${i.autorizadaPor}.` : 'A NOSSA confirma antes de pagar.' },
    { nome: 'Pago (simulação)', feito: i?.estado === 'PagaSimulada', quando: i?.pagaEm, nota: 'Dinheiro enviado para a sua conta (simulação).' },
  ]
  return (
    <div className="pilha-g">
      <header className="pilha">
        <h1>Quanto vou receber</h1>
        <MensagemSimples icone={d.estado === 'ComIndemnizacao' ? 'moeda' : d.estado === 'Suspensa' ? 'pausa' : 'chuva'} tom={d.estado === 'ComIndemnizacao' ? 'folha' : d.estado === 'Suspensa' ? 'laterite' : d.estado === 'EmCurso' ? 'milho' : 'chuva'}>
          <p><strong>{d.estado === 'ComIndemnizacao' ? `Indemnização calculada: ${aoa(d.valor ?? 0)}` : d.titulo}.</strong></p>
          <p>{d.estado === 'EmCurso' ? 'Ainda estamos a medir a chuva. Só sabemos se recebe quando todas as fases fecharem.' : d.mensagem}</p>
        </MensagemSimples>
      </header>

      {i && i.valorCalculado > 0 && (
        <section className="bloco" aria-labelledby="t-estado">
          <h2 id="t-estado">Em que passo está o dinheiro</h2>
          <p className="linha"><ValorMonetario valor={i.valorCalculado} grande qualificador={i.estado === 'PagaSimulada' ? 'pago' : i.estado === 'Autorizada' ? 'autorizado' : 'calculado'} /> <BadgeIndemnizacao estado={i.estado} /></p>
          <ol className="etapas">{etapas.map((e) => <li key={e.nome} className={e.feito ? 'feito' : ''}><Icone nome={e.feito ? 'certo' : 'relogio'} /><span><strong>{e.nome}</strong>{e.feito && e.quando ? <span className="secundario"> · {dataHora(e.quando)}</span> : <span className="secundario"> · ainda não</span>}<br /><span className="pequeno">{e.nota}</span></span></li>)}</ol>
          {i.estado === 'Suspensa' && <p className="aviso-texto">Pagamento suspenso: {i.motivoSuspensao}</p>}
        </section>
      )}

      <section className="pilha" aria-labelledby="t-porque">
        <h2 id="t-porque">Porquê, fase a fase</h2>
        {fases.map((f) => (
          <article key={f.faseId} className="bloco pilha">
            <div className="linha entre"><h3>{f.nome}</h3><BadgeFase estado={f.estado} /></div>
            <p>{f.mensagemSimples}</p>
            <dl className="numeros-fase">
              <div><dt>Quanto choveu</dt><dd className="valor">{f.diasComDados ? mm(f.acumuladoMm) : 'sem dados'}</dd></div>
              <div><dt>Quando começa a pagar</dt><dd className="valor">abaixo de {mm(f.gatilhoMm)}</dd></div>
              <div><dt>Paga o máximo</dt><dd className="valor">com {mm(f.saidaMm)} ou menos</dd></div>
              <div><dt>Esta fase</dt><dd className="valor">{f.valorCalculado != null ? aoa(f.valorCalculado) : f.estado === 'SuspensaDadosInsuficientes' ? 'por decidir (não é zero)' : 'ainda em observação'}</dd></div>
            </dl>
            <Formula titulo="A conta" formula="Severidade = (gatilho − chuva) ÷ (gatilho − saída); Valor = capital × peso × severidade" passos={f.passos} />
          </article>
        ))}
      </section>
      {d.passos.length > 0 && <section className="bloco"><Formula titulo="Total da apólice" passos={d.passos} /></section>}
      <section className="bloco" aria-labelledby="t-lt"><h2 id="t-lt">Da leitura ao pagamento</h2><p className="secundario pequeno">Leitura INAMET → índice da fase → decisão → autorização → pagamento simulado.</p><LinhaDoTempo itens={linhaTempo} /></section>
      <p><Link to="/agricultor/problema">Não concorda? Comunicar problema</Link></p>
    </div>
  )
}
