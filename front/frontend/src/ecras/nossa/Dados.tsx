<<<<<<< HEAD
/** N08 dados climáticos: 5 separadores (fontes de dados, cobertura, qualidade, backtest, calibração). */
import { useState } from 'react'
import { dados } from '../../api/servicos'
import type { ComparacaoFontesResponse, RegiaoClimatica, TrabalhoResponse } from '../../api/openapi-tipos'
import { ehProvinciaMvp } from '../../dominio/mvp'
=======
/** N08 dados climáticos: 6 separadores (estado, cobertura, qualidade, ficheiros, backtest, calibração). */
import { useState, type FormEvent } from 'react'
import { catalogos, dados } from '../../api/servicos'
import type { ComparacaoFontesResponse, EstadoTrabalho, Granularidade, PreviaFicheiroDadosResponse, Provincia, RegiaoClimatica, TipoFonteDados } from '../../api/openapi-tipos'
import { ehProvinciaMvp, municipiosDaProvincia, PROVINCIAS_MVP_OPCOES, type ProvinciaCatalogoItem } from '../../dominio/mvp'
>>>>>>> front/ajustes
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { temPermissao, useSessao } from '../../estado/sessao'
<<<<<<< HEAD
import { dadosMudaram } from '../../estado/dados'
import { FontesDados } from './FontesDados'
import { Bloco, Cabecalho, data, dataHora, Etiqueta, ListaPaginada, mensagemDeErro, mm, Metricas, numero, percentagem, plural, Separadores, MarcaEstacao, MarcaLocal } from '../kit'
=======
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { contemTexto } from '../../dominio/busca'
import { Erro, JanelaModal, ListaFiltrada, opcoesDe, useAccao } from './comum'
import { Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, mensagemDeErro, mm, Metricas, numero, percentagem, plural, Separadores } from '../kit'
>>>>>>> front/ajustes

type Aba = 'fontes' | 'cobertura' | 'qualidade' | 'backtest' | 'calibracao'
const ABAS: [Aba, string][] = [['fontes', 'Fontes de dados'], ['cobertura', 'Cobertura'], ['qualidade', 'Qualidade'], ['backtest', 'Backtest'], ['calibracao', 'Calibração']]
const REGIOES: { codigo: RegiaoClimatica; nome: string }[] = [
  { codigo: 'Noroeste', nome: 'Noroeste' }, { codigo: 'Nordeste', nome: 'Nordeste' }, { codigo: 'CentroOeste', nome: 'Centro-Oeste' },
  { codigo: 'CentroLeste', nome: 'Centro-Leste' }, { codigo: 'Sudoeste', nome: 'Sudoeste' }, { codigo: 'CentroSul', nome: 'Centro-Sul' },
  { codigo: 'Sudeste', nome: 'Sudeste' },
]

export function HubDados() {
  const [aba, setAba] = useState<Aba>('fontes')
  return (
    <div className="pilha-g">
      <Separadores abas={ABAS} activa={aba} onMudar={setAba} />
      {aba === 'fontes' && <FontesDados />}
      {aba === 'cobertura' && <Cobertura />}
      {aba === 'qualidade' && <Qualidade />}
<<<<<<< HEAD
      {aba === 'backtest' && <Trabalhos tipo="backtest" />}
      {aba === 'calibracao' && <Trabalhos tipo="calibracao" />}
=======
      {aba === 'ficheiros' && <Ficheiros />}
      {aba === 'backtest' && <Trabalhos key="backtest" tipo="backtest" />}
      {aba === 'calibracao' && <Trabalhos key="calibracao" tipo="calibracao" />}
>>>>>>> front/ajustes
    </div>
  )
}

<<<<<<< HEAD
=======
function Estado() {
  const sessao = useSessao()
  const e = usePedido((s) => dados.estado({ signal: s }), [])
  const [registar, setRegistar] = useState(false)
  const [texto, setTexto] = useState('')
  const [papel, setPapel] = useState('')
  const [saude, setSaude] = useState('')
  return <Conteudo pedido={e}>{(d) => <>
    <Metricas itens={[
      { rotulo: 'Qualidade média', icone: 'grafico', tom: 'folha', valor: d.qualidadeMediaPct == null ? '—' : percentagem(d.qualidadeMediaPct / 100), nota: `mínimo ${percentagem((d.limiarQualidadeMinimoPct ?? 0) / 100)} · ${plural(d.janelaQualidadeDias ?? 0, 'dia', 'dias')}` },
      { rotulo: 'Conflitos pendentes', icone: 'balanca', tom: 'ambar', valor: numero(d.conflitosPendentes ?? 0) },
      { rotulo: 'Períodos em falta', icone: 'calendario', tom: 'coral', valor: d.periodosEmFalta == null ? '—' : numero(d.periodosEmFalta) },
      { rotulo: 'Última calibração', icone: 'actualizar', tom: 'violeta', valor: d.ultimaCalibracao ? data(d.ultimaCalibracao) : 'Nunca' },
    ]} />
    <Bloco>
      <Cabecalho kicker="FONTES" titulo="Estado das fontes de chuva" accoes={temPermissao(sessao, 'PodeConfigurar') && <button type="button" className="botao" onClick={() => setRegistar(true)}><Icone nome="mais" tamanho={16} /> Registar fonte</button>}>Só a fonte Principal decide; CHIRPS (satélite) é apoio e nunca decide.</Cabecalho>
      {(d.fontes?.length ?? 0) === 0 ? <Vazio titulo="Sem fontes registadas" /> : <ListaFiltrada rotulo="Pesquisar por nome ou código da fonte" texto={texto} onTexto={setTexto} total={d.fontes!.length} singular="fonte" pluralNome="fontes"
        filtros={[
          { nome: 'Filtrar por papel', todos: 'Todos os papéis', valor: papel, opcoes: opcoesDe(d.fontes!.map((f) => f.papelNome ?? f.papel)), onMudar: setPapel },
          { nome: 'Filtrar por saúde', todos: 'Todos os estados de saúde', valor: saude, opcoes: opcoesDe(d.fontes!.map((f) => f.saudeNome ?? f.saude)), onMudar: setSaude },
        ]}
        itens={d.fontes!.filter((f) => (!papel || (f.papelNome ?? f.papel) === papel) && (!saude || (f.saudeNome ?? f.saude) === saude) && contemTexto(texto, [f.nome, f.codigo]))}>{(visiveis) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Fonte</th><th>Papel</th><th>Saúde</th><th className="num">Completude</th><th className="num">Locais</th><th>Última ingestão</th><th>Calibração</th></tr></thead><tbody>
        {visiveis.map((f) => <tr key={f.fonteDadosId}><td><strong>{f.nome}</strong><br /><small className="secundario">{f.codigo}{!f.activa && ' · inactiva'}</small></td><td>{f.papelNome ?? f.papel}</td><td><Etiqueta estado={f.saude} nome={f.saudeNome} /></td><td className="num">{percentagem((f.completudePct ?? 0) / 100)}</td><td className="num">{numero(f.locaisComDados ?? 0)}</td><td>{dataHora(f.ultimaIngestao)}{f.diasSemDados != null && <><br /><small className="secundario">{plural(f.diasSemDados, 'dia', 'dias')} sem dados</small></>}</td><td>{f.estadoCalibracao ?? '—'}</td></tr>)}
      </tbody></table></div>}</ListaFiltrada>}
      <p className="secundario pequeno">Actualizado em {dataHora(d.geradoEm)}.</p>
      {registar && <RegistarFonte onFechar={() => setRegistar(false)} />}
    </Bloco>
  </>}</Conteudo>
}

/** A fonte nova entra sempre em quarentena e em sombra: não decide nada até ser homologada. */
function RegistarFonte({ onFechar }: { onFechar: () => void }) {
  const a = useAccao()
  const [nova, setNova] = useState({ codigo: '', nome: '', tipo: 'Estacao' as TipoFonteDados, resolucaoTemporal: 'Diaria' as Granularidade, licenca: '', justificacao: '' })
  const fechar = () => { if (!a.ocupado) onFechar() }
  function registar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    const codigo = nova.codigo.trim().toUpperCase()
    const nome = nova.nome.trim()
    if (!/^[A-Z0-9][A-Z0-9_-]{1,39}$/.test(codigo)) { a.setErro('O código tem de 2 a 40 caracteres: letras sem acentos, números, - e _.'); return }
    if (!nome) { a.setErro('Indique o nome da fonte.'); return }
    void a.correr(() => dados.criarFonte({ ...nova, codigo, nome, licenca: nova.licenca.trim() || null, justificacao: nova.justificacao.trim() || null }), () => {
      mostrarToast({ titulo: 'Fonte registada', texto: `${nome} entrou em quarentena.`, tom: 'folha' }); onFechar()
    })
  }
  return <JanelaModal tituloId="registar-fonte-titulo" onFechar={fechar}>
    <form className="dialogo-fazenda-form" onSubmit={registar}>
      <header><p className="agricultor-mini-kicker">N08 · NOVA FONTE</p><h2 id="registar-fonte-titulo">Registar fonte de chuva</h2><p className="secundario">Entra em quarentena e só pode decidir depois de homologada.</p></header>
      <label className="campo"><span>Código</span><input required autoFocus maxLength={40} placeholder="Ex.: INAMET-EVENTO" value={nova.codigo} onChange={(e) => setNova({ ...nova, codigo: e.target.value })} /></label>
      <label className="campo"><span>Nome</span><input required maxLength={150} value={nova.nome} onChange={(e) => setNova({ ...nova, nome: e.target.value })} /></label>
      <label className="campo"><span>Tipo</span><select value={nova.tipo} onChange={(e) => setNova({ ...nova, tipo: e.target.value as TipoFonteDados })}><option value="Estacao">Estação meteorológica</option><option value="Grelha">Grelha de satélite</option><option value="Reanalise">Reanálise</option></select></label>
      <label className="campo"><span>Frequência dos dados</span><select value={nova.resolucaoTemporal} onChange={(e) => setNova({ ...nova, resolucaoTemporal: e.target.value as Granularidade })}><option value="Diaria">Diária</option><option value="Pentada">Pêntada (5 dias)</option><option value="Decada">Década (10 dias)</option><option value="Mensal">Mensal</option></select></label>
      <label className="campo"><span>Licença (opcional)</span><input value={nova.licenca} onChange={(e) => setNova({ ...nova, licenca: e.target.value })} /></label>
      <label className="campo"><span>Justificação (opcional)</span><input value={nova.justificacao} onChange={(e) => setNova({ ...nova, justificacao: e.target.value })} /></label>
      <Erro texto={a.erro} />
      <div className="dialogo-accoes"><button type="button" className="botao botao-sec" disabled={a.ocupado} onClick={fechar}>Cancelar</button><button className="botao" disabled={a.ocupado}>{a.ocupado ? 'A registar…' : 'Registar fonte'}</button></div>
    </form>
  </JanelaModal>
}

>>>>>>> front/ajustes
function Cobertura() {
  const c = usePedido((s) => dados.coberturaResumo({ signal: s }), [])
  const [texto, setTexto] = useState('')
  const [estado, setEstado] = useState('')
  const [vendavel, setVendavel] = useState('')
  return <Conteudo pedido={c}>{(d) => {
    const provincias = (d.provincias ?? []).filter((p) => ehProvinciaMvp(p.codigo))
    return <Bloco>
      <Cabecalho kicker="COBERTURA" titulo="Onde se pode vender">Mínimo para vender: {d.minimoParaVender}. Calculado em {dataHora(d.calculadoEm)}.</Cabecalho>
      <ListaFiltrada rotulo="Pesquisar por província ou alerta" texto={texto} onTexto={setTexto} total={provincias.length} singular="província" pluralNome="províncias"
        filtros={[
          { nome: 'Filtrar por estado', todos: 'Todos os estados', valor: estado, opcoes: opcoesDe(provincias.map((p) => p.estadoDescricao ?? p.estado)), onMudar: setEstado },
          { nome: 'Filtrar por venda', todos: 'Vendáveis e não vendáveis', valor: vendavel, opcoes: [{ valor: 'sim', nome: 'Vendáveis' }, { valor: 'nao', nome: 'Não vendáveis' }], onMudar: setVendavel },
        ]}
        itens={provincias.filter((p) => (!estado || (p.estadoDescricao ?? p.estado) === estado) && (!vendavel || !!p.vendavel === (vendavel === 'sim')) && contemTexto(texto, [p.nome, ...(p.alertas ?? [])]))}>
        {(visiveis) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Província</th><th>Estado</th><th>Vendável</th><th>Alertas</th></tr></thead><tbody>
          {visiveis.map((p) => <tr key={p.codigo}><td><strong>{p.nome}</strong></td><td><Etiqueta estado={p.estado} nome={p.estadoDescricao} /></td><td>{p.vendavel ? 'Sim' : 'Não'}</td><td className="secundario pequeno">{(p.alertas ?? []).join(' · ') || '—'}</td></tr>)}
        </tbody></table></div>}
      </ListaFiltrada>
    </Bloco>
  }}</Conteudo>
}

function Qualidade() {
  const s = useSessao()
  const q = usePedido((sig) => dados.qualidade({ signal: sig }), [])
  const c = usePedido((sig) => dados.conflitos('Pendente', { signal: sig }), [])
  const [erro, setErro] = useState('')
  const [motivo, setMotivo] = useState('')
  const [texto, setTexto] = useState('')
  const [fonte, setFonte] = useState('')
  async function resolver(id: string, escolha: 'gravado' | 'novo' | 'rejeitar') {
    setErro('')
    try { await dados.resolverConflito(id, { escolha, motivo }); c.recarregar(); q.recarregar(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) }
  }
  return <div className="pilha-g">
    <Conteudo pedido={q}>{(d) => <>
      <Metricas itens={[{ rotulo: 'Estações críticas', icone: 'aviso', tom: 'coral', valor: numero(d.estacoesCriticas ?? 0) }, { rotulo: 'Estações degradadas', icone: 'ligacao', tom: 'violeta', valor: numero(d.estacoesDegradadas ?? 0) }, { rotulo: 'Conflitos pendentes', icone: 'balanca', tom: 'ambar', valor: numero(d.conflitosPendentes ?? 0) }, { rotulo: 'Janela', icone: 'calendario', tom: 'azul', valor: plural(d.janelaDias ?? 0, 'dia', 'dias') }]} />
      {(d.alertas ?? []).map((a) => <p key={a} className="secundario"><Icone nome="info" tamanho={15} /> {a}</p>)}
    </>}</Conteudo>
    <Bloco>
      <Cabecalho kicker="CONFLITOS" titulo="Valores em conflito">Quando uma nova leitura contradiz a gravada, escolha qual fica e diga porquê.</Cabecalho>
      <label className="campo"><span>Motivo (obrigatório para resolver)</span><input value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label>
      <Conteudo pedido={c} vazio={(l) => l.length === 0 ? <Vazio titulo="Sem conflitos pendentes" /> : null}>
<<<<<<< HEAD
        {(l) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Fonte · local</th><th>Período</th><th className="num">Gravado</th><th className="num">Novo</th><th /></tr></thead><tbody>
          {l.map((x) => <tr key={x.id}><td>{x.fonteCodigo} · {x.localCodigo} <MarcaLocal codigo={x.localCodigo} /></td><td>{data(x.inicio)} a {data(x.fim)}</td><td className="num">{x.milimetrosGravado == null ? '—' : mm(x.milimetrosGravado)}</td><td className="num">{x.milimetrosNovo == null ? '—' : mm(x.milimetrosNovo)}</td>
=======
        {(l) => <ListaFiltrada rotulo="Pesquisar por fonte ou local" texto={texto} onTexto={setTexto} total={l.length} singular="conflito" pluralNome="conflitos"
          filtros={[{ nome: 'Filtrar por fonte', todos: 'Todas as fontes', valor: fonte, opcoes: opcoesDe(l.map((x) => x.fonteCodigo)), onMudar: setFonte }]}
          itens={l.filter((x) => (!fonte || x.fonteCodigo === fonte) && contemTexto(texto, [x.fonteCodigo, x.localCodigo]))}>{(visiveis) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Fonte · local</th><th>Período</th><th className="num">Gravado</th><th className="num">Novo</th><th /></tr></thead><tbody>
          {visiveis.map((x) => <tr key={x.id}><td>{x.fonteCodigo} · {x.localCodigo}</td><td>{data(x.inicio)} a {data(x.fim)}</td><td className="num">{x.milimetrosGravado == null ? '—' : mm(x.milimetrosGravado)}</td><td className="num">{x.milimetrosNovo == null ? '—' : mm(x.milimetrosNovo)}</td>
>>>>>>> front/ajustes
            <td>{temPermissao(s, 'PodeCarregarDados') && <div className="linha"><button className="botao-texto" disabled={motivo.trim().length < 5} onClick={() => resolver(x.id!, 'gravado')}>Manter gravado</button><button className="botao-texto" disabled={motivo.trim().length < 5} onClick={() => resolver(x.id!, 'novo')}>Usar novo</button></div>}</td></tr>)}
        </tbody></table></div>}</ListaFiltrada>}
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
  const [texto, setTexto] = useState('')
  const [estacao, setEstacao] = useState('')
  async function decidir(id: string, confirmar: boolean) {
    setErro('')
    try { await dados.decidirQuarentena(id, { confirmar, motivo }); setMotivo(''); l.recarregar(); dadosMudaram() } catch (x) { setErro(mensagemDeErro(x)) }
  }
  const pode = temPermissao(s, 'PodeDecidir')
  return <Bloco>
    <Cabecalho kicker="QUARENTENA" titulo="Leituras fora do possível">Valores negativos ou acima do máximo por dia não contam para o índice até o Operador decidir.</Cabecalho>
    <Conteudo pedido={l} vazio={(x) => x.length === 0 ? <Vazio titulo="Nenhuma leitura em quarentena" /> : null}>{(x) => <>
      {pode && <label className="campo"><span>Motivo (obrigatório para decidir)</span><input value={motivo} onChange={(e) => setMotivo(e.target.value)} /></label>}
<<<<<<< HEAD
      <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Estação</th><th>Dia</th><th className="num">Valor</th><th /></tr></thead><tbody>
        {x.map((r) => <tr key={r.id}><td>{r.estacaoNome} <MarcaEstacao virtual={r.estacaoVirtual} /></td><td>{data(r.data)}</td><td className="num">{mm(r.milimetros ?? 0)}</td><td>{pode && <div className="linha"><button className="botao-texto" disabled={motivo.trim().length < 5} onClick={() => decidir(r.id!, true)}>Confirmar valor</button><button className="botao-texto" disabled={motivo.trim().length < 5} onClick={() => decidir(r.id!, false)}>Apagar leitura</button></div>}</td></tr>)}
      </tbody></table></div>
=======
      <ListaFiltrada rotulo="Pesquisar por estação ou dia" texto={texto} onTexto={setTexto} total={x.length} singular="leitura" pluralNome="leituras"
        filtros={[{ nome: 'Filtrar por estação', todos: 'Todas as estações', valor: estacao, opcoes: opcoesDe(x.map((r) => r.estacaoNome)), onMudar: setEstacao }]}
        itens={x.filter((r) => (!estacao || r.estacaoNome === estacao) && contemTexto(texto, [r.estacaoNome, r.data, data(r.data)]))}>{(visiveis) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Estação</th><th>Dia</th><th className="num">Valor</th><th /></tr></thead><tbody>
        {visiveis.map((r) => <tr key={r.id}><td>{r.estacaoNome}</td><td>{data(r.data)}</td><td className="num">{mm(r.milimetros ?? 0)}</td><td>{pode && <div className="linha"><button className="botao-texto" disabled={motivo.trim().length < 5} onClick={() => decidir(r.id!, true)}>Confirmar valor</button><button className="botao-texto" disabled={motivo.trim().length < 5} onClick={() => decidir(r.id!, false)}>Apagar leitura</button></div>}</td></tr>)}
      </tbody></table></div>}</ListaFiltrada>
>>>>>>> front/ajustes
    </>}</Conteudo>
    {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
  </Bloco>
}

<<<<<<< HEAD
=======
function Ficheiros() {
  const s = useSessao()
  const lista = usePedido((sig) => dados.ficheiros({ signal: sig }), [])
  const [carregar, setCarregar] = useState(false)
  const [texto, setTexto] = useState('')
  const [contrato, setContrato] = useState('')
  const [uso, setUso] = useState('')
  return <Bloco>
    <Cabecalho kicker="FICHEIROS" titulo="Ficheiros recebidos" accoes={temPermissao(s, 'PodeCarregarDados') && <button type="button" className="botao" onClick={() => setCarregar(true)}><Icone nome="mais" tamanho={16} /> Carregar ficheiro</button>} />
    <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Nenhum ficheiro recebido" /> : null}>
      {(l) => <ListaFiltrada rotulo="Pesquisar por ficheiro ou por quem enviou" texto={texto} onTexto={setTexto} total={l.length} singular="ficheiro" pluralNome="ficheiros"
        filtros={[
          { nome: 'Filtrar por contrato', todos: 'Todos os contratos', valor: contrato, opcoes: opcoesDe(l.map((f) => f.contrato)), onMudar: setContrato },
          { nome: 'Filtrar por uso', todos: 'Todos os usos', valor: uso, opcoes: opcoesDe(l.map((f) => f.usoPermitidoNome ?? f.usoPermitido)), onMudar: setUso },
        ]}
        itens={l.filter((f) => (!contrato || f.contrato === contrato) && (!uso || (f.usoPermitidoNome ?? f.usoPermitido) === uso) && contemTexto(texto, [f.nome, f.contrato, f.recebidoPor, f.hash]))}>
        {(visiveis) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Ficheiro</th><th>Contrato</th><th className="num">Tamanho</th><th>Recebido</th><th>Uso</th></tr></thead><tbody>
          {visiveis.map((f) => <tr key={f.hash}><td><strong>{f.nome}</strong><br /><small className="secundario">{f.hash?.slice(0, 12)}…</small></td><td>{f.contrato}</td><td className="num">{numero(Math.round((f.tamanhoBytes ?? 0) / 1024))} KB</td><td>{dataHora(f.recebidoEm)}<br /><small className="secundario">{f.recebidoPor}</small></td><td>{f.usoPermitidoNome ?? f.usoPermitido}</td></tr>)}
        </tbody></table></div>}
      </ListaFiltrada>}
    </Conteudo>
    {carregar && <CarregarFicheiro onFechar={() => setCarregar(false)} />}
  </Bloco>
}

/** Dois passos na mesma janela: escolher o ficheiro e, na prévia, aceitar ou rejeitar. Nada é gravado antes de aceitar. */
function CarregarFicheiro({ onFechar }: { onFechar: () => void }) {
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
  const fechar = () => { if (!ocupado) onFechar() }
  async function enviar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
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
      if (aceitar) await dados.aceitarLote(previa.loteId)
      else await dados.rejeitarLote(previa.loteId, 'Rejeitado na prévia pelo operador')
      mostrarToast(aceitar ? { titulo: 'Lote aceite', texto: 'As observações foram gravadas.', tom: 'folha' } : { titulo: 'Lote rejeitado', texto: 'Nada foi gravado.', tom: 'milho' })
      dadosMudaram(); onFechar()
    } catch (x) { setMsg(mensagemDeErro(x)) } finally { setOcupado(false) }
  }
  return <JanelaModal tituloId="carregar-ficheiro-titulo" onFechar={fechar}>
    {!previa ? <form className="dialogo-fazenda-form" onSubmit={(e) => void enviar(e)}>
      <header><p className="agricultor-mini-kicker">N08 · NOVO FICHEIRO</p><h2 id="carregar-ficheiro-titulo">Carregar ficheiro de chuva</h2><p className="secundario">Vê primeiro uma prévia; só fica gravado se aceitar.</p></header>
      <label className="campo"><span>Fonte</span><select value={form.fonteId} onChange={(e) => setForm({ ...form, fonteId: e.target.value })}><option value="">Escolha…</option>{(fontes.dados ?? []).filter((f) => f.activa || f.codigo === 'INAMET').filter((f) => f.tipoAdapter !== 'Era5OpenMeteo').map((f) => <option key={f.id} value={f.id}>{f.nome}{['INAMET', 'GGPEN'].includes(f.codigo ?? '') ? ' · Crítica' : ''}{!f.activa ? ' · inactiva' : ''}</option>)}</select></label>
      <label className="campo"><span>Província</span><select value={form.provincia} onChange={(e) => setForm({ ...form, provincia: e.target.value as Provincia | '', municipio: '' })}><option value="">Escolha a província…</option>{listaProvincias.map((p) => <option key={p.codigo} value={p.codigo}>{p.nome}</option>)}</select></label>
      <label className="campo"><span>Município</span><select disabled={!form.provincia} value={form.municipio} onChange={(e) => setForm({ ...form, municipio: e.target.value })}><option value="">{form.provincia ? 'Escolha o município…' : 'Escolha a província primeiro'}</option>{municipiosDisponiveis.map((m) => <option key={m} value={m}>{m}</option>)}</select></label>
      <label className="campo"><span>Ficheiro CSV</span><input type="file" accept=".csv,text/csv" onChange={(e) => setFicheiro(e.target.files?.[0] ?? null)} /></label>
      <Erro texto={fontes.erro || msg} />
      <div className="dialogo-accoes"><button type="button" className="botao botao-sec" disabled={ocupado} onClick={fechar}>Cancelar</button><button className="botao" disabled={ocupado || !ficheiro || !form.fonteId || !form.provincia || !form.municipio}>{ocupado ? 'A enviar…' : 'Ver prévia'}</button></div>
    </form> : <section className="dialogo-fazenda-form">
      <header><p className="agricultor-mini-kicker">PRÉVIA</p><h2 id="carregar-ficheiro-titulo">{previa.ficheiro?.nome ?? 'Ficheiro'}</h2><p className="secundario">Expira {dataHora(previa.expiraEm)} · formato {previa.formato}{previa.jaImportado && ' · já importado'}</p></header>
      <div><Etiqueta estado={previa.estadoLote} /></div>
      {previa.resumo && <Campos itens={[['Linhas', numero(previa.resumo.linhas ?? 0)], ['Válidas', numero(previa.resumo.validas ?? 0)], ['Suspeitas', numero(previa.resumo.suspeitas ?? 0)], ['Rejeitadas', numero(previa.resumo.rejeitadas ?? 0)], ['Em falta', numero(previa.resumo.emFalta ?? 0)], ['Conflitos em quarentena', numero(previa.resumo.conflitosEmQuarentena ?? 0)]]} />}
      {(previa.erros ?? []).map((e) => <p key={e} className="estado-erro">{e}</p>)}
      {(previa.avisos ?? []).map((a) => <p key={a} className="secundario pequeno">{a}</p>)}
      <Erro texto={msg} />
      <div className="dialogo-accoes"><button type="button" className="botao botao-sec" disabled={ocupado} onClick={() => void decidir(false)}>Rejeitar</button><button type="button" className="botao" disabled={ocupado || !previa.podeAceitar} onClick={() => void decidir(true)}>Aceitar e gravar</button></div>
    </section>}
  </JanelaModal>
}

const ESTADOS_TRABALHO: Record<EstadoTrabalho, string> = { Pendente: 'Pendente', EmCurso: 'Em curso', Concluido: 'Concluído', Falhou: 'Falhou', Cancelado: 'Cancelado' }

>>>>>>> front/ajustes
function Trabalhos({ tipo }: { tipo: 'backtest' | 'calibracao' }) {
  const s = useSessao()
  const [lancar, setLancar] = useState(false)
  const [texto, setTexto] = useState('')
  const [estado, setEstado] = useState('')
  const lista = usePedido((sig) => (tipo === 'backtest' ? dados.backtests({ signal: sig }) : dados.calibracoes({ signal: sig })), [tipo])
  const [comparacao, setComparacao] = useState<ComparacaoFontesResponse | null>(null)
  const [erroComparacao, setErroComparacao] = useState('')
  const fontes = usePedido((sig) => dados.fontes({ signal: sig }), [])
  const [comp, setComp] = useState({ principalId: '', confirmacaoId: '', regiao: 'CentroSul' as RegiaoClimatica, inicio: '2025-01-01', fim: '2025-12-31' })
  const candidatas = fontes.dados ?? []
  const principais = candidatas.filter((f) => f.papel === 'Principal' && f.activa)
  const confirmacoes = candidatas.filter((f) => (f.papel === 'Confirmacao' || f.papel === 'Sombra') && f.activa)
  async function comparar() {
    setErroComparacao(''); setComparacao(null)
    try { setComparacao(await dados.compararFontes(comp.principalId, { contra: comp.confirmacaoId, regiao: comp.regiao, inicio: comp.inicio, fim: comp.fim })) }
    catch (x) { setErroComparacao(mensagemDeErro(x)) }
  }
  return <div className="pilha-g">
<<<<<<< HEAD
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
=======
>>>>>>> front/ajustes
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
          { rotulo: 'Pêntadas comparadas', icone: 'calendario', tom: 'azul', valor: numero(comparacao.resumo?.pentadasComparadas ?? 0), nota: `${numero(comparacao.resumo?.pentadasEmFalta ?? 0)} com pelo menos um valor em falta` },
          { rotulo: 'Completude', icone: 'certo', tom: 'folha', valor: percentagem((comparacao.resumo?.completudePct ?? 0) / 100) },
          { rotulo: 'Viés médio', icone: 'balanca', tom: 'ambar', valor: comparacao.resumo?.viesMedio == null ? '—' : `${mm(comparacao.resumo.viesMedio)} · principal − confirmação` },
          { rotulo: 'EAM / RMSE', icone: 'lista', tom: 'violeta', valor: comparacao.resumo?.eamMm == null ? '—' : `${mm(comparacao.resumo.eamMm)} / ${mm(comparacao.resumo.rmseMm ?? 0)}` },
          { rotulo: 'Correlação', icone: 'grafico', tom: 'terra', valor: comparacao.resumo?.correlacao == null ? '—' : comparacao.resumo.correlacao.toFixed(3) },
        ]} />
        <p className="secundario pequeno">{comparacao.metodo}</p>
        {(comparacao.linhas?.length ?? 0) > 0 ? <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Local</th><th>Período</th><th className="num">{comparacao.fonteA}</th><th className="num">{comparacao.fonteB}</th><th className="num">Diferença</th></tr></thead><tbody>
          {comparacao.linhas!.map((l, i) => <tr key={`${l.localCodigo}-${l.inicio}-${i}`}><td>{l.localCodigo} <MarcaLocal codigo={l.localCodigo} /></td><td>{l.inicio} a {l.fim}</td><td className="num">{l.milimetrosA == null ? '—' : mm(l.milimetrosA)}</td><td className="num">{l.milimetrosB == null ? '—' : mm(l.milimetrosB)}</td><td className="num">{l.diferenca == null ? '—' : mm(l.diferenca)}</td></tr>)}
        </tbody></table></div> : <Vazio titulo="Sem períodos com dados nas duas fontes" />}
      </div>}
    </Bloco>}
    <Bloco>
      <Cabecalho titulo={tipo === 'backtest' ? 'Backtests' : 'Calibrações'} accoes={temPermissao(s, 'PodeHomologar') && <button type="button" className="botao" onClick={() => setLancar(true)}><Icone nome="mais" tamanho={16} /> {tipo === 'backtest' ? 'Novo backtest' : 'Nova calibração'}</button>} />
      <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <Vazio titulo="Nenhum trabalho lançado" /> : null}>
        {(l) => <ListaFiltrada rotulo="Pesquisar por autor ou mensagem" texto={texto} onTexto={setTexto} total={l.length} singular="trabalho" pluralNome="trabalhos"
          filtros={[{ nome: 'Filtrar por estado', todos: 'Todos os estados', valor: estado, opcoes: Object.entries(ESTADOS_TRABALHO).map(([valor, nome]) => ({ valor, nome })), onMudar: setEstado }]}
          itens={l.filter((t) => (!estado || t.estado === estado) && contemTexto(texto, [t.criadoPor, ...(t.mensagens ?? [])]))}>
          {(visiveis) => <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Lançado</th><th>Por</th><th>Estado</th><th className="num">Progresso</th><th>Terminado</th><th>Mensagens</th></tr></thead><tbody>
            {visiveis.map((t) => <tr key={t.id}><td>{dataHora(t.criadoEm)}</td><td>{t.criadoPor}</td><td><Etiqueta estado={t.estado} nome={t.estado && ESTADOS_TRABALHO[t.estado]} /></td><td className="num">{percentagem((t.progresso ?? 0) / 100)}</td><td>{dataHora(t.terminadoEm)}</td><td className="secundario pequeno">{(t.mensagens ?? []).slice(-2).join(' · ')}</td></tr>)}
          </tbody></table></div>}
        </ListaFiltrada>}
      </Conteudo>
      {lancar && <LancarTrabalho tipo={tipo} onFechar={() => setLancar(false)} />}
    </Bloco>
  </div>
}

function LancarTrabalho({ tipo, onFechar }: { tipo: 'backtest' | 'calibracao'; onFechar: () => void }) {
  const a = useAccao()
  const estacoes = usePedido(tipo === 'backtest' ? (sig) => dados.estacoes({ signal: sig }) : null, [tipo])
  const fontes = usePedido((sig) => dados.fontes({ signal: sig }), [])
  const candidatas = fontes.dados ?? []
  const [bt, setBt] = useState({ localObservacaoId: '', fonteDadosId: '', anoInicio: '2000', anoFim: '2024' })
  const fechar = () => { if (!a.ocupado) onFechar() }
  function lancar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault()
    if (Number(bt.anoInicio) > Number(bt.anoFim)) { a.setErro('O ano de início tem de ser anterior ou igual ao ano de fim.'); return }
    void a.correr(() => (tipo === 'backtest'
      ? dados.executarBacktest({ localObservacaoId: bt.localObservacaoId, fonteDadosId: bt.fonteDadosId, anoInicio: Number(bt.anoInicio), anoFim: Number(bt.anoFim), mesInicio: 11, diaInicio: 1, duracaoDias: 120 })
      : dados.executarCalibracao({ referenciaFonteDadosId: bt.fonteDadosId, inicio: `${bt.anoInicio}-01-01`, fim: `${bt.anoFim}-12-31` })), () => {
      mostrarToast({ titulo: tipo === 'backtest' ? 'Backtest lançado' : 'Calibração lançada', texto: 'Acompanhe o estado na lista.', tom: 'folha' }); onFechar()
    })
  }
  return <JanelaModal tituloId="lancar-trabalho-titulo" onFechar={fechar}>
    <form className="dialogo-fazenda-form" onSubmit={lancar}>
      <header><p className="agricultor-mini-kicker">N08 · NOVO TRABALHO</p><h2 id="lancar-trabalho-titulo">{tipo === 'backtest' ? 'Lançar backtest' : 'Lançar calibração'}</h2><p className="secundario">{tipo === 'backtest' ? 'Recalcula as apólices passadas com a série histórica de uma estação (Nov., 120 dias).' : 'Compara as fontes com a de referência no período.'}</p></header>
      {tipo === 'backtest' && <label className="campo"><span>Estação</span><select required value={bt.localObservacaoId} onChange={(e) => setBt({ ...bt, localObservacaoId: e.target.value })}><option value="">Escolha…</option>{(estacoes.dados ?? []).filter((x) => ehProvinciaMvp(x.provincia)).map((x) => <option key={x.id} value={x.id}>{x.nome} · {x.provinciaNome}</option>)}</select></label>}
      <label className="campo"><span>{tipo === 'backtest' ? 'Fonte' : 'Fonte de referência'}</span><select required value={bt.fonteDadosId} onChange={(e) => setBt({ ...bt, fonteDadosId: e.target.value })}><option value="">Escolha…</option>{candidatas.map((f) => <option key={f.id} value={f.id}>{f.nome}</option>)}</select></label>
      <div className="fazenda-form-grelha"><label className="campo"><span>Desde (ano)</span><input required inputMode="numeric" pattern="[0-9]{4}" value={bt.anoInicio} onChange={(e) => setBt({ ...bt, anoInicio: e.target.value })} /></label><label className="campo"><span>Até (ano)</span><input required inputMode="numeric" pattern="[0-9]{4}" value={bt.anoFim} onChange={(e) => setBt({ ...bt, anoFim: e.target.value })} /></label></div>
      <Erro texto={estacoes.erro || fontes.erro || a.erro} />
      <div className="dialogo-accoes"><button type="button" className="botao botao-sec" disabled={a.ocupado} onClick={fechar}>Cancelar</button><button className="botao" disabled={a.ocupado || !bt.fonteDadosId || (tipo === 'backtest' && !bt.localObservacaoId)}>{a.ocupado ? 'A lançar…' : 'Lançar'}</button></div>
    </form>
  </JanelaModal>
}
