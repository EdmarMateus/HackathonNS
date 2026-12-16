import { useState } from 'react'
import { Link } from 'react-router'
import { api, ApiErro } from '../../api'
import type { Cultura, Fazenda, OrigemCoordenadas, Provincia } from '../../api/tipos'
import { Campo, lerNumero, Seleccao } from '../../componentes/Campo'
import { Carregando, Erro } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { usePedido } from '../../hooks/usePedido'
import { dadosMudaram, mostrarToast } from '../../estado/dados'
import { numero } from '../../dominio/formato'
import { useAgricultor } from './contexto'

export function Fazendas() {
  const { pedido } = useAgricultor()
  const [novaFazenda, setNovaFazenda] = useState(false)
  const [parcelaEm, setParcelaEm] = useState<string | null>(null)
  if (pedido.erro && !pedido.dados) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!pedido.dados) return <Carregando />
  const { fazendas, parcelas, agricultor } = pedido.dados
  const totalArea = fazendas.reduce((s, f) => s + f.areaHectares, 0)
  const totalParcelas = parcelas.length

  return (
    <div className="pilha-g">
      <header className="pagina-topo">
        <div>
          <p className="pagina-kicker">A MINHA TERRA</p>
          <h1>Fazendas e parcelas</h1>
          <p className="secundario">A fazenda diz onde fica a sua terra. A parcela é o pedaço com uma cultura: é a parcela que fica segurada.</p>
        </div>
        {fazendas.length > 0 && !novaFazenda && <button className="botao" onClick={() => setNovaFazenda(true)}><Icone nome="mais" /> Registar fazenda</button>}
      </header>

      <div className="pagina-resumo" aria-label="Resumo">
        <section className="bloco resumo-cartao"><span className="icone-caixa"><Icone nome="mapa" /></span><span className="secundario">Fazendas</span><strong>{fazendas.length}</strong></section>
        <section className="bloco resumo-cartao"><span className="icone-caixa chuva"><Icone nome="planta" /></span><span className="secundario">Parcelas</span><strong>{totalParcelas}</strong></section>
        <section className="bloco resumo-cartao"><span className="icone-caixa milho"><Icone nome="grafico" /></span><span className="secundario">Área total</span><strong>{numero(totalArea)} ha</strong></section>
      </div>

      {fazendas.length === 0 && !novaFazenda && (
        <div className="estado estado-vazio">
          <h3>Ainda não registou nenhuma fazenda.</h3>
          <p>Registe a fazenda para depois adicionar parcelas e simular o seguro.</p>
          <button className="botao" onClick={() => setNovaFazenda(true)}><Icone nome="mais" /> Registar fazenda</button>
        </div>
      )}

      <div className="lista-fazendas">
        {fazendas.map((f) => {
          const ps = parcelas.filter((p) => p.fazendaId === f.id)
          const usada = ps.reduce((s, p) => s + p.areaHectares, 0)
          const livre = Math.max(0, f.areaHectares - usada)
          return (
            <section key={f.id} className="bloco fazenda-cartao" aria-labelledby={`f-${f.id}`}>
              <div className="fazenda-cabeca">
                <div className="fazenda-identidade">
                  <span className="icone-caixa" aria-hidden="true"><Icone nome="mapa" /></span>
                  <div>
                    <h2 id={`f-${f.id}`}>{f.nome}</h2>
                    <div className="fazenda-meta">
                      <span><Icone nome="mapa" tamanho={15} /> {[f.localizacao.municipio, f.localizacao.provinciaNome].filter(Boolean).join(', ') || 'Localização por indicar'}</span>
                      {f.localizacao.referencia && <span>{f.localizacao.referencia}</span>}
                      {f.localizacao.latitude != null && <span>GPS {f.localizacao.latitude.toFixed(4)}, {f.localizacao.longitude?.toFixed(4)}</span>}
                    </div>
                  </div>
                </div>
                <span className="fazenda-area">{numero(f.areaHectares)} ha no total</span>
              </div>

              <div className="tabela-rolar" role="region" aria-label={`Parcelas de ${f.nome}`} tabIndex={0}>
                <table className="tabela">
                  <thead><tr><th scope="col">Parcela</th><th scope="col">Cultura</th><th scope="col" className="num">Área</th></tr></thead>
                  <tbody>
                    {ps.length === 0 && <tr><td colSpan={3}><p className="tabela-vazia">Sem parcelas. Adicione uma parcela para poder segurar esta fazenda.</p></td></tr>}
                    {ps.map((p) => <tr key={p.id}><td><strong>{p.nome}</strong></td><td>{p.culturaNome}</td><td className="num">{numero(p.areaHectares)} ha</td></tr>)}
                  </tbody>
                  <tfoot><tr><th scope="row" colSpan={2}>Área usada / livre</th><td className="num">{numero(usada)} / {numero(livre)} ha</td></tr></tfoot>
                </table>
              </div>

              {parcelaEm === f.id ? <NovaParcela fazenda={f} livre={livre} onFeito={() => setParcelaEm(null)} />
                : <div className="cartao-acoes">
                    <button className="botao botao-sec" onClick={() => setParcelaEm(f.id)} disabled={livre <= 0}><Icone nome="mais" /> Adicionar parcela</button>
                    {ps.length > 0 && <Link className="botao" to="/agricultor/simular">Simular seguro</Link>}
                    {livre <= 0 && <span className="pequeno secundario">Toda a área desta fazenda já está distribuída por parcelas.</span>}
                  </div>}
            </section>
          )
        })}
      </div>

      {novaFazenda ? <NovaFazenda agricultorId={agricultor.id} onFeito={() => setNovaFazenda(false)} /> : fazendas.length > 0 && <button className="botao botao-sec" onClick={() => setNovaFazenda(true)}><Icone nome="mais" /> Registar outra fazenda</button>}
    </div>
  )
}

function NovaFazenda({ agricultorId, onFeito }: { agricultorId: string; onFeito: () => void }) {
  const provincias = usePedido((signal) => api.provincias({ signal }), [])
  const [f, setF] = useState({ nome: '', area: '', provincia: 'Huila', municipio: '', comuna: '', referencia: '', lat: '', lon: '', origem: '' as OrigemCoordenadas | '' })
  const [tocado, setTocado] = useState(false)
  const [erro, setErro] = useState('')
  const [gps, setGps] = useState('')
  const [aEnviar, setAEnviar] = useState(false)
  const area = lerNumero(f.area)
  const erros = { nome: f.nome.trim() ? '' : 'Dê um nome à fazenda (ex.: Lavra do rio).', area: area > 0 ? '' : 'Indique a área em hectares (ex.: 2,5).', municipio: f.municipio.trim() ? '' : 'Indique o município.' }

  function usarGps() {
    if (!navigator.geolocation) { setGps('Este aparelho não dá a localização. Escreva as coordenadas ou deixe em branco.'); return }
    setGps('A obter a localização…')
    navigator.geolocation.getCurrentPosition(
      (p) => { setF((x) => ({ ...x, lat: p.coords.latitude.toFixed(5), lon: p.coords.longitude.toFixed(5), origem: 'Gps' })); setGps(`Localização obtida (precisão ${Math.round(p.coords.accuracy)} m).`) },
      () => setGps('Não foi possível obter a localização. Pode escrever as coordenadas ou deixar em branco.'),
      { enableHighAccuracy: true, timeout: 10000 },
    )
  }

  async function enviar(e: React.FormEvent) {
    e.preventDefault(); setTocado(true)
    if (Object.values(erros).some(Boolean)) return
    setAEnviar(true); setErro('')
    try {
      await api.criarFazenda({ agricultorId, nome: f.nome.trim(), areaHectares: area, localizacao: { provincia: f.provincia as Provincia, municipio: f.municipio.trim(), comuna: f.comuna.trim() || null, referencia: f.referencia.trim() || null, latitude: f.lat ? lerNumero(f.lat) : null, longitude: f.lon ? lerNumero(f.lon) : null, precisaoMetros: null, origem: f.lat ? (f.origem || 'Informada') : null } })
      dadosMudaram(); mostrarToast({ titulo: 'Fazenda registada', tom: 'folha' }); onFeito()
    } catch (x) { setErro(x instanceof ApiErro ? x.message : 'Não foi possível registar.') } finally { setAEnviar(false) }
  }

  return (
    <form className="bloco pilha form" onSubmit={enviar} noValidate aria-labelledby="t-nf">
      <h2 id="t-nf">Nova fazenda</h2>
      <Campo rotulo="Nome da fazenda" valor={f.nome} onMudar={(v) => setF({ ...f, nome: v })} erro={tocado ? erros.nome : ''} />
      <Campo rotulo="Área total" valor={f.area} onMudar={(v) => setF({ ...f, area: v })} sufixo="ha" inputMode="decimal" erro={tocado ? erros.area : ''} ajuda="1 hectare = 100 m × 100 m, mais ou menos um campo de futebol." />
      <Seleccao rotulo="Província" valor={f.provincia} onMudar={(v) => setF({ ...f, provincia: v })} opcoes={(provincias.dados ?? [{ codigo: 'Huila', nome: 'Huíla' }]).map((p) => ({ valor: p.codigo, nome: p.nome }))} ajuda="Define a estação que mede a chuva da sua lavra." />
      <div className="duas-colunas">
        <Campo rotulo="Município" valor={f.municipio} onMudar={(v) => setF({ ...f, municipio: v })} erro={tocado ? erros.municipio : ''} />
        <Campo rotulo="Comuna (opcional)" valor={f.comuna} onMudar={(v) => setF({ ...f, comuna: v })} />
      </div>
      <Campo rotulo="Como chegar (opcional)" valor={f.referencia} onMudar={(v) => setF({ ...f, referencia: v })} ajuda="Ex.: depois da escola, junto ao rio." />
      <fieldset className="pilha">
        <legend>Localização (opcional, ajuda a escolher a estação mais próxima)</legend>
        <button type="button" className="botao botao-sec" onClick={usarGps}><Icone nome="mapa" /> Usar a localização deste telemóvel</button>
        {gps && <p className="pequeno" role="status">{gps}</p>}
        <div className="duas-colunas">
          <Campo rotulo="Latitude" valor={f.lat} onMudar={(v) => setF({ ...f, lat: v, origem: 'Informada' })} inputMode="decimal" />
          <Campo rotulo="Longitude" valor={f.lon} onMudar={(v) => setF({ ...f, lon: v, origem: 'Informada' })} inputMode="decimal" />
        </div>
      </fieldset>
      {erro && <p className="erro-texto" role="alert">{erro} Nada foi guardado.</p>}
      <div className="linha"><button className="botao" disabled={aEnviar}>{aEnviar ? 'A registar…' : 'Registar fazenda'}</button><button type="button" className="botao botao-sec" onClick={onFeito}>Cancelar</button></div>
    </form>
  )
}

function NovaParcela({ fazenda, livre, onFeito }: { fazenda: Fazenda; livre: number; onFeito: () => void }) {
  const culturas = usePedido((signal) => api.culturas({ signal }), [])
  const [f, setF] = useState({ nome: '', cultura: 'Milho', area: '' })
  const [tocado, setTocado] = useState(false)
  const [erro, setErro] = useState('')
  const [aEnviar, setAEnviar] = useState(false)
  const area = lerNumero(f.area)
  const erros = { nome: f.nome.trim() ? '' : 'Dê um nome à parcela.', area: !(area > 0) ? 'Indique a área em hectares.' : area > livre + 1e-9 ? `A soma das parcelas passa a área da fazenda: só restam ${numero(livre)} ha.` : '' }

  async function enviar(e: React.FormEvent) {
    e.preventDefault(); setTocado(true)
    if (Object.values(erros).some(Boolean)) return
    setAEnviar(true); setErro('')
    try {
      await api.criarParcela({ fazendaId: fazenda.id, nome: f.nome.trim(), cultura: f.cultura as Cultura, areaHectares: area })
      dadosMudaram(); mostrarToast({ titulo: 'Parcela registada', tom: 'folha' }); onFeito()
    } catch (x) { setErro(x instanceof ApiErro ? x.message : 'Não foi possível registar.') } finally { setAEnviar(false) }
  }
  return (
    <form className="pilha form sub-form" onSubmit={enviar} noValidate>
      <h3>Nova parcela em {fazenda.nome}</h3>
      <Campo rotulo="Nome da parcela" valor={f.nome} onMudar={(v) => setF({ ...f, nome: v })} erro={tocado ? erros.nome : ''} />
      <Seleccao rotulo="Cultura" valor={f.cultura} onMudar={(v) => setF({ ...f, cultura: v })} opcoes={(culturas.dados ?? [{ codigo: 'Milho', nome: 'Milho' }]).map((c) => ({ valor: c.codigo, nome: c.nome }))} ajuda="Nesta campanha há seguro para o milho." />
      <Campo rotulo="Área" valor={f.area} onMudar={(v) => setF({ ...f, area: v })} sufixo="ha" inputMode="decimal" erro={tocado || f.area ? erros.area : ''} ajuda={`Livre nesta fazenda: ${numero(livre)} ha.`} />
      {erro && <p className="erro-texto" role="alert">{erro} Nada foi guardado.</p>}
      <div className="linha"><button className="botao" disabled={aEnviar}>{aEnviar ? 'A registar…' : 'Registar parcela'}</button><button type="button" className="botao botao-sec" onClick={onFeito}>Cancelar</button></div>
    </form>
  )
}
