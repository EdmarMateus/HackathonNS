/** N08 dados climáticos: 6 separadores (estado, cobertura, qualidade, ficheiros, backtest, calibração). */
import { useState } from 'react'
import { catalogos, dados } from '../../api/servicos'
import type { ComparacaoFontesResponse, PreviaFicheiroDadosResponse, Provincia, RegiaoClimatica, TrabalhoResponse } from '../../api/openapi-tipos'
import { ehProvinciaMvp, municipiosDaProvincia, PROVINCIAS_MVP_OPCOES, type ProvinciaCatalogoItem } from '../../dominio/mvp'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { temPermissao, useSessao } from '../../estado/sessao'
import { dadosMudaram } from '../../estado/dados'
import { Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, ListaPaginada, mensagemDeErro, mm, Metricas, numero, percentagem, plural, Separadores, MarcaEstacao, MarcaLocal } from '../kit'

type Aba = 'estado' | 'cobertura' | 'qualidade' | 'ficheiros' | 'backtest' | 'calibracao'
const ABAS: [Aba, string][] = [['estado', 'Fontes'], ['cobertura', 'Cobertura'], ['qualidade', 'Qualidade'], ['ficheiros', 'Ficheiros'], ['backtest', 'Backtest'], ['calibracao', 'Calibração']]
const REGIOES: { codigo: RegiaoClimatica; nome: string }[] = [
  { codigo: 'Noroeste', nome: 'Noroeste' }, { codigo: 'Nordeste', nome: 'Nordeste' }, { codigo: 'CentroOeste', nome: 'Centro-Oeste' },
  { codigo: 'CentroLeste', nome: 'Centro-Leste' }, { codigo: 'Sudoeste', nome: 'Sudoeste' }, { codigo: 'CentroSul', nome: 'Centro-Sul' },
  { codigo: 'Sudeste', nome: 'Sudeste' },
]

export function HubDados() {
  const [aba, setAba] = useState<Aba>('estado')
  return (
    <div className="pilha-g">
      <Separadores abas={ABAS} activa={aba} onMudar={setAba} />
      {aba === 'estado' && <Estado />}
      {aba === 'cobertura' && <Cobertura />}
      {aba === 'qualidade' && <Qualidade />}
      {aba === 'ficheiros' && <Ficheiros />}
      {aba === 'backtest' && <Trabalhos tipo="backtest" />}
      {aba === 'calibracao' && <Trabalhos tipo="calibracao" />}
    </div>
  )
}

function Estado() {
  const e = usePedido((s) => dados.estado({ signal: s }), [])
  return <Conteudo pedido={e}>{(d) => <>
    <Metricas itens={[
      { rotulo: 'Qualidade média', valor: d.qualidadeMediaPct == null ? '—' : percentagem(d.qualidadeMediaPct / 100), nota: `mínimo ${percentagem((d.limiarQualidadeMinimoPct ?? 0) / 100)} · ${plural(d.janelaQualidadeDias ?? 0, 'dia', 'dias')}` },
      { rotulo: 'Conflitos pendentes', valor: numero(d.conflitosPendentes ?? 0) },
      { rotulo: 'Períodos em falta', valor: d.periodosEmFalta == null ? '—' : numero(d.periodosEmFalta) },
      { rotulo: 'Última calibração', valor: d.ultimaCalibracao ? data(d.ultimaCalibracao) : 'Nunca' },
    ]} />
    <Bloco>
      <Cabecalho kicker="FONTES" titulo="Estado das fontes de chuva">A referência de cada parcela é a estação INAMET a menos de 20 km, na mesma província e com menos de 300 m de diferença de altitude. O INAMET é a fonte principal: só ele decide o índice e o pagamento. O GGPN (SPI-3, chuva em % do normal, NDVI e aptidão do solo) confirma o evento e o terreno, sem alterar o valor. O CHIRPS serve de comparação histórica e substitui o INAMET quando este falha.</Cabecalho>
      {(d.fontes?.length ?? 0) === 0 ? <Vazio titulo="Sem fontes registadas" /> : <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Fonte</th><th>Papel</th><th>Saúde</th><th className="num">Completude</th><th className="num">Locais</th><th>Última ingestão</th><th>Calibração</th></tr></thead><tbody>
        {d.fontes!.map((f) => <tr key={f.fonteDadosId}><td><strong>{f.nome}</strong><br /><small className="secundario">{f.codigo}{!f.activa && ' · inactiva'}</small></td><td>{f.papelNome ?? f.papel}</td><td><Etiqueta estado={f.saude} nome={f.saudeNome} /></td><td className="num">{percentagem((f.completudePct ?? 0) / 100)}</td><td className="num">{numero(f.locaisComDados ?? 0)}</td><td>{dataHora(f.ultimaIngestao)}{f.diasSemDados != null && <><br /><small className="secundario">{plural(f.diasSemDados, 'dia', 'dias')} sem dados</small></>}</td><td>{f.estadoCalibracao ?? '—'}</td></tr>)}
      </tbody></table></div>}
      <p className="secundario pequeno">Actualizado em {dataHora(d.geradoEm)}.</p>
    </Bloco>
  </>}</Conteudo>
}

function Cobertura() {
  const c = usePedido((s) => dados.coberturaResumo({ signal: s }), [])
  return <Conteudo pedido={c}>{(d) => <Bloco>
    <Cabecalho kicker="COBERTURA" titulo="Onde se pode vender">Mínimo para vender: {d.minimoParaVender}. Calculado em {dataHora(d.calculadoEm)}.</Cabecalho>
    <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Província</th><th>Estado</th><th>Vendável</th><th>Alertas</th></tr></thead><tbody>
      {(d.provincias ?? []).filter((p) => ehProvinciaMvp(p.codigo)).map((p) => <tr key={p.codigo}><td><strong>{p.nome}</strong></td><td><Etiqueta estado={p.estado} nome={p.estadoDescricao} /></td><td>{p.vendavel ? 'Sim' : 'Não'}</td><td className="secundario pequeno">{(p.alertas ?? []).join(' · ') || '—'}</td></tr>)}
    </tbody></table></div>
  </Bloco>}</Conteudo>
}

function Qualidade() {
  const s = useSessao()
  const q = usePedido((sig) => dados.qualidade({ signal: sig }), [])
  const c = usePedido((sig) => dados.conflitos('Pendente', { signal: sig }), [])
  const [erro, setErro] = useState('')
  const [motivo, setMotivo] = useState('')
  async function resolver(id: string, escolha: 'gravado' | 'novo' | 'rejeitar') {
    setErro('')
    try { await dados.resolverConflito(id, { escolha, motivo }); c.recarregar(); q.recarregar(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) }
  }
  return <div className="pilha-g">
    <Conteudo pedido={q}>{(d) => <>
      <Metricas itens={[{ rotulo: 'Estações críticas', valor: numero(d.estacoesCriticas ?? 0) }, { rotulo: 'Estações degradadas', valor: numero(d.estacoesDegradadas ?? 0) }, { rotulo: 'Conflitos pendentes', valor: numero(d.conflitosPendentes ?? 0) }, { rotulo: 'Janela', valor: plural(d.janelaDias ?? 0, 'dia', 'dias') }]} />
      {(d.alertas ?? []).map((a) => <p key={a} className="secundario"><Icone nome="info" tamanho={15} /> {a}</p>)}
    </>}</Conteudo>
    <Bloco>
      <Cabecalho kicker="CONFLITOS" titulo="Valores em conflito">Quando uma nova leitura contradiz a gravada, escolha qual fica e diga porquê.</Cabecalho>
      <label className="campo"><span>Motivo (obrigatório para resolver)</span><input value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label>
      <Conteudo pedido={c} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem conflitos pendentes" /> : null}>
        {(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Fonte · local</th><th>Período</th><th className="num">Gravado</th><th className="num">Novo</th><th /></tr></thead><tbody>
          {l.map((x) => <tr key={x.id}><td>{x.fonteCodigo} · {x.localCodigo} <MarcaLocal codigo={x.localCodigo} /></td><td>{data(x.inicio)} a {data(x.fim)}</td><td className="num">{x.milimetrosGravado == null ? '—' : mm(x.milimetrosGravado)}</td><td className="num">{x.milimetrosNovo == null ? '—' : mm(x.milimetrosNovo)}</td>
            <td>{temPermissao(s, 'PodeCarregarDados') && <div className="linha"><button className="botao-texto" disabled={motivo.trim().length < 5} onClick={() => resolver(x.id!, 'gravado')}>Manter gravado</button><button className="botao-texto" disabled={motivo.trim().length < 5} onClick={() => resolver(x.id!, 'novo')}>Usar novo</button></div>}</td></tr>)}
        </tbody></table></div>}
      </Conteudo>
      {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
    </Bloco>
    <Quarentena />
  </div>
}

/** Leituras negativas ou acima do máximo diário (Anexo A.7): não contam até o Operador decidir. */
function Quarentena() {
  const s = useSessao()
  const l = usePedido((sig) => dados.quarentena({ signal: sig }), [])
  const [motivo, setMotivo] = useState('')
  const [erro, setErro] = useState('')
  async function decidir(id: string, confirmar: boolean) {
    setErro('')
    try { await dados.decidirQuarentena(id, { confirmar, motivo }); setMotivo(''); l.recarregar(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) }
  }
  const pode = temPermissao(s, 'PodeDecidir')
  return <Bloco>
    <Cabecalho kicker="QUARENTENA" titulo="Leituras fora do possível">Valores negativos ou acima do máximo por dia não contam para o índice até o Operador decidir.</Cabecalho>
    <Conteudo pedido={l} vazio={(x) => x.length === 0 ? <Vazio titulo="Nenhuma leitura em quarentena" /> : null}>{(x) => <>
      {pode && <label className="campo"><span>Motivo (obrigatório para decidir)</span><input value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label>}
      <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Estação</th><th>Dia</th><th className="num">Valor</th><th /></tr></thead><tbody>
        {x.map((r) => <tr key={r.id}><td>{r.estacaoNome} <MarcaEstacao virtual={r.estacaoVirtual} /></td><td>{data(r.data)}</td><td className="num">{mm(r.milimetros ?? 0)}</td><td>{pode && <div className="linha"><button className="botao-texto" disabled={motivo.trim().length < 5} onClick={() => decidir(r.id!, true)}>Confirmar valor</button><button className="botao-texto" disabled={motivo.trim().length < 5} onClick={() => decidir(r.id!, false)}>Apagar leitura</button></div>}</td></tr>)}
      </tbody></table></div>
    </>}</Conteudo>
    {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
  </Bloco>
}

function Ficheiros() {
  const fontes = usePedido((s) => dados.fontes({ signal: s }), [])
  const provincias = usePedido((s) => catalogos.provinciasDetalhadas({ signal: s }), [])
  const filtradas = (provincias.dados?.provincias ?? []).filter((p): p is ProvinciaCatalogoItem => ehProvinciaMvp(p.codigo) && Boolean(p.nome))
  const listaProvincias = filtradas.length > 0 ? filtradas : PROVINCIAS_MVP_OPCOES
  const [form, setForm] = useState({ fonteId: '', provincia: '' as Provincia | '', municipio: '' })
  const municipiosDisponiveis = municipiosDaProvincia(form.provincia, listaProvincias)
  const [ficheiro, setFicheiro] = useState<File | null>(null)
  const [previa, setPrevia] = useState<PreviaFicheiroDadosResponse | null>(null)
  const [msg, setMsg] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const [versao, setVersao] = useState(0)
  async function enviar() {
    if (!ficheiro) return
    setMsg(''); setOcupado(true)
    try {
      const fd = new FormData(); fd.append('fonteId', form.fonteId); fd.append('provincia', form.provincia); fd.append('municipio', form.municipio); fd.append('ficheiro', ficheiro)
      setPrevia(await dados.enviarFicheiro(fd))
    } catch (x) { setMsg(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  async function decidir(aceitar: boolean) {
    if (!previa?.loteId) return
    setMsg(''); setOcupado(true)
    try {
      if (aceitar) { await dados.aceitarLote(previa.loteId); setMsg('Lote aceite: as observações foram gravadas.') } else { await dados.rejeitarLote(previa.loteId, 'Rejeitado na prévia pelo operador'); setMsg('Lote rejeitado: nada foi gravado.') }
      setPrevia(null); setFicheiro(null); setVersao((v) => v + 1); dadosMudaram()
    } catch (x) { setMsg(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return <div className="pilha-g">
    <Bloco>
      <Cabecalho kicker="CARREGAR" titulo="Carregar um ficheiro de chuva"></Cabecalho>
      <div className="pilha">
        <label className="campo"><span>Fonte</span><select value={form.fonteId} onChange={(e) => setForm({ ...form, fonteId: e.target.value })}><option value="">Escolha…</option>{(fontes.dados ?? []).filter((f) => f.activa || f.codigo === 'INAMET').filter((f) => f.tipoAdapter !== 'Era5OpenMeteo').map((f) => <option key={f.id} value={f.id}>{f.nome}{['INAMET', 'GGPEN'].includes(f.codigo ?? '') ? ' · Crítica' : ''}{!f.activa ? ' · inactiva' : ''}</option>)}</select></label>
        <label className="campo"><span>Província</span><select value={form.provincia} onChange={(e) => setForm({ ...form, provincia: e.target.value as Provincia | '', municipio: '' })}><option value="">Escolha a província…</option>{listaProvincias.map((p) => <option key={p.codigo} value={p.codigo}>{p.nome}</option>)}</select></label>
        <label className="campo"><span>Município</span><select disabled={!form.provincia} value={form.municipio} onChange={(e) => setForm({ ...form, municipio: e.target.value })}><option value="">{form.provincia ? 'Escolha o município…' : 'Escolha a província primeiro'}</option>{municipiosDisponiveis.map((m) => <option key={m} value={m}>{m}</option>)}</select></label>
        <label className="campo"><span>Ficheiro CSV</span><input type="file" accept=".csv,text/csv" onChange={(e) => setFicheiro(e.target.files?.[0] ?? null)} /></label>
        <button className="botao" disabled={ocupado || !ficheiro || !form.fonteId || !form.provincia || !form.municipio} onClick={enviar}>Ver prévia</button>
      </div>
      {previa && <div className="pilha">
        <Cabecalho kicker="PRÉVIA" titulo={previa.ficheiro?.nome ?? 'Ficheiro'} accoes={<Etiqueta estado={previa.estadoLote} />}>Expira {dataHora(previa.expiraEm)} · formato {previa.formato}{previa.jaImportado && ' · já importado'}</Cabecalho>
        {previa.resumo && <Campos itens={[['Linhas', numero(previa.resumo.linhas ?? 0)], ['Válidas', numero(previa.resumo.validas ?? 0)], ['Suspeitas', numero(previa.resumo.suspeitas ?? 0)], ['Rejeitadas', numero(previa.resumo.rejeitadas ?? 0)], ['Em falta', numero(previa.resumo.emFalta ?? 0)], ['Conflitos em quarentena', numero(previa.resumo.conflitosEmQuarentena ?? 0)]]} />}
        {(previa.erros ?? []).map((e) => <p key={e} className="estado-erro">{e}</p>)}
        {(previa.avisos ?? []).map((a) => <p key={a} className="secundario pequeno">{a}</p>)}
        <div className="linha"><button className="botao" disabled={ocupado || !previa.podeAceitar} onClick={() => decidir(true)}>Aceitar e gravar</button><button className="botao botao-sec" disabled={ocupado} onClick={() => decidir(false)}>Rejeitar</button></div>
      </div>}
      {msg && <p role="status">{msg}</p>}
    </Bloco>
    <Bloco>
      <Cabecalho titulo="Ficheiros recebidos" />
      <ListaPaginada key={versao} carregar={(p, t, s) => dados.ficheiros(p, t, { signal: s })} singular="ficheiro" pluralNome="ficheiros" vazio={{ titulo: 'Nenhum ficheiro recebido' }}>
        {(itens) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Ficheiro</th><th>Contrato</th><th className="num">Tamanho</th><th>Recebido</th><th>Uso</th></tr></thead><tbody>
          {itens.map((f) => <tr key={f.hash}><td><strong>{f.nome}</strong><br /><small className="secundario">{f.hash?.slice(0, 12)}…</small></td><td>{f.contrato}</td><td className="num">{numero(Math.round((f.tamanhoBytes ?? 0) / 1024))} KB</td><td>{dataHora(f.recebidoEm)}<br /><small className="secundario">{f.recebidoPor}</small></td><td>{f.usoPermitidoNome ?? f.usoPermitido}</td></tr>)}
        </tbody></table></div>}
      </ListaPaginada>
    </Bloco>
  </div>
}

function Trabalhos({ tipo }: { tipo: 'backtest' | 'calibracao' }) {
  const s = useSessao()
  const [versao, setVersao] = useState(0)
  const [msg, setMsg] = useState('')
  const [comparacao, setComparacao] = useState<ComparacaoFontesResponse | null>(null)
  const [erroComparacao, setErroComparacao] = useState('')
  const estacoes = usePedido(tipo === 'backtest' ? (sig) => dados.estacoes({ signal: sig }) : null, [tipo])
  const fontes = usePedido((sig) => dados.fontes({ signal: sig }), [])
  const [bt, setBt] = useState({ localObservacaoId: '', fonteDadosId: '', anoInicio: '2000', anoFim: '2024' })
  const [comp, setComp] = useState({ principalId: '', confirmacaoId: '', regiao: 'CentroSul' as RegiaoClimatica, inicio: '2025-01-01', fim: '2025-12-31' })
  const candidatas = fontes.dados ?? []
  const principais = candidatas.filter((f) => f.papel === 'Principal' && f.activa)
  const confirmacoes = candidatas.filter((f) => (f.papel === 'Confirmacao' || f.papel === 'Sombra') && f.activa)
  async function comparar() {
    setErroComparacao(''); setComparacao(null)
    try { setComparacao(await dados.compararFontes(comp.principalId, { contra: comp.confirmacaoId, regiao: comp.regiao, inicio: comp.inicio, fim: comp.fim })) }
    catch (x) { setErroComparacao(mensagemDeErro(x)) }
  }
  async function lancar() {
    setMsg('')
    try {
      if (tipo === 'backtest') await dados.executarBacktest({ localObservacaoId: bt.localObservacaoId, fonteDadosId: bt.fonteDadosId, anoInicio: Number(bt.anoInicio), anoFim: Number(bt.anoFim), mesInicio: 11, diaInicio: 1, duracaoDias: 120 })
      else await dados.executarCalibracao({ referenciaFonteDadosId: bt.fonteDadosId, inicio: `${bt.anoInicio}-01-01`, fim: `${bt.anoFim}-12-31` })
      setMsg('Trabalho lançado; acompanhe o estado na lista.'); setVersao((v) => v + 1)
    } catch (x) { setMsg(mensagemDeErro(x)) }
  }
  const carregar = (p: number, t: number, sig: AbortSignal) => (tipo === 'backtest' ? dados.backtests(p, t, { signal: sig }) : dados.calibracoes(p, t, { signal: sig }))
  return <div className="pilha-g">
    {temPermissao(s, 'PodeCarregarDados') && <Bloco>
      <Cabecalho titulo={tipo === 'backtest' ? 'Lançar backtest' : 'Lançar calibração'}>{tipo === 'backtest' ? 'Recalcula as apólices passadas com a série histórica de uma estação (Nov., 120 dias).' : 'Compara as fontes com a de referência no período.'}</Cabecalho>
      <div className="pilha">
        {tipo === 'backtest' && <label className="campo"><span>Estação</span><select value={bt.localObservacaoId} onChange={(e) => setBt({ ...bt, localObservacaoId: e.target.value })}><option value="">Escolha…</option>{(estacoes.dados ?? []).filter((x) => ehProvinciaMvp(x.provincia)).map((x) => <option key={x.id} value={x.id}>{x.nome} · {x.virtual ? 'virtual' : 'medida'} · {x.provinciaNome}</option>)}</select></label>}
        <label className="campo"><span>{tipo === 'backtest' ? 'Fonte' : 'Fonte de referência'}</span><select value={bt.fonteDadosId} onChange={(e) => setBt({ ...bt, fonteDadosId: e.target.value })}><option value="">Escolha…</option>{candidatas.map((f) => <option key={f.id} value={f.id}>{f.nome}</option>)}</select></label>
        <div className="duas-colunas"><label className="campo"><span>Desde (ano)</span><input inputMode="numeric" value={bt.anoInicio} onChange={(e) => setBt({ ...bt, anoInicio: e.target.value })} /></label><label className="campo"><span>Até (ano)</span><input inputMode="numeric" value={bt.anoFim} onChange={(e) => setBt({ ...bt, anoFim: e.target.value })} /></label></div>
        <button className="botao" disabled={!bt.fonteDadosId || (tipo === 'backtest' && !bt.localObservacaoId)} onClick={lancar}>Lançar</button>
        {msg && <p role="status">{msg}</p>}
      </div>
    </Bloco>}
    {tipo === 'calibracao' && <Bloco>
      <Cabecalho kicker="VALIDAÇÃO CRUZADA" titulo="Comparar fonte principal e confirmação">Compara chuva agregada por pêntada nos locais da região. É necessário que ambas as fontes já tenham dados no período.</Cabecalho>
      <div className="duas-colunas">
        <label className="campo"><span>Fonte principal</span><select value={comp.principalId} onChange={(e) => setComp({ ...comp, principalId: e.target.value })}><option value="">Escolha…</option>{principais.map((f) => <option key={f.id} value={f.id}>{f.nome}</option>)}</select></label>
        <label className="campo"><span>Fonte de confirmação</span><select value={comp.confirmacaoId} onChange={(e) => setComp({ ...comp, confirmacaoId: e.target.value })}><option value="">Escolha…</option>{confirmacoes.filter((f) => f.id !== comp.principalId).map((f) => <option key={f.id} value={f.id}>{f.nome}</option>)}</select></label>
        <label className="campo"><span>Região</span><select value={comp.regiao} onChange={(e) => setComp({ ...comp, regiao: e.target.value as RegiaoClimatica })}>{REGIOES.map((r) => <option key={r.codigo} value={r.codigo}>{r.nome}</option>)}</select></label>
        <label className="campo"><span>Início</span><input type="date" value={comp.inicio} onChange={(e) => setComp({ ...comp, inicio: e.target.value })} /></label>
        <label className="campo"><span>Fim</span><input type="date" value={comp.fim} onChange={(e) => setComp({ ...comp, fim: e.target.value })} /></label>
      </div>
      <button className="botao" disabled={!comp.principalId || !comp.confirmacaoId || comp.inicio > comp.fim} onClick={() => void comparar()}>Comparar fontes</button>
      {erroComparacao && <p className="estado estado-erro" role="alert">{erroComparacao}</p>}
      {comparacao && <div className="pilha">
        <p role="status">{comparacao.explicacao}</p>
        <Metricas itens={[
          { rotulo: 'Pêntadas comparadas', valor: numero(comparacao.resumo?.pentadasComparadas ?? 0), nota: `${numero(comparacao.resumo?.pentadasEmFalta ?? 0)} com pelo menos um valor em falta` },
          { rotulo: 'Completude', valor: percentagem((comparacao.resumo?.completudePct ?? 0) / 100) },
          { rotulo: 'Viés médio', valor: comparacao.resumo?.viesMedio == null ? '—' : `${mm(comparacao.resumo.viesMedio)} · principal − confirmação` },
          { rotulo: 'EAM / RMSE', valor: comparacao.resumo?.eamMm == null ? '—' : `${mm(comparacao.resumo.eamMm)} / ${mm(comparacao.resumo.rmseMm ?? 0)}` },
          { rotulo: 'Correlação', valor: comparacao.resumo?.correlacao == null ? '—' : comparacao.resumo.correlacao.toFixed(3) },
        ]} />
        <p className="secundario pequeno">{comparacao.metodo}</p>
        {(comparacao.linhas?.length ?? 0) > 0 ? <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Local</th><th>Período</th><th className="num">{comparacao.fonteA}</th><th className="num">{comparacao.fonteB}</th><th className="num">Diferença</th></tr></thead><tbody>
          {comparacao.linhas!.map((l, i) => <tr key={`${l.localCodigo}-${l.inicio}-${i}`}><td>{l.localCodigo} <MarcaLocal codigo={l.localCodigo} /></td><td>{l.inicio} a {l.fim}</td><td className="num">{l.milimetrosA == null ? '—' : mm(l.milimetrosA)}</td><td className="num">{l.milimetrosB == null ? '—' : mm(l.milimetrosB)}</td><td className="num">{l.diferenca == null ? '—' : mm(l.diferenca)}</td></tr>)}
        </tbody></table></div> : <Vazio titulo="Sem períodos com dados nas duas fontes" />}
      </div>}
    </Bloco>}
    <Bloco>
      <Cabecalho titulo={tipo === 'backtest' ? 'Backtests' : 'Calibrações'} />
      <ListaPaginada key={`${tipo}-${versao}`} carregar={carregar} deps={[tipo]} singular="trabalho" pluralNome="trabalhos" vazio={{ titulo: 'Nenhum trabalho lançado' }}>
        {(itens: TrabalhoResponse[]) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Lançado</th><th>Por</th><th>Estado</th><th className="num">Progresso</th><th>Terminado</th><th>Mensagens</th></tr></thead><tbody>
          {itens.map((t) => <tr key={t.id}><td>{dataHora(t.criadoEm)}</td><td>{t.criadoPor}</td><td><Etiqueta estado={t.estado} /></td><td className="num">{percentagem((t.progresso ?? 0) / 100)}</td><td>{dataHora(t.terminadoEm)}</td><td className="secundario pequeno">{(t.mensagens ?? []).slice(-2).join(' · ')}</td></tr>)}
        </tbody></table></div>}
      </ListaPaginada>
    </Bloco>
  </div>
}
