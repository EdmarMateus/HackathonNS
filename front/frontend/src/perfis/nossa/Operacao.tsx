import { useState } from 'react'
import { Link } from 'react-router'
import { api } from '../../api'
import type { Missao, Produto } from '../../api/tipos'
import { Conteudo, NaoDisponivel } from '../../componentes/Estados'
import { BadgeApolice, BadgeIndemnizacao } from '../../componentes/EstadoBadge'
import { Icone } from '../../componentes/Icone'
import { usePedido } from '../../hooks/usePedido'
import { aoa, data, dataHora, numero, percentagem } from '../../dominio/formato'
import { calcularIndicadores } from '../../dominio/indicadores'
import { useCarteira } from './useCarteira'

export function ProdutosNossa() {
  const produtos = usePedido<Produto[]>((signal) => api.produtos({ signal }), [])
  const [busca, setBusca] = useState('')
  return <div className="pilha-g nossa-pagina">
    <div className="nossa-filtros"><label className="campo"><span className="sr-only">Pesquisar produtos</span><span className="campo-caixa"><Icone nome="lupa" /><input value={busca} onChange={(e) => setBusca(e.target.value)} placeholder="Pesquisar por produto…" /></span></label><span className="nossa-estado-tag">{produtos.dados?.length ?? 0} produtos</span><Link className="botao" to="/nossa/parametros">Ver regras e aprovações</Link></div>
    <Conteudo pedido={produtos} vazio={(l) => !l.length ? <p className="secundario">Não há produtos registados.</p> : null}>{(l) => <section className="bloco nossa-tabela-bloco"><div className="nossa-tabela-cabeca"><div><p className="pagina-kicker">CATÁLOGO</p><h2>Produtos disponíveis</h2></div><span className="nossa-estado-tag">{l.filter((p) => p.activo).length} activos</span></div><div className="tabela-rolar"><table className="tabela"><thead><tr><th>Produto</th><th>Cultura</th><th>Capital / ha</th><th>Taxa do prémio</th><th>Fases</th><th>Estado</th></tr></thead><tbody>{l.filter((p) => `${p.nome} ${p.culturaNome}`.toLowerCase().includes(busca.toLowerCase())).map((p) => <tr key={p.id}><td><strong>{p.nome}</strong></td><td>{p.culturaNome}</td><td>{aoa(p.capitalPorHectare, { casas: false })}</td><td>{percentagem(p.taxaPremio)}</td><td>{p.fases.length} fases de cobertura</td><td><span className={`nossa-estado-tag ${p.activo ? 'positivo' : ''}`}>{p.activo ? 'Activo' : 'Inactivo'}</span></td></tr>)}</tbody></table></div></section>}</Conteudo>
    <p className="nossa-nota"><Icone nome="info" tamanho={15} /> As alterações às regras são registadas por versão e aplicam-se a novas propostas.</p>
  </div>
}

export function Cobrancas() {
  const carteira = useCarteira(false)
  const [busca, setBusca] = useState('')
  return <div className="pilha-g nossa-pagina">
    <div className="nossa-filtros"><label className="campo"><span className="sr-only">Pesquisar cobranças</span><span className="campo-caixa"><Icone nome="lupa" /><input value={busca} onChange={(e) => setBusca(e.target.value)} placeholder="Pesquisar por apólice ou agricultor…" /></span></label><span className="nossa-estado-tag">Todos os estados</span></div>
    <Conteudo pedido={carteira}>{(d) => {
      const rows = d.apolices.map((a) => ({ a, p: d.parcelas.find((p) => p.id === a.parcelaId), f: d.fazendas.find((f) => f.id === d.parcelas.find((p) => p.id === a.parcelaId)?.fazendaId) })).filter(({ a, f }) => `${a.numero} ${f?.nome ?? ''}`.toLowerCase().includes(busca.toLowerCase()))
      const pendentes = rows.filter(({ a }) => a.estado === 'AguardaPagamento')
      const recebidos = rows.filter(({ a }) => a.estado === 'Activa' || a.estado === 'Encerrada')
      return <><div className="nossa-mini-metricas"><article><span>A aguardar pagamento</span><strong>{pendentes.length}</strong><small>{aoa(pendentes.reduce((s, x) => s + x.a.premioTotal, 0))} por cobrar</small></article><article><span>Prémios recebidos</span><strong>{recebidos.length}</strong><small>{aoa(recebidos.reduce((s, x) => s + x.a.premioTotal, 0))} confirmados</small></article></div><section className="bloco nossa-tabela-bloco"><div className="nossa-tabela-cabeca"><div><p className="pagina-kicker">GESTÃO FINANCEIRA</p><h2>Cobranças de prémios</h2></div></div><div className="tabela-rolar"><table className="tabela"><thead><tr><th>Apólice</th><th>Agricultor</th><th>Fazenda</th><th>Emissão</th><th>Valor</th><th>Estado</th><th>Acção</th></tr></thead><tbody>{rows.map(({ a, p, f }) => { const ag = d.agricultores.find((x) => x.id === f?.agricultorId); return <tr key={a.id}><td><strong>{a.numero}</strong></td><td>{ag?.nome ?? '—'}</td><td>{f?.nome ?? p?.nome ?? '—'}</td><td>{data(a.dataAdesao)}</td><td>{aoa(a.premioTotal)}</td><td><BadgeApolice estado={a.estado} /></td><td>{a.estado === 'AguardaPagamento' ? 'A aguardar confirmação' : a.estado === 'Activa' || a.estado === 'Encerrada' ? 'Recebido' : '—'}</td></tr> })}</tbody></table></div></section><p className="nossa-nota"><Icone nome="info" tamanho={15} /> Os pagamentos de prémios no protótipo são simulados e confirmados pelo agricultor.</p></>
    }}</Conteudo>
  </div>
}

export function PagamentosNossa() {
  const disponivel = api.disponivel('indemnizacoes')
  const carteira = useCarteira()
  if (!disponivel) return <div className="pilha-g nossa-pagina"><NaoDisponivel funcao="O relatório de transferências separado" /><p><Link to="/nossa/indemnizacoes">Consultar pagamentos simulados por apólice</Link></p></div>
  return <div className="pilha-g nossa-pagina"><Conteudo pedido={carteira} vazio={(d) => d.explicacoes.length === 0 ? <p className="secundario">Sem apólices com dados para pagamentos.</p> : null}>{(d) => {
    const exp = d.explicacoes.find((x) => x.decisao.indemnizacao) ?? d.explicacoes[0]
    const indemnizacao = exp ? d.indemnizacoes.find((x) => x.apoliceId === exp.apolice.id) : undefined
    const fase = exp?.fases.find((x) => x.estado !== 'EmObservacao') ?? exp?.fases[0]
    const pago = indemnizacao?.estado === 'PagaSimulada'
    const autorizado = indemnizacao?.estado === 'Autorizada' || pago
    return <>
      <section className="nossa-hero-financeiro"><div><p className="pagina-kicker">{exp ? `EVENTO CLIMÁTICO · APÓLICE ${exp.apolice.numero}` : 'ESTADO DE PAGAMENTO'}</p><h2>{exp ? `${exp.decisao.titulo} · ${exp.estacao?.nome ?? 'estação pluviométrica'}` : 'Aguardando eventos e indemnizações'}</h2><p>{fase ? `Janela avaliada: ${data(fase.dataInicio)} — ${data(fase.dataFim)}` : 'As decisões aparecem aqui quando forem calculadas.'}</p></div>{indemnizacao && <BadgeIndemnizacao estado={indemnizacao.estado} />}</section>
      {exp && fase && <section className="duas-colunas nossa-pagamento-grelha"><article className="bloco pagamento-calculo"><div className="nossa-tabela-cabeca"><h2>Cálculo transparente</h2><span className="nossa-estado-tag positivo">Dados válidos</span></div><div className="pagamento-calculo-passos"><div><small>Valor observado</small><strong>{numero(fase.acumuladoMm)} mm</strong></div><Icone nome="avancar" /><div><small>Limite aplicável</small><strong>{numero(fase.gatilhoMm)} mm</strong></div><Icone nome="avancar" /><div className="calculado"><small>Valor calculado</small><strong>{aoa(indemnizacao?.valorCalculado ?? exp.decisao.valor ?? 0)}</strong></div></div><div className="pagamento-regra"><Icone nome="documento" /><span><strong>Regra aplicada</strong><small>Se a precipitação ficar abaixo de {numero(fase.gatilhoMm)} mm, a indemnização é calculada segundo o capital e o peso desta fase.</small></span></div></article><aside className="bloco nossa-fluxo"><p className="pagina-kicker">ESTADO DO PAGAMENTO</p><h2>Indemnização</h2><ol><li className="feito"><span><Icone nome="certo" /></span><div><strong>Calculada</strong><small>{indemnizacao ? dataHora(indemnizacao.calculadaEm) : 'Em avaliação'}</small></div></li><li className={autorizado ? 'feito' : 'actual'}><span>{autorizado ? <Icone nome="certo" /> : '2'}</span><div><strong>Reservada</strong><small>{autorizado ? 'Autorização registada' : 'A aguardar autorização'}</small></div></li><li className={pago ? 'feito' : 'actual'}><span>{pago ? <Icone nome="certo" /> : '3'}</span><div><strong>Enviada</strong><small>{pago ? 'Pagamento simulado' : 'A aguardar pagamento'}</small></div></li><li className={pago ? 'feito' : ''}><span>{pago ? <Icone nome="certo" /> : '4'}</span><div><strong>Recebida</strong><small>{pago ? indemnizacao?.pagaEm ? dataHora(indemnizacao.pagaEm) : 'Confirmada' : 'Por confirmar'}</small></div></li></ol></aside></section>}
      <div className="linha entre nossa-pagamento-rodape"><p className="nossa-nota"><Icone nome="aviso" tamanho={15} /> Os pagamentos são simulados e não representam transferências bancárias reais.</p><Link to="/nossa/indemnizacoes">Ver todas as indemnizações</Link></div>
    </>
  }}</Conteudo></div>
}

export function MissoesNossa() {
  const disponivel = api.disponivel('missoes')
  const lista = usePedido<Missao[]>(disponivel ? (signal) => api.missoes({ signal }) : null, [disponivel])
  if (!disponivel) return <div className="pilha-g nossa-pagina"><NaoDisponivel funcao="A gestão de missões de campo" /></div>
  return <div className="pilha-g nossa-pagina"><Conteudo pedido={lista} vazio={(l) => !l.length ? <p className="secundario">Não há missões atribuídas neste momento.</p> : null}>{(l) => <div className="nossa-missoes-lista">{[...l].sort((a, b) => a.prazo.localeCompare(b.prazo)).map((m) => { const atribuida = m.estado !== 'Atribuida'; const emCampo = m.estado === 'EmCurso' || m.estado === 'RelatorioEnviado'; const enviada = m.estado === 'RelatorioEnviado'; return <article key={m.id} className="bloco nossa-missao-card"><div className="nossa-missao-conteudo"><header><div><p className="pagina-kicker">MISSÃO {m.codigo}</p><h2>{m.motivo}</h2></div><span className={`nossa-estado-tag ${enviada ? 'positivo' : ''}`}>{enviada ? 'Relatório enviado' : emCampo ? 'Em curso' : 'Atribuída'}</span></header><p className="secundario">{m.agricultorNome} · {m.fazendaNome} · {m.municipio}, {m.provinciaNome}</p><ol className="nossa-missao-etapas"><li className="feito"><span><Icone nome="certo" /></span><div><strong>Pedido recebido</strong><small>Vistoria solicitada para a apólice {m.numeroApolice}</small></div></li><li className={atribuida ? 'feito' : 'actual'}><span>{atribuida ? <Icone nome="certo" /> : '2'}</span><div><strong>Missão atribuída</strong><small>Prazo da visita: {data(m.prazo)}</small></div></li><li className={emCampo ? 'feito' : ''}><span>{emCampo ? <Icone nome="certo" /> : '3'}</span><div><strong>Visita de campo</strong><small>{emCampo ? 'A vistoria está em curso ou foi concluída.' : 'Aguarda realização da visita.'}</small></div></li><li className={enviada ? 'feito' : ''}><span>{enviada ? <Icone nome="certo" /> : '4'}</span><div><strong>Relatório enviado</strong><small>{enviada ? m.relatorio?.enviadoEm ? dataHora(m.relatorio.enviadoEm) : 'Registado' : 'Aguarda relatório técnico.'}</small></div></li></ol></div><aside className="nossa-missao-proximo"><p className="pagina-kicker">PRÓXIMA FASE</p><strong>{enviada ? 'Relatório disponível' : emCampo ? 'Aguardar relatório de campo' : 'Acompanhar atribuição'}</strong><p className="secundario">{m.relatorio?.conclusaoTecnica ?? (enviada ? 'A equipa técnica concluiu a visita.' : 'Acompanhe o progresso desta vistoria.')}</p>{m.casoId ? <Link className="botao" to={`/nossa/casos/${m.casoId}`}>Abrir pedido <Icone nome="avancar" /></Link> : <Link className="botao botao-sec" to="/nossa/apolices">Ver apólice</Link>}</aside></article> })}</div>}</Conteudo></div>
}

export function RelatoriosNossa() {
  const carteira = useCarteira(false)
  return <div className="pilha-g nossa-pagina"><Conteudo pedido={carteira}>{(d) => { const ind = calcularIndicadores(d); const g = (k: string) => ind.find((x) => x.chave === k)!; return <><div className="nossa-mini-metricas">{['premiosEmitidos', 'premiosRecebidos', 'calculadas', 'pagas'].map((k) => { const item = g(k); const valorItem = item.valor; return <article key={k}><span>{item.nome}</span><strong>{valorItem == null ? 'n/d' : item.formato === 'aoa' ? aoa(valorItem, { casas: false }) : numero(valorItem)}</strong><small>{item.frase}</small></article> })}</div><section className="bloco nossa-tabela-bloco"><div className="nossa-tabela-cabeca"><div><p className="pagina-kicker">RELATÓRIO OPERACIONAL</p><h2>Decisões da carteira</h2></div><button className="botao botao-sec" onClick={() => window.print()}><Icone nome="documento" /> Imprimir relatório</button></div><div className="tabela-rolar"><table className="tabela"><thead><tr><th>Indicador</th><th>Valor</th><th>Leitura</th></tr></thead><tbody>{ind.map((i) => <tr key={i.chave}><td><strong>{i.nome}</strong></td><td>{i.valor == null ? 'n/d' : i.formato === 'aoa' ? aoa(i.valor, { casas: false }) : i.formato === 'percentagem' ? percentagem(i.valor) : numero(i.valor)}</td><td>{i.frase}</td></tr>)}</tbody></table></div></section></> }}</Conteudo></div>
}
