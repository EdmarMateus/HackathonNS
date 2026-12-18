/** A01 início, A02 fazendas e parcelas, A03 zona e localização — tudo da API (sem dados de exemplo). */
import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { agricultor, catalogos } from '../../api/servicos'
import type { Cultura, Provincia, SerieDiariaPontoResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { useSessao } from '../../estado/sessao'
import { dadosMudaram } from '../../estado/dados'
import { aoa, Bloco, Cabecalho, Campos, data, dataHora, Etiqueta, mensagemDeErro, mm, Metricas, numero, plural } from '../kit'

/** Série diária: barras por dia; dia sem valor = traço (em falta não é zero). */
export function SerieChuva({ serie, limite }: { serie: SerieDiariaPontoResponse[]; limite?: number | null }) {
  const max = Math.max(1, limite ?? 0, ...serie.map((p) => p.mm ?? 0))
  const semValor = serie.filter((p) => p.mm == null).length
  return (
    <figure className="serie-chuva">
      <svg viewBox={`0 0 ${serie.length * 10} 60`} role="img" aria-label={`Chuva diária de ${serie.length} dias; ${plural(semValor, 'dia', 'dias')} sem valor.`} preserveAspectRatio="none" style={{ width: '100%', height: 90 }}>
        {serie.map((p, i) => p.mm == null
          ? <line key={p.data} x1={i * 10 + 5} x2={i * 10 + 5} y1={57} y2={60} stroke="currentColor" strokeOpacity={0.35} />
          : <rect key={p.data} x={i * 10 + 1} width={8} y={60 - (p.mm / max) * 58} height={(p.mm / max) * 58} fill="var(--chuva, #2f6f9f)"><title>{`${data(p.data)}: ${mm(p.mm)}`}</title></rect>)}
      </svg>
      <figcaption className="secundario pequeno">{serie.length > 0 ? `${data(serie[0].data)} a ${data(serie[serie.length - 1].data)}` : ''}{semValor > 0 && ` · ${plural(semValor, 'dia sem valor', 'dias sem valor')} (traço: em falta, não é zero)`}</figcaption>
    </figure>
  )
}

export function Inicio() {
  const p = usePedido((s) => agricultor.inicio(undefined, { signal: s }), [])
  return (
    <div className="pilha-g">
      <Conteudo pedido={p}>{(d) => <>
        <Bloco>
          <Cabecalho kicker={d.campanha ? `CAMPANHA ${d.campanha}` : 'INÍCIO'} titulo={d.saudacao ?? 'Bem-vindo'}>{d.fazenda ? `Fazenda ${d.fazenda.nome}` : 'Ainda não registou nenhuma fazenda.'}</Cabecalho>
          {d.proximaAccao
            ? <div className="pilha"><p><strong>{d.proximaAccao.titulo}</strong></p><p className="secundario">{d.proximaAccao.descricao}</p><Link className="botao" to={rotaDaAccao(d.proximaAccao.tipo)}>{d.proximaAccao.titulo} <Icone nome="avancar" /></Link></div>
            : !d.fazenda && <Link className="botao" to="/agricultor/fazendas">Registar a fazenda <Icone nome="avancar" /></Link>}
        </Bloco>
        <Metricas itens={[
          { rotulo: 'Seguro', valor: d.apolice ? <Etiqueta estado={d.apolice.estadoCobertura} nome={d.apolice.estadoCoberturaNome} /> : 'Sem apólice', nota: d.apolice ? `${d.apolice.referencia ?? d.apolice.numero} · capital ${aoa(d.apolice.capital ?? 0)}` : <Link to="/agricultor/simular">Simular um seguro</Link> },
          { rotulo: 'Chuva acumulada (30 dias)', valor: d.chuva30Dias ? mm(d.chuva30Dias.acumuladoMm ?? 0) : '—', nota: d.chuva30Dias ? `${d.chuva30Dias.diasComDados} de ${plural(d.chuva30Dias.diasJanela ?? 0, 'dia', 'dias')} com dados · ${d.chuva30Dias.fonte ? `fonte ${d.chuva30Dias.fonte.nome}` : 'sem fonte principal'}` : 'Sem apólice' },
          { rotulo: 'Indemnização', valor: d.indemnizacao ? aoa(d.indemnizacao.valor ?? 0) : '—', nota: d.indemnizacao ? `${d.indemnizacao.pagamentoReferencia ?? ''} · ${d.indemnizacao.estadoNome ?? d.indemnizacao.estado} · pagamento simulado` : 'Nenhum evento com pagamento' },
          { rotulo: 'Avisos por ler', valor: numero(d.notificacoesPorLer ?? 0), nota: <Link className="ligacao-alvo" to="/agricultor/avisos">Ver avisos</Link> },
        ]} />
        {d.chuva30Dias?.aviso && <p className="secundario"><Icone nome="info" tamanho={15} /> {avisoLegivel(d.chuva30Dias.aviso)}</p>}
        {(d.serie?.length ?? 0) > 0 && <Bloco><Cabecalho kicker="CHUVA DIÁRIA" titulo="Últimos 30 dias">Valores da fonte principal da sua zona.</Cabecalho><SerieChuva serie={d.serie ?? []} /></Bloco>}
        <p className="secundario pequeno">Actualizado em {dataHora(d.geradoEm)}.</p>
      </>}</Conteudo>
    </div>
  )
}

function rotaDaAccao(tipo?: string | null) {
  switch (tipo) {
    case 'ConfirmarVisita': return '/agricultor/pedidos'
    case 'PagarPremio': return '/agricultor/pagamento'
    case 'AceitarCondicoes': return '/agricultor/propostas'
    case 'SubmeterPedido': return '/agricultor/problema'
    default: return '/agricultor'
  }
}

/** Os avisos do servidor vêm como "CODIGO: texto"; mostra-se só o texto. */
export function avisoLegivel(a: string) {
  const i = a.indexOf(': ')
  return /^[A-Z_]+$/.test(a.slice(0, i)) ? a.slice(i + 2) : a
}

const CULTURAS: Cultura[] = ['Milho', 'Feijao', 'Mandioca', 'Amendoim', 'Arroz', 'BatataDoce', 'Massambala', 'Massango', 'Soja']

export function Fazendas() {
  const s = useSessao()
  const [versao, setVersao] = useState(0)
  const fazendas = usePedido((sig) => agricultor.fazendas({ signal: sig }), [versao])
  const parcelas = usePedido((sig) => agricultor.parcelas(undefined, { signal: sig }), [versao])
  const provincias = usePedido((sig) => catalogos.provincias({ signal: sig }), [])
  const [nova, setNova] = useState({ nome: '', provincia: '' as Provincia | '', municipio: '', latitude: '', longitude: '', area: '' })
  const [parcela, setParcela] = useState({ fazendaId: '', nome: '', cultura: 'Milho' as Cultura, area: '' })
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const [localizacaoOcupada, setLocalizacaoOcupada] = useState(false)
  const [erroLocalizacao, setErroLocalizacao] = useState('')

  function usarLocalizacaoAtual() {
    setErroLocalizacao('')
    if (!navigator.geolocation) {
      setErroLocalizacao('Este navegador não permite obter a localização. Pode continuar sem coordenadas.')
      return
    }
    setLocalizacaoOcupada(true)
    navigator.geolocation.getCurrentPosition(
      ({ coords }) => {
        setNova((actual) => ({ ...actual, latitude: String(coords.latitude), longitude: String(coords.longitude) }))
        setLocalizacaoOcupada(false)
      },
      (falha) => {
        setErroLocalizacao(falha.code === falha.PERMISSION_DENIED
          ? 'A permissão de localização foi negada. Autorize-a nas definições do navegador e tente novamente.'
          : falha.code === falha.TIMEOUT
            ? 'Não foi possível obter a localização a tempo. Tente novamente.'
            : 'Não foi possível obter a localização deste dispositivo. Pode continuar sem coordenadas.')
        setLocalizacaoOcupada(false)
      },
      { enableHighAccuracy: true, timeout: 15000, maximumAge: 60000 },
    )
  }

  async function criarFazenda(e: FormEvent) {
    e.preventDefault(); setErro(''); setOcupado(true)
    try {
      await agricultor.criarFazenda({
        agricultorId: s.agricultorId ?? undefined, nome: nova.nome, area: nova.area ? { valor: Number(nova.area.replace(',', '.')), unidade: 'ha' } : null,
        localizacao: { provincia: nova.provincia as Provincia, municipio: nova.municipio, latitude: nova.latitude ? Number(nova.latitude) : null, longitude: nova.longitude ? Number(nova.longitude) : null, origem: nova.latitude ? 'Informada' : null },
      })
      setNova({ nome: '', provincia: '', municipio: '', latitude: '', longitude: '', area: '' }); setVersao((v) => v + 1); dadosMudaram()
    } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }

  async function criarParcela(e: FormEvent) {
    e.preventDefault(); setErro(''); setOcupado(true)
    try {
      await agricultor.criarParcela({ fazendaId: parcela.fazendaId, nome: parcela.nome, cultura: parcela.cultura, area: { valor: Number(parcela.area.replace(',', '.')), unidade: 'ha' } })
      setParcela((p) => ({ ...p, nome: '', area: '' })); setVersao((v) => v + 1)
    } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }

  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="A SUA LAVRA" titulo="Fazendas e parcelas" />
        <Conteudo pedido={fazendas} vazio={(l) => l.length === 0 ? <Vazio titulo="Ainda não registou nenhuma fazenda">Registe a fazenda abaixo para poder simular um seguro.</Vazio> : null}>
          {(l) => <div className="pilha">{l.map((f) => {
            const ps = (parcelas.dados ?? []).filter((p) => p.fazendaId === f.id)
            return <article key={f.id} className="bloco">
              <h3>{f.nome}</h3>
              <Campos itens={[['Província', f.localizacao?.provinciaNome ?? f.localizacao?.provincia], ['Município', f.localizacao?.municipio], ['Área', `${numero(f.areaHa ?? f.areaHectares ?? 0)} ha`], ['Coordenadas', f.localizacao?.latitude != null ? `${f.localizacao.latitude}, ${f.localizacao.longitude}` : 'Sem coordenadas']]} />
              <p className="secundario">{plural(ps.length, 'parcela', 'parcelas')}</p>
              {ps.length > 0 && <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Parcela</th><th>Cultura</th><th className="num">Área</th><th>Zona</th></tr></thead><tbody>
                {ps.map((p) => <tr key={p.id}><td><strong>{p.nome}</strong></td><td>{p.culturaNome ?? p.cultura}</td><td className="num">{numero(p.areaHa ?? p.areaHectares ?? 0)} ha</td><td><Link to={`/agricultor/localizacao?parcela=${p.id}`}>Ver zona</Link></td></tr>)}
              </tbody></table></div>}
            </article>
          })}</div>}
        </Conteudo>
      </Bloco>
      {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
      <div className="duas-colunas">
        <Bloco>
          <Cabecalho titulo="Registar fazenda" />
          <form className="pilha" onSubmit={criarFazenda}>
            <label className="campo"><span>Nome</span><input required value={nova.nome} onChange={(e) => setNova({ ...nova, nome: e.target.value })} /></label>
            <label className="campo"><span>Província</span><select required value={nova.provincia} onChange={(e) => setNova({ ...nova, provincia: e.target.value as Provincia })}><option value="">Escolha…</option>{(provincias.dados ?? []).map((o) => <option key={o.codigo} value={o.codigo ?? ''}>{o.nome}</option>)}</select></label>
            <label className="campo"><span>Município</span><input required value={nova.municipio} onChange={(e) => setNova({ ...nova, municipio: e.target.value })} /></label>
            <div className="pilha">
              <button className="botao botao-sec" type="button" disabled={localizacaoOcupada} onClick={usarLocalizacaoAtual}>{localizacaoOcupada ? 'A obter localização…' : 'Usar localização atual'}</button>
              {erroLocalizacao && <p className="estado estado-erro" role="alert">{erroLocalizacao}</p>}
              {nova.latitude && nova.longitude
                ? <p className="secundario pequeno" role="status">Localização obtida: {Number(nova.latitude).toFixed(6)}, {Number(nova.longitude).toFixed(6)}</p>
                : <p className="secundario pequeno">Opcional. O navegador pedirá autorização para aceder à localização do dispositivo.</p>}
            </div>
            <label className="campo"><span>Área total (ha)</span><input inputMode="decimal" value={nova.area} onChange={(e) => setNova({ ...nova, area: e.target.value })} /></label>
            <button className="botao" disabled={ocupado || !nova.nome || !nova.provincia || !nova.municipio}>Registar fazenda</button>
          </form>
        </Bloco>
        <Bloco>
          <Cabecalho titulo="Acrescentar parcela" />
          <form className="pilha" onSubmit={criarParcela}>
            <label className="campo"><span>Fazenda</span><select required value={parcela.fazendaId} onChange={(e) => setParcela({ ...parcela, fazendaId: e.target.value })}><option value="">Escolha…</option>{(fazendas.dados ?? []).map((f) => <option key={f.id} value={f.id}>{f.nome}</option>)}</select></label>
            <label className="campo"><span>Nome da parcela</span><input required value={parcela.nome} onChange={(e) => setParcela({ ...parcela, nome: e.target.value })} /></label>
            <label className="campo"><span>Cultura</span><select value={parcela.cultura} onChange={(e) => setParcela({ ...parcela, cultura: e.target.value as Cultura })}>{CULTURAS.map((c) => <option key={c} value={c}>{c === 'Feijao' ? 'Feijão' : c === 'BatataDoce' ? 'Batata-doce' : c}</option>)}</select></label>
            <label className="campo"><span>Área (ha)</span><input required inputMode="decimal" value={parcela.area} onChange={(e) => setParcela({ ...parcela, area: e.target.value })} /></label>
            <button className="botao" disabled={ocupado || !parcela.fazendaId || !parcela.nome || !parcela.area}>Acrescentar parcela</button>
          </form>
        </Bloco>
      </div>
    </div>
  )
}

/** A03: zona de cobertura, se pode contratar e a fonte principal (GET /parcelas/{id}/zona). */
export function Localizacao() {
  const parcelas = usePedido((s) => agricultor.parcelas(undefined, { signal: s }), [])
  const inicial = new URLSearchParams(window.location.search).get('parcela') ?? ''
  const [id, setId] = useState(inicial)
  const escolhida = id || parcelas.dados?.[0]?.id || ''
  const zona = usePedido(escolhida ? (s) => agricultor.zonaParcela(escolhida, { signal: s }) : null, [escolhida])
  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="ZONA" titulo="Zona e localização">A zona decide se pode contratar e qual a fonte de chuva que conta.</Cabecalho>
        <Conteudo pedido={parcelas} vazio={(l) => l.length === 0 ? <Vazio titulo="Ainda não tem parcelas" accao={<Link className="botao" to="/agricultor/fazendas">Registar fazenda e parcela</Link>} /> : null}>
          {(l) => <label className="campo"><span>Parcela</span><select value={escolhida} onChange={(e) => setId(e.target.value)}>{l.map((p) => <option key={p.id} value={p.id}>{p.nome}</option>)}</select></label>}
        </Conteudo>
      </Bloco>
      {escolhida && <Conteudo pedido={zona}>{(z) => <Bloco>
        <Cabecalho kicker={z.provinciaNome?.toUpperCase()} titulo={`${z.fazendaNome} · ${z.parcelaNome}`} accoes={<Etiqueta estado={z.estadoCobertura} nome={z.estadoCoberturaNome} />} />
        <Campos itens={[
          ['Município', z.municipio], ['Pode contratar', z.podeContratar ? 'Sim' : 'Ainda não'],
          ['Fonte que decide', z.fontePrincipal ? `${z.fontePrincipal.nome} (${z.fontePrincipal.papel})` : 'Sem fonte principal atribuída'],
          ['Estação mais próxima', z.distanciaEstacaoKm != null ? `${numero(z.distanciaEstacaoKm)} km` : '—'],
          ['Coordenadas', z.temCoordenadas ? 'Registadas' : 'Em falta: a zona é a da província'],
        ]} />
        <p>{z.mensagem}</p>
        {(z.oQueFalta?.length ?? 0) > 0 && <ul>{z.oQueFalta!.map((f) => <li key={f}>{f}</li>)}</ul>}
        {(z.avisos ?? []).map((a) => <p key={a} className="secundario pequeno"><Icone nome="info" tamanho={14} /> {avisoLegivel(a)}</p>)}
        <p className="secundario pequeno">Os dados de satélite (CHIRPS) só servem de apoio; nunca decidem um pagamento.</p>
      </Bloco>}</Conteudo>}
    </div>
  )
}
