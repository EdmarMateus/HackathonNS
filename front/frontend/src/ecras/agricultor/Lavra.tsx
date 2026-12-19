/** A01 início, A02 fazendas e parcelas, A03 zona e localização — tudo da API (sem dados de exemplo). */
import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { agricultor, catalogos } from '../../api/servicos'
import type { Cultura, Provincia, SerieDiariaPontoResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { useSessao } from '../../estado/sessao'
import { dadosMudaram } from '../../estado/dados'
import { erroArea, UNIDADES } from '../../dominio/area'
import type { UnidadeArea } from '../../api/tipos'
import { aoa, Bloco, Cabecalho, Campos, data, dataHora, mensagemDeErro, mm, numero, plural, MarcaEstacao } from '../kit'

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
    <div className="pilha-g dashboard-agricultor agricultor-inicio">
      <Conteudo pedido={p}>{(d) => <>
        <section className="agricultor-hero" aria-labelledby="agricultor-hero-titulo">
          <div><p className="agricultor-hero-kicker">{d.campanha ? `CAMPANHA ${d.campanha}` : 'A SUA PROTECÇÃO'}</p><h2 id="agricultor-hero-titulo">{d.fazenda ? 'A sua fazenda está protegida.' : d.saudacao ?? 'A sua lavra começa aqui.'}</h2><p>{d.fazenda ? `Fazenda ${d.fazenda.nome}` : 'Registe a sua fazenda para acompanhar a chuva e conhecer as opções de seguro.'}</p><Link className="botao agricultor-hero-cta" to={d.apolice ? '/agricultor/apolices' : d.fazenda ? '/agricultor/simular' : '/agricultor/fazendas'}>{d.apolice ? 'Ver a minha apólice' : d.fazenda ? 'Simular seguro' : 'Registar fazenda'} <Icone nome="avancar" /></Link></div>
          <div className="agricultor-hero-selo"><Icone nome="escudo" tamanho={22} /><strong>{d.apolice ? d.apolice.estadoCoberturaNome ?? d.apolice.estadoCobertura : 'A sua lavra'}</strong><small>{d.apolice ? d.apolice.referencia ?? d.apolice.numero : 'Protecção paramétrica'}</small></div>
        </section>
        <section className="agricultor-inicio-grelha" aria-label="Resumo da sua actividade">
          <article className="agricultor-proxima bloco"><div className="agricultor-cartao-icone milho"><Icone nome="calendario" /></div><div><p className="agricultor-mini-kicker">PRÓXIMA ACÇÃO</p><h3>{d.proximaAccao?.titulo ?? (d.apolice ? 'A sua protecção está em dia' : 'Dê o primeiro passo')}</h3><p>{d.proximaAccao?.descricao ?? (d.apolice ? 'Consulte a apólice e acompanhe os dados da sua zona.' : 'Simule um seguro para conhecer as condições disponíveis.')}</p></div>{d.proximaAccao && <Link className="botao" to={rotaDaAccao(d.proximaAccao.tipo)}>Continuar <Icone nome="avancar" /></Link>}</article>
          <article className="bloco agricultor-resumo"><span className="agricultor-cartao-icone"><Icone nome="escudo" /></span><small>Estado do seguro</small><strong>{d.apolice ? d.apolice.estadoCoberturaNome ?? d.apolice.estadoCobertura : 'Sem apólice activa'}</strong><span className="agricultor-resumo-nota">{d.apolice ? `${d.apolice.referencia ?? d.apolice.numero} · capital ${aoa(d.apolice.capital ?? 0)}` : <Link to="/agricultor/simular">Simular seguro</Link>}</span></article>
          <article className="bloco agricultor-resumo"><span className="agricultor-cartao-icone chuva"><Icone nome="chuva" /></span><small>Chuva somada nos últimos dias</small><strong>{d.chuva30Dias?.acumuladoMm != null ? mm(d.chuva30Dias.acumuladoMm) : 'sem dados'}</strong><span className="agricultor-resumo-nota">{d.chuva30Dias ? `${d.chuva30Dias.diasComDados} de ${d.chuva30Dias.diasJanela ?? 0} dias com dados` : 'Aguarda registo de zona e fonte'}</span></article>
          <article className="bloco agricultor-resumo"><span className="agricultor-cartao-icone milho"><Icone nome="moeda" /></span><small>Indemnização</small><strong>{d.indemnizacao ? aoa(d.indemnizacao.valor ?? 0) : '—'}</strong><span className="agricultor-resumo-nota">{d.indemnizacao ? `${d.indemnizacao.estadoNome ?? d.indemnizacao.estado} · simulação` : 'Sem pagamentos associados'}</span></article>
        </section>
        <section className="agricultor-inicio-inferior">
          <Bloco className="agricultor-chuva-bloco"><Cabecalho kicker="CHUVA OBSERVADA" titulo="Chuva dia a dia">Dados da fonte principal da sua zona.</Cabecalho>{(d.serie?.length ?? 0) > 0 ? <SerieChuva serie={d.serie ?? []} /> : <p className="agricultor-sem-serie">Ainda não há série de chuva para apresentar.</p>}{d.chuva30Dias?.aviso && <p className="secundario pequeno"><Icone nome="info" tamanho={15} /> {avisoLegivel(d.chuva30Dias.aviso)}</p>}<p className="secundario pequeno">Actualizado em {dataHora(d.geradoEm)}.</p></Bloco>
          <Bloco className="agricultor-acesso-rapido"><Cabecalho titulo="Acesso rápido" /><nav aria-label="Acesso rápido"><Link to="/agricultor/simular"><Icone nome="grafico" /><strong>Simular seguro</strong></Link><Link to="/agricultor/clima"><Icone nome="chuva" /><strong>Consultar clima</strong></Link><Link to="/agricultor/fazendas"><Icone nome="planta" /><strong>As minhas fazendas</strong></Link><Link to="/agricultor/notificacoes"><Icone nome="sino" /><strong>Avisos{(d.notificacoesPorLer ?? 0) > 0 ? ` · ${numero(d.notificacoesPorLer ?? 0)} por ler` : ''}</strong></Link></nav></Bloco>
        </section>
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

import { CULTURAS_MVP, ehCulturaMvp, ehProvinciaMvp, municipiosDaProvincia, nomeCulturaMvp, PROVINCIAS_MVP_OPCOES, type ProvinciaCatalogoItem } from '../../dominio/mvp'
const unidadeApi = (u: UnidadeArea) => u === 'm2' ? 'm' : u === 'km2' ? 'km' : 'ha'

export function Fazendas() {
  const s = useSessao()
  const [versao, setVersao] = useState(0)
  const fazendas = usePedido((sig) => agricultor.fazendas({ signal: sig }), [versao])
  const parcelas = usePedido((sig) => agricultor.parcelas(undefined, { signal: sig }), [versao])
  const provincias = usePedido((sig) => catalogos.provinciasDetalhadas({ signal: sig }), [])
  const culturas = usePedido((sig) => catalogos.culturas({ signal: sig }), [])
  const ofertas = usePedido((sig) => catalogos.culturasPorProvincia({ signal: sig }), [])
  const provinciasFiltradas = (provincias.dados?.provincias ?? []).filter((p): p is ProvinciaCatalogoItem => ehProvinciaMvp(p.codigo) && Boolean(p.nome))
  const listaProvincias = provinciasFiltradas.length > 0 ? provinciasFiltradas : PROVINCIAS_MVP_OPCOES
  const listaCulturas = (culturas.dados?.length ? culturas.dados : CULTURAS_MVP)
    .filter((c) => ehCulturaMvp(c.codigo))
    .map((c) => ({ codigo: c.codigo, nome: nomeCulturaMvp(c.codigo, c.nome) }))
  const [nova, setNova] = useState({ nome: '', provincia: '' as Provincia | '', municipio: '', latitude: '', longitude: '', area: '' })
  const municipiosDisponiveis = municipiosDaProvincia(nova.provincia, listaProvincias)
  const [unidadeArea, setUnidadeArea] = useState<UnidadeArea>('ha')
  const [registoAberto, setRegistoAberto] = useState(false)
  const [parcelaAberta, setParcelaAberta] = useState(false)
  const dialogoRegisto = useRef<HTMLDialogElement>(null)
  const dialogoParcela = useRef<HTMLDialogElement>(null)
  const abrirRegisto = useRef<HTMLButtonElement>(null)
  const abrirParcela = useRef<HTMLButtonElement>(null)
  const [parcela, setParcela] = useState({ fazendaId: '', nome: '', cultura: '' as Cultura | '', area: '' })
  const oferta = ofertas.dados?.find((o) => o.provincia === fazendas.dados?.find((f) => f.id === parcela.fazendaId)?.localizacao?.provincia)
  // Sem resposta da API mostram-se todas: quem recusa é sempre o servidor.
  const culturasDaFazenda = oferta ? listaCulturas.filter((c) => oferta.culturas?.some((o) => o.codigo === c.codigo)) : listaCulturas
  const [unidadeParcela, setUnidadeParcela] = useState<UnidadeArea>('ha')
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const [localizacaoOcupada, setLocalizacaoOcupada] = useState(false)
  const [erroLocalizacao, setErroLocalizacao] = useState('')
  const erroDaArea = nova.area.trim() ? erroArea(Number(nova.area.replace(',', '.')), unidadeArea) : ''
  const erroDaAreaParcela = parcela.area.trim() ? erroArea(Number(parcela.area.replace(',', '.')), unidadeParcela) : ''

  useEffect(() => {
    const d = dialogoRegisto.current
    if (!d) return
    if (registoAberto && !d.open) d.showModal()
    else if (!registoAberto && d.open) {
      d.close()
      abrirRegisto.current?.focus()
    }
  }, [registoAberto])

  useEffect(() => {
    const d = dialogoParcela.current
    if (!d) return
    if (parcelaAberta && !d.open) d.showModal()
    else if (!parcelaAberta && d.open) {
      d.close()
      abrirParcela.current?.focus()
    }
  }, [parcelaAberta])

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
        agricultorId: s.agricultorId ?? undefined, nome: nova.nome.trim(), area: { valor: Number(nova.area.replace(',', '.')), unidade: unidadeApi(unidadeArea) },
        localizacao: { provincia: nova.provincia as Provincia, municipio: nova.municipio, latitude: nova.latitude ? Number(nova.latitude) : null, longitude: nova.longitude ? Number(nova.longitude) : null, origem: nova.latitude ? 'Informada' : null },
      })
      setNova({ nome: '', provincia: '', municipio: '', latitude: '', longitude: '', area: '' }); setUnidadeArea('ha'); setRegistoAberto(false); setVersao((v) => v + 1); dadosMudaram()
    } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }

  async function criarParcela(e: FormEvent) {
    e.preventDefault(); setErro(''); setOcupado(true)
    try {
      await agricultor.criarParcela({ fazendaId: parcela.fazendaId, nome: parcela.nome.trim(), cultura: parcela.cultura as Cultura, area: { valor: Number(parcela.area.replace(',', '.')), unidade: unidadeApi(unidadeParcela) } })
      setParcela((p) => ({ ...p, nome: '', cultura: '', area: '' })); setUnidadeParcela('ha'); setParcelaAberta(false); setVersao((v) => v + 1)
    } catch (x) { setErro(mensagemDeErro(x)) } finally { setOcupado(false) }
  }

  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="A SUA LAVRA" titulo="Fazendas e parcelas" accoes={<span className="linha"><button ref={abrirRegisto} className="botao" onClick={() => { setErro(''); setRegistoAberto(true) }}>Registar fazenda</button><button ref={abrirParcela} className="botao botao-sec" disabled={!fazendas.dados?.length} onClick={() => { setErro(''); setParcela((p) => ({ ...p, fazendaId: p.fazendaId || fazendas.dados?.[0]?.id || '' })); setParcelaAberta(true) }}>Acrescentar parcela</button></span>} />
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
      {erro && !registoAberto && !parcelaAberta && <p className="estado estado-erro" role="alert">{erro}</p>}
      <div className="duas-colunas">
        <dialog ref={dialogoRegisto} className="dialogo dialogo-fazenda" aria-labelledby="titulo-registo-fazenda" onCancel={(e) => { e.preventDefault(); if (!ocupado) setRegistoAberto(false) }}>
          <form className="pilha dialogo-fazenda-form" onSubmit={criarFazenda}>
            <header><p className="agricultor-mini-kicker">A SUA LAVRA</p><h2 id="titulo-registo-fazenda">Registar fazenda</h2><p className="secundario pequeno">Indique os dados da propriedade. A localização GPS é opcional.</p></header>
            {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
            <label className="campo"><span>Nome da fazenda</span><input required maxLength={150} value={nova.nome} onChange={(e) => setNova({ ...nova, nome: e.target.value })} /></label>
            <div className="fazenda-form-grelha">
              <label className="campo"><span>Província</span><select required value={nova.provincia} onChange={(e) => setNova({ ...nova, provincia: e.target.value as Provincia | '', municipio: '' })}><option value="">Selecionar…</option>{listaProvincias.map((o) => <option key={o.codigo} value={o.codigo}>{o.nome}</option>)}</select></label>
              <label className="campo"><span>Município</span><select required disabled={!nova.provincia} value={nova.municipio} onChange={(e) => setNova({ ...nova, municipio: e.target.value })}><option value="">{nova.provincia ? 'Selecionar…' : 'Escolha a província primeiro'}</option>{municipiosDisponiveis.map((m) => <option key={m} value={m}>{m}</option>)}</select></label>
            </div>
            <div className="fazenda-localizacao-accao">
              <button className="botao botao-sec" type="button" disabled={localizacaoOcupada} onClick={usarLocalizacaoAtual}>{localizacaoOcupada ? 'A obter localização…' : 'Usar localização atual'}</button>
              {erroLocalizacao && <p className="estado estado-erro" role="alert">{erroLocalizacao}</p>}
              {nova.latitude && nova.longitude && <p className="secundario pequeno" role="status">Localização obtida: {Number(nova.latitude).toFixed(6)}, {Number(nova.longitude).toFixed(6)}</p>}
            </div>
            <label className="campo"><span>Área total</span><div className="fazenda-area-campo"><input required aria-label="Área total" inputMode="decimal" placeholder="Ex.: 2,5" value={nova.area} onChange={(e) => setNova({ ...nova, area: e.target.value })} aria-invalid={Boolean(erroDaArea)} aria-describedby={erroDaArea ? 'erro-area-fazenda' : undefined} /><select aria-label="Unidade da área" value={unidadeArea} onChange={(e) => setUnidadeArea(e.target.value as UnidadeArea)}>{UNIDADES.map((u) => <option key={u.valor} value={u.valor}>{unidadeApi(u.valor).toUpperCase()}</option>)}</select></div>{erroDaArea && <small id="erro-area-fazenda" className="campo-erro">{erroDaArea}</small>}</label>
            <div className="dialogo-accoes fazenda-modal-accoes"><button type="button" className="botao botao-sec" disabled={ocupado} onClick={() => setRegistoAberto(false)}>Cancelar</button><button className="botao fazenda-submit" disabled={ocupado || nova.nome.trim().length < 2 || !nova.provincia || !nova.municipio.trim() || !nova.area.trim() || Boolean(erroDaArea) || Boolean(nova.latitude) !== Boolean(nova.longitude)}>{ocupado ? 'A registar…' : 'Registar fazenda'}</button></div>
          </form>
        </dialog>
        <dialog ref={dialogoParcela} className="dialogo dialogo-fazenda" aria-labelledby="titulo-acrescentar-parcela" onCancel={(e) => { e.preventDefault(); if (!ocupado) setParcelaAberta(false) }}>
          <form className="pilha dialogo-fazenda-form" onSubmit={criarParcela}>
            <header><p className="agricultor-mini-kicker">A SUA LAVRA</p><h2 id="titulo-acrescentar-parcela">Acrescentar parcela</h2><p className="secundario pequeno">Associe um talhão e a sua cultura a uma fazenda.</p></header>
            {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
            <label className="campo"><span>Nome da fazenda</span><select required value={parcela.fazendaId} onChange={(e) => setParcela({ ...parcela, fazendaId: e.target.value, cultura: '' })}><option value="">Selecionar…</option>{(fazendas.dados ?? []).map((f) => <option key={f.id} value={f.id}>{f.nome}</option>)}</select></label>
            <div className="fazenda-form-grelha"><label className="campo"><span>Nome da parcela</span><input required maxLength={150} value={parcela.nome} onChange={(e) => setParcela({ ...parcela, nome: e.target.value })} /></label><label className="campo"><span>Cultura</span><select required value={parcela.cultura} onChange={(e) => setParcela({ ...parcela, cultura: e.target.value as Cultura | '' })}><option value="">Selecionar…</option>{culturasDaFazenda.map((c) => <option key={c.codigo} value={c.codigo ?? ''}>{c.nome}</option>)}</select></label></div>
            {oferta?.aviso && <p className="estado estado-aviso" role="status">{oferta.aviso}</p>}
            <label className="campo"><span>Área da parcela</span><div className="fazenda-area-campo"><input id="area-nova-parcela" required inputMode="decimal" placeholder="Ex.: 2,5" value={parcela.area} onChange={(e) => setParcela({ ...parcela, area: e.target.value })} aria-invalid={Boolean(erroDaAreaParcela)} aria-describedby={erroDaAreaParcela ? 'erro-area-parcela' : undefined} /><select aria-label="Unidade da área da parcela" value={unidadeParcela} onChange={(e) => setUnidadeParcela(e.target.value as UnidadeArea)}>{UNIDADES.map((u) => <option key={u.valor} value={u.valor}>{unidadeApi(u.valor).toUpperCase()}</option>)}</select></div>{erroDaAreaParcela && <small id="erro-area-parcela" className="campo-erro">{erroDaAreaParcela}</small>}</label>
            <div className="dialogo-accoes fazenda-modal-accoes"><button type="button" className="botao botao-sec" disabled={ocupado} onClick={() => setParcelaAberta(false)}>Cancelar</button><button className="botao fazenda-submit" disabled={ocupado || !parcela.fazendaId || !parcela.cultura || parcela.nome.trim().length < 2 || !parcela.area.trim() || Boolean(erroDaAreaParcela)}>{ocupado ? 'A registar…' : 'Registar parcela'}</button></div>
          </form>
        </dialog>
      </div>
    </div>
  )
}

/** A03: selecionar fazenda e centrar o mapa nas coordenadas da própria fazenda. */
export function Localizacao() {
  const parcelas = usePedido((s) => agricultor.parcelas(undefined, { signal: s }), [])
  const fazendas = usePedido((s) => agricultor.fazendas({ signal: s }), [])
  const params = new URLSearchParams(window.location.search)
  const parcelaInicial = params.get('parcela') ?? ''
  const [idFazenda, setIdFazenda] = useState(params.get('fazenda') ?? '')
  const parcelaInicialRegistada = parcelas.dados?.find((p) => p.id === parcelaInicial)
  const listaFazendas = fazendas.dados ?? []
  const fazendaActual = listaFazendas.find((f) => f.id === idFazenda)
    ?? listaFazendas.find((f) => f.id === parcelaInicialRegistada?.fazendaId)
    ?? listaFazendas[0]
  const parcelaZona = parcelas.dados?.find((p) => p.fazendaId === fazendaActual?.id)
  const zona = usePedido(parcelaZona?.id ? (s) => agricultor.zonaParcela(parcelaZona.id!, { signal: s }) : null, [parcelaZona?.id])
  return (
    <div className="pilha-g localizacao-pagina">
      <Conteudo pedido={fazendas} vazio={(l) => l.length === 0 ? <Vazio titulo="Ainda não tem fazendas registadas" accao={<Link className="botao" to="/agricultor/fazendas">Registar fazenda</Link>} /> : null}>
        {(lista) => {
          const fazenda = (lista.find((f) => f.id === fazendaActual?.id) ?? lista[0])!
          const local = fazenda.localizacao
          const coordenadas = local?.latitude != null && local.longitude != null ? `${local.latitude},${local.longitude}` : ''
          const mapaGoogle = coordenadas ? `https://www.google.com/maps?q=${encodeURIComponent(coordenadas)}&z=15&output=embed` : ''
          return <div className="localizacao-grelha">
            <Bloco className="mapa-fazendas">
              <div className="localizacao-selector-fazenda"><strong>Selecionar fazenda</strong><div className="mapa-seleccao" role="group" aria-label="Selecionar fazenda para ver a localização">{lista.map((f) => <button key={f.id} type="button" className={f.id === fazenda.id ? 'seleccionada' : ''} onClick={() => setIdFazenda(f.id ?? '')} aria-pressed={f.id === fazenda.id}><Icone nome="mapa" tamanho={16} />{f.nome ?? 'Fazenda sem nome'}</button>)}</div></div>
              {mapaGoogle ? <iframe className="mapa-google" src={mapaGoogle} title={`Mapa da fazenda ${fazenda.nome ?? ''}`} loading="lazy" referrerPolicy="strict-origin-when-cross-origin" allowFullScreen /> : <div className="mapa-sem-coordenadas" role="status"><Icone nome="localizacao" tamanho={28} /><strong>Esta fazenda ainda não tem coordenadas GPS.</strong><span>Adicione latitude e longitude no cadastro para visualizar a localização no mapa.</span><Link to="/agricultor/fazendas">Editar localização da fazenda</Link></div>}
              <p className="secundario pequeno">{mapaGoogle ? `Mapa centrado nas coordenadas da fazenda ${fazenda.nome ?? ''}.` : 'A seleção e os dados de zona continuam disponíveis enquanto não houver coordenadas.'}</p>
              {coordenadas && <p className="localizacao-coordenadas">Coordenadas da fazenda: {coordenadas}</p>}
            </Bloco>
            <Bloco className="fazenda-seleccionada"><p className="agricultor-mini-kicker">ZONA E LOCALIZAÇÃO</p><h2>{fazenda.nome ?? 'Fazenda'}</h2><p className="secundario">{[local?.municipio, local?.provinciaNome ?? local?.provincia].filter(Boolean).join(' · ') || 'Localização por confirmar'}</p>
              <div className="localizacao-detalhes">
                <div className="localizacao-linha"><Icone nome="localizacao" /><span><strong>Coordenadas GPS</strong><small>{coordenadas || 'Ainda não registadas'}</small></span></div>
                {parcelaZona ? zona.dados ? <>
                  <div className="localizacao-linha"><Icone nome="planta" /><span><strong>Elegibilidade da zona</strong><small>{zona.dados.podeContratar ? 'Pode avançar para simular um seguro' : zona.dados.estadoCoberturaNome ?? 'Consulte os requisitos da zona'}</small></span></div>
                  <div className="localizacao-linha"><Icone nome="chuva" /><span><strong>Onde se mede a chuva</strong><small>{zona.dados.referencia ? <>{zona.dados.referencia.nome} {zona.dados.referencia.tipo === 'Estacao' && <MarcaEstacao virtual={zona.dados.referencia.virtual} />}</> : 'Marque a parcela no mapa para o sistema escolher'}</small></span></div>
                  <div className="localizacao-linha"><Icone nome="localizacao" /><span><strong>Porquê</strong><small>{zona.dados.referencia?.motivo ?? (zona.dados.distanciaEstacaoKm != null ? `Estação mais próxima a ${numero(zona.dados.distanciaEstacaoKm)} km` : 'Distância indisponível')}</small></span></div>
                  <div className="localizacao-linha"><Icone nome="escudo" /><span><strong>Estado da cobertura</strong><small>{zona.dados.estadoCoberturaNome ?? zona.dados.estadoCobertura ?? 'Por determinar'}</small></span></div>
                  <p className="secundario pequeno">Dados de cobertura consultados pela parcela {parcelaZona.nome ?? 'registada nesta fazenda'}.</p>
                  {zona.dados.mensagem && <p className="localizacao-mensagem">{zona.dados.mensagem}</p>}
                  {(zona.dados.oQueFalta?.length ?? 0) > 0 && <div className="localizacao-falta"><strong>Para completar</strong><ul>{zona.dados.oQueFalta!.map((f) => <li key={f}>{f}</li>)}</ul></div>}
                  {(zona.dados.avisos ?? []).map((a) => <p key={a} className="secundario pequeno"><Icone nome="info" tamanho={14} /> {avisoLegivel(a)}</p>)}
                </> : zona.erro ? <p className="estado estado-erro" role="alert">{zona.erro}</p> : <p className="estado">A carregar dados da zona…</p> : parcelas.aCarregar && parcelas.dados === undefined ? <p className="estado">A carregar dados de cobertura…</p> : parcelas.erro ? <p className="estado estado-erro" role="alert">{parcelas.erro}</p> : <p className="secundario">Esta fazenda ainda não tem parcelas para consultar dados de cobertura.</p>}
                {!coordenadas && <Link className="botao localizacao-adicionar" to="/agricultor/fazendas">Adicionar coordenadas da fazenda <Icone nome="avancar" /></Link>}
                <p className="secundario pequeno">A referência é a estação INAMET a menos de 20 km, na mesma província e com menos de 300 m de diferença de altitude. O GGPN confirma o evento e o terreno. O CHIRPS serve de comparação histórica e só substitui o INAMET quando não há estação ou faltam dados.</p>
              </div>
            </Bloco>
          </div>
        }}
      </Conteudo>
    </div>
  )
}
