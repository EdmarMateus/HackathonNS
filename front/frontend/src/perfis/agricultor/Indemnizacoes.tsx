import { Link } from 'react-router'
import { Carregando, Erro } from '../../componentes/Estados'
import { BadgeDecisao, BadgeFase, BadgeIndemnizacao } from '../../componentes/EstadoBadge'
import { LinhaDoTempo } from '../../componentes/LinhaDoTempo'
import { AvisoRiscoBase, Formula } from '../../componentes/Texto'
import { Icone } from '../../componentes/Icone'
import { aoa, dataHora, mm } from '../../dominio/formato'
import { useAgricultor } from './contexto'
import { SemApolice, useExplicacao } from './comum'

/** Porque recebe (ou não), em passos legíveis; calculado ≠ autorizado ≠ pago. */
export function Indemnizacoes() {
  const { pedido, apoliceActual: a, fazendaDe } = useAgricultor()
  const activa = a && (a.estado === 'Activa' || a.estado === 'Encerrada')
  const exp = useExplicacao(activa ? a!.id : null)
  if (pedido.erro && !pedido.dados) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!pedido.dados) return <Carregando />
  if (!activa) return <div className="pilha-g"><header className="pagina-topo"><div><p className="pagina-kicker">CÁLCULOS E PAGAMENTOS</p><p className="secundario">Acompanhe a avaliação automática da chuva e qualquer valor a receber.</p></div></header><SemApolice /></div>
  if (exp.erro && !exp.dados) return <Erro mensagem={exp.erro} onRepetir={exp.recarregar} />
  if (!exp.dados) return <Carregando />
  const apolice = a!
  const { decisao: d, fases, linhaTempo, estacao } = exp.dados
  const i = d.indemnizacao
  const fazenda = fazendaDe(apolice.parcelaId)
  const faseResumo = fases.find((f) => f.valorCalculado != null) ?? fases[0]
  const janelaInicio = fases[0]?.dataInicio
  const janelaFim = fases[fases.length - 1]?.dataFim
  const etapas = [
    { nome: 'Calculada', feito: !!i && i.valorCalculado > 0, quando: i?.calculadaEm, nota: 'A plataforma calculou o valor com a chuva observada.' },
    { nome: 'Autorizada', feito: !!i && (i.estado === 'Autorizada' || i.estado === 'PagaSimulada'), quando: i?.autorizadaEm, nota: i?.autorizadaPor ? `Confirmada por ${i.autorizadaPor}.` : 'A NOSSA confirma o valor antes do pagamento.' },
    { nome: 'Paga (simulação)', feito: i?.estado === 'PagaSimulada', quando: i?.pagaEm, nota: 'Pagamento de demonstração; não houve transferência real.' },
  ]
  return (
    <div className="pilha-g eventos-indemnizacao">
      <header className="evento-hero">
        <div>
          <p className="dashboard-kicker">EVENTO CLIMÁTICO · {estacao?.nome ?? 'ESTAÇÃO DE CHUVA'}</p>
          <h2>{d.titulo}</h2>
          <p>{fazenda ? `${fazenda.nome} · ${fazenda.localizacao.municipio}, ${fazenda.localizacao.provinciaNome}` : `Apólice ${apolice.numero}`}</p>
          {janelaInicio && janelaFim && <p className="evento-janela">Janela avaliada: {janelaInicio} — {janelaFim}</p>}
        </div>
        {i ? <BadgeIndemnizacao estado={i.estado} /> : <BadgeDecisao estado={d.estado} />}
      </header>

      <div className="evento-paineis">
        <section className="bloco evento-calculo" aria-labelledby="t-calculo-transparente">
          <div className="evento-cabeca"><h2 id="t-calculo-transparente">Cálculo transparente</h2>{faseResumo && <BadgeFase estado={faseResumo.estado} />}</div>
          {faseResumo ? <>
            <p className="evento-fase-nome">Fase avaliada: <strong>{faseResumo.nome}</strong></p>
            <div className="evento-calculo-grelha">
              <div><small>Chuva observada</small><strong>{faseResumo.diasComDados ? mm(faseResumo.acumuladoMm) : 'sem dados'}</strong></div>
              <Icone nome="avancar" />
              <div><small>Gatilho da apólice</small><strong>{mm(faseResumo.gatilhoMm)}</strong></div>
              <Icone nome="avancar" />
              <div className="resultado"><small>Valor calculado</small><strong>{d.valor != null ? aoa(d.valor) : i ? aoa(i.valorCalculado) : 'por decidir'}</strong></div>
            </div>
            <div className="evento-regra"><Icone nome="documento" /><div><strong>Regra aplicada</strong><p>{faseResumo.mensagemSimples} {faseResumo.estado === 'SuspensaDadosInsuficientes' && 'Sem dados suficientes: o valor fica por decidir, não é zero.'}</p></div></div>
          </> : <p className="secundario">Ainda não há fases de cobertura para apresentar.</p>}
        </section>

        <section className="bloco evento-pagamento" aria-labelledby="t-estado-pagamento">
          <p className="pagina-kicker">ESTADO DO PAGAMENTO</p>
          <h2 id="t-estado-pagamento">Indemnização</h2>
          {i ? <ol className="evento-etapas">
            {etapas.map((e, index) => <li key={e.nome} className={e.feito ? 'concluida' : ''}>
              <span className="evento-etapa-marca">{e.feito ? <Icone nome="certo" tamanho={16} /> : index + 1}</span>
              <span><strong>{e.nome}</strong><small>{e.feito && e.quando ? dataHora(e.quando) : e.feito ? 'Concluída' : e.nota}</small></span>
            </li>)}
          </ol> : <div className="evento-sem-pagamento"><BadgeDecisao estado={d.estado} /><p>{d.estado === 'EmCurso' ? 'A chuva continua em avaliação. Ainda não existe um pagamento calculado.' : d.mensagem}</p></div>}
          {i?.estado === 'Suspensa' && <p className="evento-suspenso">Pagamento suspenso: {i.motivoSuspensao}</p>}
        </section>
      </div>

      <aside className="evento-aviso" role="note"><Icone nome="aviso" /><div><strong>Não precisa de comunicar uma ocorrência</strong><p>O evento paramétrico é avaliado automaticamente com os dados de chuva da estação e as regras da sua apólice.</p></div></aside>

      <details className="bloco evento-detalhes">
        <summary>Ver cálculo detalhado por fase</summary>
        <div className="evento-fases">
          {fases.map((f) => <article key={f.faseId} className="evento-fase-detalhe">
            <div className="linha entre"><h3>{f.nome}</h3><BadgeFase estado={f.estado} /></div>
            <p>{f.mensagemSimples}</p>
            <dl className="numeros-fase">
              <div><dt>Quanto choveu</dt><dd className="valor">{f.diasComDados ? mm(f.acumuladoMm) : 'sem dados'}</dd></div>
              <div><dt>Quando começa a pagar</dt><dd className="valor">abaixo de {mm(f.gatilhoMm)}</dd></div>
              <div><dt>Paga o máximo</dt><dd className="valor">com {mm(f.saidaMm)} ou menos</dd></div>
              <div><dt>Valor desta fase</dt><dd className="valor">{f.valorCalculado != null ? aoa(f.valorCalculado) : f.estado === 'SuspensaDadosInsuficientes' ? 'por decidir (não é zero)' : 'ainda em observação'}</dd></div>
            </dl>
            {f.passos.length > 0 && <Formula titulo="A conta desta fase" formula="Severidade = (gatilho − chuva) ÷ (gatilho − saída); valor = capital × peso × severidade" passos={f.passos} />}
          </article>)}
        </div>
        {d.passos.length > 0 && <Formula titulo="Total da apólice" passos={d.passos} />}
      </details>
      <AvisoRiscoBase texto="A chuva usada no cálculo vem da estação indicada na apólice. A chuva na sua fazenda pode ser diferente." />
      <details className="bloco evento-cronologia"><summary>Ver histórico do evento e do pagamento</summary><p className="secundario pequeno">Leitura INAMET → índice da fase → decisão → autorização → pagamento simulado.</p><LinhaDoTempo itens={linhaTempo} /></details>
      <p><Link to="/agricultor/problema">Não concorda? Comunicar problema</Link></p>
    </div>
  )
}
