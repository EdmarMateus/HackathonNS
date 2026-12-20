/** A02 parcela: criar ou editar, com o contorno no mapa, a área medida, o município e a fonte de água num só ecrã. Uma fazenda nova regista-se aqui com a primeira parcela. */
import { useMemo, useRef, useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { agricultor, catalogos } from '../../api/servicos'
import type { Cultura, CulturasProvinciaResponse, FazendaResponse, ParcelaResponse, Provincia, TipoFonteAgua } from '../../api/openapi-tipos'
import type { UnidadeArea } from '../../api/tipos'
import { usePedido } from '../../hooks/usePedido'
import { ChuvaMensal } from '../../componentes/ChuvaMensal'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { MarcarNoMapa, type ModoMapa } from '../../componentes/MarcarNoMapa'
import { dadosMudaram } from '../../estado/dados'
import { useSessao } from '../../estado/sessao'
import { areaHa, centroDe, deGeoJson, paraGeoJson, provinciaEm, type Vertice } from '../../dominio/geometria'
import { CULTURAS_MVP, municipiosDaProvincia, PROVINCIAS_MVP_OPCOES } from '../../dominio/mvp'
import { Bloco, Cabecalho, Campos, MarcaEstacao, mensagemDeErro } from '../kit'
import { areaPedida, CampoArea, erroDaArea } from './CampoArea'

const AGUA: [TipoFonteAgua, string][] = [['SoChuva', 'Só chuva'], ['Rio', 'Rio'], ['Lago', 'Lago ou lagoa'], ['Poco', 'Poço ou cacimba'], ['Furo', 'Furo'], ['Charca', 'Charca']]

export function EditorParcela() {
  const { id } = useParams()
  const nova = !id || id === 'nova'
  const fazendas = usePedido((s) => agricultor.fazendas({ signal: s }), [])
  const parcela = usePedido(nova ? null : (s) => agricultor.parcela(id, { signal: s }), [id])
  const ofertas = usePedido((s) => catalogos.culturasPorProvincia({ signal: s }), [])
  return <Conteudo pedido={fazendas} vazio={(l) => l.length === 0 ? <Vazio titulo="Registe primeiro a fazenda" accao={<Link className="botao" to="/agricultor/fazendas/nova">Registar fazenda</Link>} /> : null}>
    {(lista) => nova ? <Formulario key="nova" fazendas={lista} ofertas={ofertas.dados} />
      : <Conteudo pedido={parcela}>{(p) => <Formulario key={p.id} fazendas={lista} ofertas={ofertas.dados} parcela={p} />}</Conteudo>}
  </Conteudo>
}

export function NovaFazenda() {
  const ofertas = usePedido((s) => catalogos.culturasPorProvincia({ signal: s }), [])
  return <Formulario fazendas={[]} ofertas={ofertas.dados} comFazenda />
}

function Formulario({ fazendas, ofertas, parcela, comFazenda = false }: { fazendas: FazendaResponse[]; ofertas?: CulturasProvinciaResponse[]; parcela?: ParcelaResponse; comFazenda?: boolean }) {
  const navegar = useNavigate()
  const sessao = useSessao()
  const limites = usePedido((s) => catalogos.limitesPiloto({ signal: s }), [])
  const guardado = useMemo(() => deGeoJson(parcela?.geometriaGeoJson), [parcela?.geometriaGeoJson])
  const [nomeFazenda, setNomeFazenda] = useState('')
  const [areaFazenda, setAreaFazenda] = useState('')
  const [unidadeFazenda, setUnidadeFazenda] = useState<UnidadeArea>('ha')
  const criada = useRef('') // a fazenda já ficou registada e só a parcela falhou: repetir não a duplica
  const [fazendaId, setFazendaId] = useState(parcela?.fazendaId ?? fazendas[0]?.id ?? '')
  const [nome, setNome] = useState(parcela?.nome ?? '')
  const [cultura, setCultura] = useState<Cultura | ''>(parcela?.cultura ?? '')
  const areaInicial = parcela ? String(parcela.areaHa ?? parcela.areaHectares ?? '').replace('.', ',') : ''
  const [area, setArea] = useState(areaInicial)
  const [unidade, setUnidade] = useState<UnidadeArea>('ha')
  const [vertices, setVertices] = useState<Vertice[]>(guardado)
  const [modo, setModo] = useState<ModoMapa>(guardado.length === 1 ? 'ponto' : 'contorno')
  const [municipio, setMunicipio] = useState(parcela?.municipio ?? '')
  const [agua, setAgua] = useState<TipoFonteAgua | ''>(parcela?.fonteAgua?.tipo ?? '')
  const [todoOAno, setTodoOAno] = useState<'' | 'sim' | 'nao'>(parcela?.fonteAgua?.todoOAno == null ? '' : parcela.fonteAgua.todoOAno ? 'sim' : 'nao')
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
  // Numa província sem culturas à venda regista-se só a fazenda.
  const soFazenda = comFazenda && !!oferta && culturas.length === 0
  const medida = Math.round(areaHa(vertices) * 100) / 100
  const mudou = JSON.stringify(vertices) !== JSON.stringify(guardado)
  const marcada = modo === 'ponto' ? vertices.length === 1 : vertices.length > 2
  const parcelaCompleta = nome.trim().length >= 2 && cultura && area.trim() && !erroDaArea(area, unidade)
  const fazendaCompleta = comFazenda ? nomeFazenda.trim().length >= 2 && provincia && areaFazenda.trim() && !erroDaArea(areaFazenda, unidadeFazenda) : fazendaId
  const completo = fazendaCompleta && marcada && municipioActual && (soFazenda || parcelaCompleta)

  async function guardarFazenda() {
    const centro = centroDe(vertices)
    const dados = {
      nome: nomeFazenda.trim(), area: areaPedida(areaFazenda, unidadeFazenda),
      localizacao: { provincia: provincia as Provincia, municipio: municipioActual, latitude: centro.lat, longitude: centro.lon, origem: 'PontoNoMapa' as const },
    }
    if (criada.current) await agricultor.alterarFazenda(criada.current, dados)
    else criada.current = (await agricultor.criarFazenda({ ...dados, agricultorId: sessao.agricultorId ?? undefined })).id ?? ''
    return criada.current
  }

  async function guardar(e: FormEvent) {
    e.preventDefault(); setErro(''); setOcupado(true)
    const comum = {
      nome: nome.trim(), municipio: municipioActual, ...(mudou ? { geometria: paraGeoJson(vertices) } : {}),
      fonteAgua: agua ? { tipo: agua, todoOAno: agua === 'SoChuva' || !todoOAno ? null : todoOAno === 'sim' } : null,
    }
    try {
      const dona = comFazenda ? await guardarFazenda() : fazendaId
      if (parcela) await agricultor.alterarParcela(parcela.id!, { ...comum, ...(area !== areaInicial || unidade !== 'ha' ? { area: areaPedida(area, unidade) } : {}) })
      else if (!soFazenda) await agricultor.criarParcela({ ...comum, fazendaId: dona, cultura: cultura as Cultura, area: areaPedida(area, unidade) })
      dadosMudaram(); navegar('/agricultor/fazendas')
    } catch (x) { setErro(`${criada.current ? 'A fazenda ficou registada, mas a parcela ainda não. ' : ''}${mensagemDeErro(x)}`); setOcupado(false) }
  }

  return <form className="pilha-g" onSubmit={guardar}>
    <Bloco>
      <Cabecalho kicker="FAZENDAS E PARCELAS" titulo={parcela ? `Editar ${parcela.nome}` : comFazenda ? 'Registar fazenda' : 'Nova parcela'}>{comFazenda ? 'Marque no mapa a parcela que quer segurar. Pode acrescentar outras depois.' : 'Toque em cada canto da lavra. O sistema mede a área e escolhe onde se mede a chuva.'}</Cabecalho>
      {comFazenda
        ? <div className="fazenda-form-grelha">
          <label className="campo"><span>Nome da fazenda</span><input required maxLength={150} value={nomeFazenda} onChange={(e) => setNomeFazenda(e.target.value)} /></label>
          <CampoArea rotulo="Área total da fazenda" valor={areaFazenda} unidade={unidadeFazenda} onMudar={(v, u) => { setAreaFazenda(v); setUnidadeFazenda(u) }} />
        </div>
        : <div className="fazenda-form-grelha">
          <label className="campo"><span>Fazenda</span><select required disabled={!!parcela} value={fazendaId} onChange={(e) => setFazendaId(e.target.value)}>{fazendas.map((f) => <option key={f.id} value={f.id}>{f.nome}</option>)}</select></label>
          <label className="campo"><span>Nome da parcela</span><input required maxLength={150} value={nome} onChange={(e) => setNome(e.target.value)} /></label>
        </div>}
      <MarcarNoMapa vertices={vertices} onMudar={setVertices} modo={modo} onModo={setModo} limites={limites.dados} semLimites={!!limites.erro} provincia={daFazenda} ofertas={ofertas} />
      {modo === 'ponto' && !soFazenda && <p className="secundario pequeno">Com um ponto guarda-se a zona. Para simular o seguro é preciso o contorno.</p>}
      <div className="fazenda-form-grelha">
        <label className="campo"><span>Província (pelo mapa)</span><input readOnly value={PROVINCIAS_MVP_OPCOES.find((p) => p.codigo === provincia)?.nome ?? ''} /></label>
        <label className="campo"><span>Município</span><select required value={municipioActual} onChange={(e) => setMunicipio(e.target.value)}><option value="">Selecionar…</option>{municipios.map((m) => <option key={m} value={m}>{m}</option>)}</select></label>
      </div>
      {oferta?.aviso && <p className="estado estado-aviso" role="status">{oferta.aviso}{soFazenda && ' Pode registar a fazenda sem parcela.'}</p>}
      {!soFazenda && <>
        {comFazenda && <label className="campo"><span>Nome da parcela</span><input required maxLength={150} value={nome} onChange={(e) => setNome(e.target.value)} /></label>}
        <div className="fazenda-form-grelha">
          <CampoArea rotulo="Área declarada da parcela" valor={area} unidade={unidade} onMudar={(v, u) => { setArea(v); setUnidade(u) }}>{vertices.length > 2 && medida > 0 && <button type="button" className="botao-texto" onClick={() => { setArea(String(medida).replace('.', ',')); setUnidade('ha') }}>Usar a área medida</button>}</CampoArea>
          <label className="campo"><span>Cultura</span><select required disabled={!!parcela} value={cultura} onChange={(e) => setCultura(e.target.value as Cultura | '')}><option value="">Selecionar…</option>{(parcela ? CULTURAS_MVP : culturas).map((c) => <option key={c.codigo} value={c.codigo}>{c.nome}</option>)}</select></label>
        </div>
        <div className="fazenda-form-grelha">
          <label className="campo"><span>Fonte de água (opcional)</span><select value={agua} onChange={(e) => setAgua(e.target.value as TipoFonteAgua | '')}><option value="" disabled={!!parcela?.fonteAgua}>Não indicar</option>{AGUA.map(([c, n]) => <option key={c} value={c}>{n}</option>)}</select></label>
          {agua && agua !== 'SoChuva' && <label className="campo"><span>Dura todo o ano?</span><select value={todoOAno} onChange={(e) => setTodoOAno(e.target.value as '' | 'sim' | 'nao')}><option value="">Não sei</option><option value="sim">Sim</option><option value="nao">Não</option></select></label>}
        </div>
      </>}
      {parcela?.referencia && !mudou && <Campos itens={[['Onde se mede a chuva', <>{parcela.referencia.nome} {parcela.referencia.estacao && <MarcaEstacao virtual={parcela.referencia.virtual} />}</>], ['Porquê', parcela.referencia.motivo]]} />}
      {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
      <div className="dialogo-accoes"><Link className="botao botao-sec" to="/agricultor/fazendas">Cancelar</Link><button className="botao" disabled={ocupado || !completo}>{ocupado ? 'A guardar…' : comFazenda ? soFazenda ? 'Registar só a fazenda' : 'Registar fazenda e parcela' : 'Guardar parcela'}</button></div>
    </Bloco>
    {parcela?.id && guardado.length > 0 && !mudou && <Bloco><ChuvaMensal parcelaId={parcela.id} cultura={parcela.cultura} /></Bloco>}
  </form>
}
