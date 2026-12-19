/** A02 parcela: criar ou editar, com o contorno no mapa, a área medida, o município e a fonte de água num só ecrã. */
import { useMemo, useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { agricultor, catalogos } from '../../api/servicos'
import type { Cultura, CulturasProvinciaResponse, FazendaResponse, ParcelaResponse, TipoFonteAgua } from '../../api/openapi-tipos'
import type { UnidadeArea } from '../../api/tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { MapaParcela } from '../../componentes/MapaParcela'
import { dadosMudaram } from '../../estado/dados'
import { erroArea, UNIDADES } from '../../dominio/area'
import { areaHa, deGeoJson, FORA_DO_PILOTO, paraGeoJson, provinciaEm, type Vertice } from '../../dominio/geometria'
import { CULTURAS_MVP, municipiosDaProvincia, PROVINCIAS_MVP_OPCOES } from '../../dominio/mvp'
import type { Provincia } from '../../api/openapi-tipos'
import { Bloco, Cabecalho, Campos, MarcaEstacao, mensagemDeErro, numero } from '../kit'

const AGUA: [TipoFonteAgua, string][] = [['SoChuva', 'Só chuva'], ['Rio', 'Rio'], ['Lago', 'Lago ou lagoa'], ['Poco', 'Poço ou cacimba'], ['Furo', 'Furo'], ['Charca', 'Charca']]
const unidadeApi = (u: UnidadeArea) => u === 'm2' ? 'm' : u === 'km2' ? 'km' : 'ha'
const decimal = (t: string) => Number(t.trim().replace(',', '.'))

export function EditorParcela() {
  const { id } = useParams()
  const nova = !id || id === 'nova'
  const fazendas = usePedido((s) => agricultor.fazendas({ signal: s }), [])
  const parcela = usePedido(nova ? null : (s) => agricultor.parcela(id, { signal: s }), [id])
  const ofertas = usePedido((s) => catalogos.culturasPorProvincia({ signal: s }), [])
  return <Conteudo pedido={fazendas} vazio={(l) => l.length === 0 ? <Vazio titulo="Registe primeiro a fazenda" accao={<Link className="botao" to="/agricultor/fazendas">Registar fazenda</Link>} /> : null}>
    {(lista) => nova ? <Formulario key="nova" fazendas={lista} ofertas={ofertas.dados} />
      : <Conteudo pedido={parcela}>{(p) => <Formulario key={p.id} fazendas={lista} ofertas={ofertas.dados} parcela={p} />}</Conteudo>}
  </Conteudo>
}

function Formulario({ fazendas, ofertas, parcela }: { fazendas: FazendaResponse[]; ofertas?: CulturasProvinciaResponse[]; parcela?: ParcelaResponse }) {
  const navegar = useNavigate()
  const limites = usePedido((s) => catalogos.limitesPiloto({ signal: s }), [])
  const guardado = useMemo(() => deGeoJson(parcela?.geometriaGeoJson), [parcela?.geometriaGeoJson])
  const [fazendaId, setFazendaId] = useState(parcela?.fazendaId ?? fazendas[0]?.id ?? '')
  const [nome, setNome] = useState(parcela?.nome ?? '')
  const [cultura, setCultura] = useState<Cultura | ''>(parcela?.cultura ?? '')
  const areaInicial = parcela ? String(parcela.areaHa ?? parcela.areaHectares ?? '').replace('.', ',') : ''
  const [area, setArea] = useState(areaInicial)
  const [unidade, setUnidade] = useState<UnidadeArea>('ha')
  const [vertices, setVertices] = useState<Vertice[]>(guardado.length > 2 ? guardado : [])
  const [centro, setCentro] = useState<Vertice | null>(guardado.length === 1 ? guardado[0] : null)
  const [coordenadas, setCoordenadas] = useState('')
  const [municipio, setMunicipio] = useState(parcela?.municipio ?? '')
  const [agua, setAgua] = useState<TipoFonteAgua | ''>(parcela?.fonteAgua?.tipo ?? '')
  const [todoOAno, setTodoOAno] = useState<'' | 'sim' | 'nao'>(parcela?.fonteAgua?.todoOAno == null ? '' : parcela.fonteAgua.todoOAno ? 'sim' : 'nao')
  const [aviso, setAviso] = useState('')
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)

  const fazenda = fazendas.find((f) => f.id === fazendaId)
  const daFazenda = fazenda?.localizacao?.provincia ?? ''
  const provincia = (vertices.length && limites.dados ? provinciaEm(vertices[0], limites.dados) : '') || parcela?.provincia || daFazenda
  const municipios = municipiosDaProvincia(provincia as Provincia | '')
  const municipioActual = municipios.includes(municipio) ? municipio : provincia === daFazenda && municipios.includes(fazenda?.localizacao?.municipio ?? '') ? fazenda!.localizacao!.municipio! : ''
  const oferta = ofertas?.find((o) => o.provincia === provincia)
  // Sem resposta da API mostram-se todas: quem recusa é sempre o servidor.
  const culturas = oferta ? CULTURAS_MVP.filter((c) => oferta.culturas?.some((o) => o.codigo === c.codigo)) : CULTURAS_MVP
  const estacoes = useMemo(() => (ofertas ?? []).flatMap((o) => o.estacoes ?? []).map((e) => ({ nome: (e.nome ?? '').replace(' (virtual)', ''), lat: e.latitude ?? 0, lon: e.longitude ?? 0, virtual: !!e.virtual })), [ofertas])
  const medida = Math.round(areaHa(vertices) * 100) / 100
  const erroDaArea = area.trim() ? erroArea(decimal(area), unidade) : ''
  const mudou = JSON.stringify(vertices) !== JSON.stringify(guardado)
  const completo = fazendaId && nome.trim().length >= 2 && cultura && area.trim() && !erroDaArea && vertices.length > 2 && municipioActual

  function mudar(v: Vertice[]) { setAviso(''); setVertices(v) }
  function dentro(p: Vertice) {
    if (!limites.dados || provinciaEm(p, limites.dados)) return true
    setAviso(FORA_DO_PILOTO); return false
  }
  function juntarCoordenadas() {
    const [lat, lon] = coordenadas.split(/[;\s]+|,(?=\s*-?\d+\.\d)/).filter(Boolean).map((x) => Number(x.replace(',', '.')))
    if (!Number.isFinite(lat) || !Number.isFinite(lon) || Math.abs(lat) > 90 || Math.abs(lon) > 180) { setAviso('Escreva a latitude e a longitude, por exemplo: -14.1200, 16.4300'); return }
    const p = { lat, lon }
    if (!dentro(p)) return
    setCoordenadas(''); setCentro(p); mudar([...vertices, p])
  }
  function usarLocalizacao() {
    const falhou = () => setAviso('Não foi possível obter a localização. Toque no mapa ou escreva as coordenadas.')
    if (!navigator.geolocation) { falhou(); return }
    navigator.geolocation.getCurrentPosition(({ coords }) => { const p = { lat: coords.latitude, lon: coords.longitude }; if (dentro(p)) { setAviso(''); setCentro(p) } }, falhou, { enableHighAccuracy: true, timeout: 15000 })
  }

  async function guardar(e: FormEvent) {
    e.preventDefault(); setErro(''); setOcupado(true)
    const comum = {
      nome: nome.trim(), municipio: municipioActual, ...(mudou ? { geometria: paraGeoJson(vertices) } : {}),
      fonteAgua: agua ? { tipo: agua, todoOAno: agua === 'SoChuva' || !todoOAno ? null : todoOAno === 'sim' } : null,
    }
    const areaPedida = { valor: decimal(area), unidade: unidadeApi(unidade) }
    try {
      if (parcela) await agricultor.alterarParcela(parcela.id!, { ...comum, ...(area !== areaInicial || unidade !== 'ha' ? { area: areaPedida } : {}) })
      else await agricultor.criarParcela({ ...comum, fazendaId, cultura: cultura as Cultura, area: areaPedida })
      dadosMudaram(); navegar('/agricultor/fazendas')
    } catch (x) { setErro(mensagemDeErro(x)); setOcupado(false) }
  }

  return <form className="pilha-g" onSubmit={guardar}>
    <Bloco>
      <Cabecalho kicker="FAZENDAS E PARCELAS" titulo={parcela ? `Editar ${parcela.nome}` : 'Nova parcela'}>Toque em cada canto da lavra. O sistema mede a área e escolhe onde se mede a chuva.</Cabecalho>
      <div className="fazenda-form-grelha">
        <label className="campo"><span>Fazenda</span><select required disabled={!!parcela} value={fazendaId} onChange={(e) => setFazendaId(e.target.value)}>{fazendas.map((f) => <option key={f.id} value={f.id}>{f.nome}</option>)}</select></label>
        <label className="campo"><span>Nome da parcela</span><input required maxLength={150} value={nome} onChange={(e) => setNome(e.target.value)} /></label>
      </div>
      <div className="linha mapa-accoes">
        <button type="button" className="botao-texto" onClick={usarLocalizacao}><Icone nome="localizacao" tamanho={16} /> Onde estou</button>
        <button type="button" className="botao-texto" disabled={!vertices.length} onClick={() => mudar(vertices.slice(0, -1))}>Desfazer</button>
        <button type="button" className="botao-texto" disabled={!vertices.length} onClick={() => mudar([])}>Limpar</button>
      </div>
      <MapaParcela vertices={vertices} onMudar={mudar} onFora={() => setAviso(FORA_DO_PILOTO)} limites={limites.dados} provincia={daFazenda} estacoes={estacoes} centro={centro} />
      {aviso && <p className="estado estado-erro" role="alert">{aviso}</p>}
      {limites.erro && <p className="estado estado-aviso" role="status">Os limites das províncias não carregaram. A zona é confirmada ao guardar.</p>}
      <p role="status" className="mapa-estado">{vertices.length === 0 ? 'Ainda não marcou a parcela.' : vertices.length < 3 ? `${vertices.length} de pelo menos 3 cantos.` : `Área medida: cerca de ${numero(medida)} ha.`}</p>
      <div className="linha mapa-coordenadas"><label className="campo"><span>Coordenadas (latitude, longitude)</span><input value={coordenadas} onChange={(e) => setCoordenadas(e.target.value)} placeholder="-14.1200, 16.4300" /></label><button type="button" className="botao botao-sec" disabled={!coordenadas.trim()} onClick={juntarCoordenadas}>Juntar canto</button></div>

      <div className="fazenda-form-grelha">
        <label className="campo"><span>Área declarada</span><div className="fazenda-area-campo"><input required aria-label="Área declarada" inputMode="decimal" placeholder="Ex.: 2,5" value={area} onChange={(e) => setArea(e.target.value)} aria-invalid={Boolean(erroDaArea)} /><select aria-label="Unidade da área" value={unidade} onChange={(e) => setUnidade(e.target.value as UnidadeArea)}>{UNIDADES.map((u) => <option key={u.valor} value={u.valor}>{unidadeApi(u.valor).toUpperCase()}</option>)}</select></div>{erroDaArea && <small className="campo-erro">{erroDaArea}</small>}{vertices.length > 2 && medida > 0 && <button type="button" className="botao-texto" onClick={() => { setArea(String(medida).replace('.', ',')); setUnidade('ha') }}>Usar a área medida</button>}</label>
        <label className="campo"><span>Cultura</span><select required disabled={!!parcela} value={cultura} onChange={(e) => setCultura(e.target.value as Cultura | '')}><option value="">Selecionar…</option>{(parcela ? CULTURAS_MVP : culturas).map((c) => <option key={c.codigo} value={c.codigo}>{c.nome}</option>)}</select></label>
      </div>
      {oferta?.aviso && <p className="estado estado-aviso" role="status">{oferta.aviso}</p>}
      <div className="fazenda-form-grelha">
        <label className="campo"><span>Província (pelo mapa)</span><input readOnly value={PROVINCIAS_MVP_OPCOES.find((p) => p.codigo === provincia)?.nome ?? ''} /></label>
        <label className="campo"><span>Município</span><select required value={municipioActual} onChange={(e) => setMunicipio(e.target.value)}><option value="">Selecionar…</option>{municipios.map((m) => <option key={m} value={m}>{m}</option>)}</select></label>
      </div>
      <div className="fazenda-form-grelha">
        <label className="campo"><span>Fonte de água (opcional)</span><select value={agua} onChange={(e) => setAgua(e.target.value as TipoFonteAgua | '')}><option value="" disabled={!!parcela?.fonteAgua}>Não indicar</option>{AGUA.map(([c, n]) => <option key={c} value={c}>{n}</option>)}</select></label>
        {agua && agua !== 'SoChuva' && <label className="campo"><span>Dura todo o ano?</span><select value={todoOAno} onChange={(e) => setTodoOAno(e.target.value as '' | 'sim' | 'nao')}><option value="">Não sei</option><option value="sim">Sim</option><option value="nao">Não</option></select></label>}
      </div>
      {parcela?.referencia && !mudou && <Campos itens={[['Onde se mede a chuva', <>{parcela.referencia.nome} {parcela.referencia.estacao && <MarcaEstacao virtual={parcela.referencia.virtual} />}</>], ['Porquê', parcela.referencia.motivo]]} />}
      {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
      <div className="dialogo-accoes"><Link className="botao botao-sec" to="/agricultor/fazendas">Cancelar</Link><button className="botao" disabled={ocupado || !completo}>{ocupado ? 'A guardar…' : 'Guardar parcela'}</button></div>
    </Bloco>
  </form>
}
