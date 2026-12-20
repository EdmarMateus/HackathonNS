/** A01 início, A02 fazendas e parcelas, A03 zona e localização — tudo da API (sem dados de exemplo). */
import { GraficoColunas } from '../../componentes/GraficoColunas'
import { useState } from 'react'
import { Link } from 'react-router'
import { agricultor } from '../../api/servicos'
import type { SerieDiariaPontoResponse } from '../../api/openapi-tipos'
import { usePedido } from '../../hooks/usePedido'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { temPoligono } from '../../dominio/geometria'
import { aoa, Bloco, Cabecalho, Campos, data, dataHora, mm, numero, plural, MarcaEstacao } from '../kit'

/** Série diária: uma coluna por dia; dia sem valor = tracejado (em falta não é zero). */
export function SerieChuva({ serie }: { serie: SerieDiariaPontoResponse[] }) {
  const semValor = serie.filter((p) => p.mm == null).length
  return <GraficoColunas unidade="mm" altura={130} descricao={`Chuva diária de ${serie.length} dias; ${plural(semValor, 'dia', 'dias')} sem valor.`}
    grupos={serie.map((p) => ({ chave: p.data ?? '', titulo: `${data(p.data)}: ${p.mm == null ? 'sem dados' : mm(p.mm)}`, colunas: [{ valor: p.mm, classe: 'serie-inamet' }] }))}
    inicio={data(serie[0]?.data)} fim={data(serie[serie.length - 1]?.data)}
    legenda={[['serie-inamet', 'Chuva de cada dia'], ...(semValor > 0 ? [['falta', `${plural(semValor, 'dia sem valor', 'dias sem valor')} (em falta, não é zero)`] as [string, string]] : [])]} />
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


export function Fazendas() {
  const fazendas = usePedido((sig) => agricultor.fazendas({ signal: sig }), [])
  const parcelas = usePedido((sig) => agricultor.parcelas(undefined, { signal: sig }), [])
  return (
    <div className="pilha-g">
      <Bloco>
        <Cabecalho kicker="A SUA LAVRA" titulo="Fazendas e parcelas" accoes={<span className="linha"><Link className="botao" to="/agricultor/fazendas/nova">Registar fazenda</Link>{(fazendas.dados?.length ?? 0) > 0 && <Link className="botao botao-sec" to="/agricultor/fazendas/parcela/nova">Acrescentar parcela</Link>}</span>} />
        <Conteudo pedido={fazendas} vazio={(l) => l.length === 0 ? <Vazio titulo="Ainda não registou nenhuma fazenda">Registe a fazenda e marque a parcela no mapa para poder simular um seguro.</Vazio> : null}>
          {(l) => <div className="pilha">{l.map((f) => {
            const ps = (parcelas.dados ?? []).filter((p) => p.fazendaId === f.id)
            return <article key={f.id} className="bloco">
              <h3>{f.nome}</h3>
              <Campos itens={[['Província', f.localizacao?.provinciaNome ?? f.localizacao?.provincia], ['Município', f.localizacao?.municipio], ['Área', `${numero(f.areaHa ?? f.areaHectares ?? 0)} ha`], ['Coordenadas', f.localizacao?.latitude != null ? `${f.localizacao.latitude}, ${f.localizacao.longitude}` : 'Sem coordenadas']]} />
              <p className="secundario">{plural(ps.length, 'parcela', 'parcelas')} · <Link to={`/agricultor/fazendas/${f.id}/editar`}>Editar fazenda</Link></p>
              {ps.length > 0 && <div className="tabela-rolar"><table className="tabela"><thead><tr><th>Parcela</th><th>Cultura</th><th className="num">Área</th><th>Onde se mede a chuva</th><th /></tr></thead><tbody>
                {ps.map((p) => {
                  const marcada = temPoligono(p.geometriaGeoJson)
                  return <tr key={p.id}><td><strong>{p.nome}</strong><br /><small className="secundario">{[p.municipio, p.provinciaNome].filter(Boolean).join(', ')}</small></td><td>{p.culturaNome ?? p.cultura}</td><td className="num">{numero(p.areaHa ?? p.areaHectares ?? 0)} ha{p.areaMedidaHa != null && <><br /><small className="secundario">medida {numero(p.areaMedidaHa)} ha</small></>}</td><td>{p.referencia ? <>{p.referencia.nome} {p.referencia.estacao && <MarcaEstacao virtual={p.referencia.virtual} />}</> : marcada ? '—' : 'Por marcar no mapa'}</td><td><div className="linha"><Link to={`/agricultor/fazendas/parcela/${p.id}`}>{marcada ? 'Editar' : 'Marcar no mapa'}</Link><Link to={`/agricultor/localizacao?parcela=${p.id}`}>Ver zona</Link></div></td></tr>
                })}
              </tbody></table></div>}
            </article>
          })}</div>}
        </Conteudo>
      </Bloco>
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
