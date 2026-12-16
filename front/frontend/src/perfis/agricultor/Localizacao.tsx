import { useState } from 'react'
import { Link } from 'react-router'
import { Carregando, Erro } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { numero } from '../../dominio/formato'
import { useAgricultor } from './contexto'

export function Localizacao() {
  const { pedido } = useAgricultor()
  const [seleccionadaId, setSeleccionadaId] = useState<string | null>(null)
  if (pedido.erro && !pedido.dados) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!pedido.dados) return <Carregando />

  const { fazendas, parcelas, apolices } = pedido.dados
  const seleccionada = fazendas.find((f) => f.id === seleccionadaId) ?? fazendas[0]
  const parcelasDaFazenda = seleccionada ? parcelas.filter((p) => p.fazendaId === seleccionada.id) : []
  const apolicesDaFazenda = apolices.filter((a) => parcelasDaFazenda.some((p) => p.id === a.parcelaId))
  const local = seleccionada?.localizacao
  const zona = local ? [local.provinciaNome, local.municipio, local.comuna].filter(Boolean).join(' · ') : ''
  const temCoordenadas = local?.latitude != null && local.longitude != null
  const coordenadas = temCoordenadas ? `${local.latitude},${local.longitude}` : ''
  const mapaGoogle = temCoordenadas
    ? `https://www.google.com/maps?q=${encodeURIComponent(coordenadas)}&z=15&output=embed`
    : ''

  return (
    <div className="pilha-g localizacao-pagina">
      <header className="pagina-topo">
        <div>
          <p className="pagina-kicker">A MINHA TERRA</p>
          <p className="secundario">Escolha uma fazenda no mapa para consultar a zona, as parcelas e o seguro associado.</p>
        </div>
      </header>

      {fazendas.length === 0 ? (
        <section className="bloco localizacao-vazia">
          <Icone nome="localizacao" tamanho={30} />
          <h2>Adicione uma fazenda para a ver no mapa</h2>
          <p className="secundario">Depois de registar a fazenda, pode consultar aqui a zona e a localização.</p>
          <Link className="botao" to="/agricultor/fazendas"><Icone nome="mais" /> Registar fazenda</Link>
        </section>
      ) : (
        <div className="localizacao-grelha">
          <section className="bloco mapa-fazendas" aria-label="Mapa Google da fazenda selecionada">
            {mapaGoogle ? (
              <iframe className="mapa-google" src={mapaGoogle} title={`Mapa Google da fazenda ${seleccionada?.nome}`} loading="lazy" referrerPolicy="strict-origin-when-cross-origin" allowFullScreen />
            ) : temCoordenadas ? (
              <div className="mapa-sem-coordenadas" role="status">
                <Icone nome="mapa" tamanho={28} />
                <strong>As coordenadas desta fazenda estão registadas.</strong>
                <span>Registe latitude e longitude para mostrar esta localização no mapa.</span>
              </div>
            ) : (
              <div className="mapa-sem-coordenadas" role="status">
                <Icone nome="localizacao" tamanho={28} />
                <strong>Esta fazenda ainda não tem coordenadas GPS.</strong>
                <span>Registe latitude e longitude para ver a localização no Google Maps.</span>
                <Link to="/agricultor/fazendas">Ver cadastro da fazenda</Link>
              </div>
            )}
            <div className="mapa-seleccao" aria-label="Selecionar fazenda">
              {fazendas.map((fazenda) => (
                <button key={fazenda.id} type="button" className={seleccionada?.id === fazenda.id ? 'seleccionada' : ''} onClick={() => setSeleccionadaId(fazenda.id)} aria-pressed={seleccionada?.id === fazenda.id}>
                  <Icone nome="mapa" tamanho={16} /> {fazenda.nome}
                </button>
              ))}
            </div>
          </section>

          {seleccionada && <section className="bloco fazenda-seleccionada" aria-live="polite" aria-labelledby="titulo-fazenda-seleccionada">
            <p className="pagina-kicker">FAZENDA SELECCIONADA</p>
            <h2 id="titulo-fazenda-seleccionada">{seleccionada.nome}</h2>
            <p className="secundario">{zona || 'Zona por indicar'}</p>

            <div className="localizacao-detalhes">
              <h3 className="sr-only">Parcelas</h3>
              {parcelasDaFazenda.length ? parcelasDaFazenda.map((parcela) => (
                <div className="localizacao-linha" key={parcela.id}>
                  <Icone nome="planta" />
                  <span><strong>{parcela.nome}</strong><small>{parcela.culturaNome} · {numero(parcela.areaHectares)} hectares</small></span>
                </div>
              )) : <p className="localizacao-linha-vazia">Ainda não há parcelas nesta fazenda.</p>}

              <div className="localizacao-linha">
                <Icone nome="localizacao" />
                <span><strong>{local?.comuna || local?.municipio || 'Zona por indicar'}</strong><small>{local?.origem ? `Localização: ${local.origem.toLocaleLowerCase()}` : 'Fonte de localização por indicar'}</small></span>
              </div>
              {local?.latitude != null && local.longitude != null && <p className="localizacao-coordenadas">GPS {local.latitude.toFixed(4)}, {local.longitude.toFixed(4)}</p>}

              {apolicesDaFazenda.map((apolice) => (
                <div className="localizacao-linha" key={apolice.id}>
                  <Icone nome="escudo" />
                  <span><strong>Apólice associada</strong><small>{apolice.numero} · {apolice.estadoNome}</small></span>
                </div>
              ))}
            </div>

            <Link className="botao localizacao-adicionar" to="/agricultor/fazendas"><Icone nome="mais" /> Adicionar fazenda</Link>
          </section>}
        </div>
      )}
    </div>
  )
}
