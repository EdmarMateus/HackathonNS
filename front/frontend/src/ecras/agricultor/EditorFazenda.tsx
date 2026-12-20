/** A02 fazenda: mudar o nome, a área e o ponto no mapa. O contorno que conta para o seguro é o de cada parcela. */
import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { agricultor, catalogos } from '../../api/servicos'
import type { FazendaResponse, Provincia } from '../../api/openapi-tipos'
import type { UnidadeArea } from '../../api/tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo } from '../../componentes/Estados'
import { MarcarNoMapa } from '../../componentes/MarcarNoMapa'
import { dadosMudaram } from '../../estado/dados'
import { provinciaEm, type Vertice } from '../../dominio/geometria'
import { municipiosDaProvincia, PROVINCIAS_MVP_OPCOES } from '../../dominio/mvp'
import { Bloco, Cabecalho, mensagemDeErro } from '../kit'
import { areaPedida, CampoArea, erroDaArea } from './CampoArea'

export function EditorFazenda() {
  const { id } = useParams()
  const fazendas = usePedido((s) => agricultor.fazendas({ signal: s }), [])
  return <Conteudo pedido={fazendas}>{(l) => {
    const f = l.find((x) => x.id === id)
    return f ? <Formulario key={f.id} f={f} /> : <p className="estado estado-erro" role="alert">Fazenda não encontrada. <Link to="/agricultor/fazendas">Voltar às fazendas</Link></p>
  }}</Conteudo>
}

function Formulario({ f }: { f: FazendaResponse }) {
  const navegar = useNavigate()
  const limites = usePedido((s) => catalogos.limitesPiloto({ signal: s }), [])
  const ofertas = usePedido((s) => catalogos.culturasPorProvincia({ signal: s }), [])
  const l = f.localizacao
  const areaInicial = String(f.areaHa ?? f.areaHectares ?? '').replace('.', ',')
  const [inicial] = useState<Vertice[]>(l?.latitude != null && l.longitude != null ? [{ lat: l.latitude, lon: l.longitude }] : [])
  const [ponto, setPonto] = useState(inicial)
  const [nome, setNome] = useState(f.nome ?? '')
  const [area, setArea] = useState(areaInicial)
  const [unidade, setUnidade] = useState<UnidadeArea>('ha')
  const [municipio, setMunicipio] = useState(l?.municipio ?? '')
  const [erro, setErro] = useState('')
  const [ocupado, setOcupado] = useState(false)

  const provincia = ((ponto.length && limites.dados ? provinciaEm(ponto[0], limites.dados) : '') || l?.provincia || '') as Provincia | ''
  const municipios = municipiosDaProvincia(provincia)
  const municipioActual = municipios.includes(municipio) ? municipio : ''
  const moveu = JSON.stringify(ponto) !== JSON.stringify(inicial) || municipioActual !== l?.municipio
  const completo = nome.trim().length >= 2 && area.trim() && !erroDaArea(area, unidade) && municipioActual

  async function guardar(e: FormEvent) {
    e.preventDefault(); setErro(''); setOcupado(true)
    try {
      await agricultor.alterarFazenda(f.id!, {
        nome: nome.trim(), ...(area !== areaInicial || unidade !== 'ha' ? { area: areaPedida(area, unidade) } : {}),
        ...(moveu ? { localizacao: { provincia: provincia as Provincia, municipio: municipioActual, comuna: l?.comuna, referencia: l?.referencia, latitude: ponto[0]?.lat ?? null, longitude: ponto[0]?.lon ?? null, origem: ponto.length ? 'PontoNoMapa' as const : null } } : {}),
      })
      dadosMudaram(); navegar('/agricultor/fazendas')
    } catch (x) { setErro(mensagemDeErro(x)); setOcupado(false) }
  }

  return <form onSubmit={guardar}><Bloco>
    <Cabecalho kicker="FAZENDAS E PARCELAS" titulo={`Editar ${f.nome}`}>Marque onde fica a fazenda. O contorno marca-se em cada parcela.</Cabecalho>
    <div className="fazenda-form-grelha">
      <label className="campo"><span>Nome da fazenda</span><input required maxLength={150} value={nome} onChange={(e) => setNome(e.target.value)} /></label>
      <CampoArea rotulo="Área total da fazenda" valor={area} unidade={unidade} onMudar={(v, u) => { setArea(v); setUnidade(u) }} />
    </div>
    <MarcarNoMapa vertices={ponto} onMudar={setPonto} modo="ponto" limites={limites.dados} semLimites={!!limites.erro} provincia={l?.provincia} ofertas={ofertas.dados} />
    <div className="fazenda-form-grelha">
      <label className="campo"><span>Província (pelo mapa)</span><input readOnly value={PROVINCIAS_MVP_OPCOES.find((p) => p.codigo === provincia)?.nome ?? ''} /></label>
      <label className="campo"><span>Município</span><select required value={municipioActual} onChange={(e) => setMunicipio(e.target.value)}><option value="">Selecionar…</option>{municipios.map((m) => <option key={m} value={m}>{m}</option>)}</select></label>
    </div>
    {erro && <p className="estado estado-erro" role="alert">{erro}</p>}
    <div className="dialogo-accoes"><Link className="botao botao-sec" to="/agricultor/fazendas">Cancelar</Link><button className="botao" disabled={ocupado || !completo}>{ocupado ? 'A guardar…' : 'Guardar fazenda'}</button></div>
  </Bloco></form>
}
