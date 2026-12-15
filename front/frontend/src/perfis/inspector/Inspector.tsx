import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { api, ApiErro } from '../../api'
import type { Missao, RelatorioTecnico } from '../../api/tipos'
import { Conteudo, NaoDisponivel } from '../../componentes/Estados'
import { EstadoBadge } from '../../componentes/EstadoBadge'
import { Icone } from '../../componentes/Icone'
import { Campo } from '../../componentes/Campo'
import { usePedido } from '../../hooks/usePedido'
import { armazenamento } from '../../estado/store'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { data, dataHora, hoje } from '../../dominio/formato'
import { CalculoApolice } from '../nossa/Eventos'

const BADGE: Record<Missao['estado'], ['milho' | 'chuva' | 'folha', 'relogio' | 'lupa' | 'certo', string]> = {
  Atribuida: ['milho', 'relogio', 'Atribuída'],
  EmCurso: ['chuva', 'lupa', 'Em curso'],
  RelatorioEnviado: ['folha', 'certo', 'Relatório enviado'],
}

export function Missoes() {
  const l = usePedido<Missao[]>((signal) => api.missoes({ signal }), [])
  if (!api.disponivel('missoes')) return <div className="pilha-g"><h1>O meu trabalho</h1><NaoDisponivel funcao="As missões de vistoria" /></div>
  return (
    <div className="pilha-g dashboard dashboard-inspector">
      <Conteudo pedido={l} vazio={(x) => (x.length === 0 ? <p className="secundario">Sem missões atribuídas. (Carregue o cenário C na consola, ou peça uma vistoria num caso.)</p> : null)}>
        {(x) => (
          <>
            <section className="dashboard-hero dashboard-hero-inspector">
              <div><p className="dashboard-kicker">BOM DIA, MATEUS</p><h1>O seu trabalho está em dia.</h1><p><Icone nome="servidor" tamanho={16} /> Ligação estável · Última sincronização agora</p></div>
              <div className="dashboard-date"><strong>{data(hoje())}</strong><span>HOJE</span></div>
            </section>
            <div className="dashboard-metrics dashboard-inspector-metrics">
              <div className="bloco dashboard-stat"><span>Missões atribuídas</span><strong>{x.length}</strong><small>{x.filter((m) => m.estado === 'Atribuida').length} prioritárias</small></div>
              <div className="bloco dashboard-stat"><span>Visitas agendadas</span><strong>{x.filter((m) => m.estado !== 'RelatorioEnviado').length}</strong><small>Próxima tarefa de campo</small></div>
              <div className="bloco dashboard-stat"><span>Rascunhos locais</span><strong>{x.filter((m) => m.estado === 'EmCurso').length}</strong><small className="dashboard-badge-warning">Por enviar</small></div>
            </div>
            <section className="bloco dashboard-task-list" aria-labelledby="t-tarefas">
              <div className="linha entre"><h2 id="t-tarefas">Próximas tarefas</h2><span className="dashboard-link">Ver agenda</span></div>
              <ul className="lista-cartoes">{x.map((m) => {
                const [tom, icone, nome] = BADGE[m.estado]
                return <li key={m.id}><Link className="item-lista" to={`/inspector/missoes/${m.id}`}><span className="pilha"><span className="linha"><strong>{m.codigo}</strong><EstadoBadge tom={tom} icone={icone}>{nome}</EstadoBadge></span><span>{m.agricultorNome} · {m.fazendaNome}, {m.municipio} ({m.provinciaNome})</span><span className="secundario">{m.motivo} · prazo {data(m.prazo)}</span></span><Icone nome="avancar" /></Link></li>
              })}</ul>
            </section>
          </>
        )}
      </Conteudo>
    </div>
  )
}

const vazio = (): RelatorioTecnico => ({ dataVisita: hoje(), observacaoDirecta: '', relatoAgricultor: '', limitacoes: '', conclusaoTecnica: '' })

export function MissaoDetalhe() {
  const { id = '' } = useParams()
  const m = usePedido<Missao | null>((signal) => api.missao(id, { signal }), [id])
  const chave = `cadelabs.relatorio.${id}`
  const [r, setR] = useState<RelatorioTecnico>(() => armazenamento.ler(chave, vazio()))
  const [erro, setErro] = useState('')
  const [estadoSync, setEstadoSync] = useState<'rascunho' | 'a-enviar' | 'erro'>('rascunho')
  const mudar = (p: Partial<RelatorioTecnico>) => { const n = { ...r, ...p }; setR(n); armazenamento.gravar(chave, n) }

  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    if (!r.observacaoDirecta.trim() || !r.conclusaoTecnica.trim()) { setErro('Preencha a observação directa e a conclusão técnica.'); return }
    setEstadoSync('a-enviar'); setErro('')
    try { await api.enviarRelatorio(id, r); armazenamento.gravar(chave, vazio()); dadosMudaram(); mostrarToast({ titulo: 'Relatório enviado à NOSSA', tom: 'folha' }); setEstadoSync('rascunho') } catch (x) { setEstadoSync('erro'); setErro(x instanceof ApiErro ? x.message : 'Sem ligação.') }
  }

  return (
    <div className="pilha-g">
      <p><Link to="/inspector"><Icone nome="voltar" tamanho={16} /> As minhas missões</Link></p>
      <Conteudo pedido={m} vazio={(x) => (x ? null : <p>Missão não encontrada.</p>)}>
        {(x) => {
          const k = x!
          return (
            <>
              <header className="pilha"><h1>Missão {k.codigo}</h1><p>{k.agricultorNome} · {k.fazendaNome}, {k.municipio} ({k.provinciaNome}) · apólice {k.numeroApolice}</p><p className="secundario">Motivo: {k.motivo} · prazo {data(k.prazo)}</p></header>
              {k.relatorio ? (
                <section className="bloco pilha" aria-labelledby="t-rel">
                  <h2 id="t-rel">Relatório enviado</h2>
                  <p className="linha"><EstadoBadge tom="folha" icone="certo">Sincronizado</EstadoBadge><span className="secundario">{dataHora(k.relatorio.enviadoEm)}</span></p>
                  <dl className="resumo">
                    <div><dt>Data da visita</dt><dd>{data(k.relatorio.dataVisita)}</dd></div>
                    <div><dt>Observação directa</dt><dd>{k.relatorio.observacaoDirecta}</dd></div>
                    <div><dt>Relato do agricultor</dt><dd>{k.relatorio.relatoAgricultor || '—'}</dd></div>
                    <div><dt>Limitações</dt><dd>{k.relatorio.limitacoes || '—'}</dd></div>
                    <div><dt>Conclusão técnica</dt><dd>{k.relatorio.conclusaoTecnica}</dd></div>
                  </dl>
                </section>
              ) : (
                <form className="bloco pilha form" onSubmit={enviar} noValidate aria-labelledby="t-form">
                  <h2 id="t-form">Relatório técnico</h2>
                  <p className="linha pequeno"><EstadoBadge tom={estadoSync === 'erro' ? 'laterite' : 'milho'} icone={estadoSync === 'erro' ? 'aviso' : 'relogio'}>{estadoSync === 'erro' ? 'Por sincronizar' : estadoSync === 'a-enviar' ? 'A sincronizar…' : 'Rascunho guardado neste aparelho'}</EstadoBadge></p>
                  <Campo rotulo="Data da visita" tipo="date" valor={r.dataVisita} onMudar={(v) => mudar({ dataVisita: v })} />
                  <AreaTexto id="obs" rotulo="Observação directa (o que viu)" valor={r.observacaoDirecta} onMudar={(v) => mudar({ observacaoDirecta: v })} ajuda="Só o que observou no terreno: estado da cultura, humidade do solo, sinais de stress." />
                  <AreaTexto id="relato" rotulo="Relato do agricultor (o que lhe disseram)" valor={r.relatoAgricultor} onMudar={(v) => mudar({ relatoAgricultor: v })} ajuda="Separado da observação: o que o agricultor conta." />
                  <AreaTexto id="lim" rotulo="Limitações da visita" valor={r.limitacoes} onMudar={(v) => mudar({ limitacoes: v })} ajuda="Ex.: visita 20 dias depois da fase; parte da parcela inacessível." />
                  <AreaTexto id="conc" rotulo="Conclusão técnica" valor={r.conclusaoTecnica} onMudar={(v) => mudar({ conclusaoTecnica: v })} ajuda="A sua opinião técnica. A decisão de pagar é da NOSSA." />
                  {erro && <p className="erro-texto" role="alert">{erro} O rascunho continua guardado neste aparelho.</p>}
                  <button className="botao" disabled={estadoSync === 'a-enviar'}>Enviar relatório à NOSSA</button>
                </form>
              )}
              <section className="pilha" aria-labelledby="t-ctx"><h2 id="t-ctx">Dados da apólice (só leitura)</h2><CalculoApolice id={k.apoliceId} semLigacoes /></section>
            </>
          )
        }}
      </Conteudo>
    </div>
  )
}

function AreaTexto({ id, rotulo, valor, onMudar, ajuda }: { id: string; rotulo: string; valor: string; onMudar: (v: string) => void; ajuda: string }) {
  return <div className="campo"><label htmlFor={id}>{rotulo}</label><div className="campo-caixa"><textarea id={id} rows={3} value={valor} onChange={(e) => onMudar(e.target.value)} aria-describedby={`${id}-a`} /></div><p id={`${id}-a`} className="campo-ajuda">{ajuda}</p></div>
}
