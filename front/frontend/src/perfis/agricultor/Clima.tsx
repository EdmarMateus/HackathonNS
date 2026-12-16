import { useId, useState } from 'react'
import { Carregando, Erro } from '../../componentes/Estados'
import { BadgeFase } from '../../componentes/EstadoBadge'
import { Icone } from '../../componentes/Icone'
import { AvisoRiscoBase, Equivalencia, MensagemSimples } from '../../componentes/Texto'
import { data, dataHora, mm, numero } from '../../dominio/formato'
import { useAgricultor } from './contexto'
import { faseEmFoco, fonteLegivel, SemApolice, useExplicacao } from './comum'

/** Dados observados da estação, apresentados no formato do painel de clima. */
export function Clima() {
  const { pedido, apoliceActual: a, fazendaDe } = useAgricultor()
  const activa = a && (a.estado === 'Activa' || a.estado === 'Encerrada')
  const exp = useExplicacao(activa ? a.id : null)
  const [escolhida, setEscolhida] = useState<string | null>(null)
  if (pedido.erro && !pedido.dados) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!pedido.dados) return <Carregando />
  if (!activa) return <div className="pilha-g"><h1>Quanto choveu</h1><SemApolice texto="A chuva é acompanhada quando tiver um seguro activo." /></div>
  if (exp.erro && !exp.dados) return <Erro mensagem={exp.erro} onRepetir={exp.recarregar} />
  if (!exp.dados) return <Carregando texto="A ler a chuva da estação…" />

  const { fases, estacao, fontes, linhaTempo } = exp.dados
  const foco = fases.find((f) => f.faseId === escolhida) ?? faseEmFoco(fases)
  if (!foco) return <div className="pilha-g"><h1>Quanto choveu</h1><p className="secundario">Ainda não há fases de cobertura para apresentar.</p></div>
  const leituras = [...foco.leituras].sort((x, y) => x.data.localeCompare(y.data))
  const ultima = leituras.at(-1) ?? null
  const actualizado = linhaTempo.filter((x) => x.tipo === 'Chuva').at(-1)?.quando
  const fazenda = fazendaDe(a.parcelaId)
  const distancia = estacao && fazenda?.localizacao.latitude != null ? km(fazenda.localizacao.latitude, fazenda.localizacao.longitude!, estacao.latitude, estacao.longitude) : null
  const fontesResumo = fontes.length ? fontes : []

  return (
    <div className="pilha-g clima-pagina">
      <div className="clima-indicadores" aria-label="Resumo da chuva">
        <article className="bloco clima-indicador"><span className="clima-icone clima-icone-chuva"><Icone nome="chuva" /></span><span className="secundario">Chuva acumulada</span><strong>{mm(foco.acumuladoMm)}</strong><span className="clima-selo observado">Observado</span></article>
        <article className="bloco clima-indicador"><span className="clima-icone clima-icone-limite"><Icone nome="aviso" /></span><span className="secundario">Limite da apólice</span><strong>{mm(foco.gatilhoMm)}</strong><small>Gatilho desta fase</small></article>
        <article className="bloco clima-indicador"><span className="clima-icone clima-icone-dados"><Icone nome="certo" /></span><span className="secundario">Dias com dados</span><strong>{foco.diasComDados} / {foco.diasJanela}</strong><span className={`clima-selo ${foco.diasComDados >= foco.diasJanela ? 'actualizado' : 'incompleto'}`}>{foco.diasComDados >= foco.diasJanela ? 'Actualizado' : 'Dados parciais'}</span></article>
      </div>

      <div className="clima-grelha">
        <section className="bloco clima-grafico-card" aria-labelledby="t-clima-grafico">
          <header className="clima-card-titulo"><div><p className="pagina-kicker">PRECIPITAÇÃO · {foco.nome}</p><h2 id="t-clima-grafico">Chuva acumulada · {leituras.length ? `${data(leituras[0].data)} — ${data(ultima!.data)}` : `${data(foco.dataInicio)} — ${data(foco.dataFim)}`}</h2></div>
            {fases.length > 1 ? <label className="clima-fase-select"><span className="sr-only">Fase da cobertura</span><select value={foco.faseId} onChange={(e) => setEscolhida(e.target.value)}>{fases.map((f) => <option key={f.faseId} value={f.faseId}>{f.nome}</option>)}</select></label> : <span className="clima-periodo">{foco.diasJanela} dias</span>}
          </header>
          <GraficoChuva leituras={leituras} limite={foco.gatilhoMm} fase={foco.nome} />
          <div className="clima-legenda"><span><i className="legenda-observado" /> Dados observados</span><span><i className="legenda-limite" /> Limite da apólice</span></div>
          {ultima && <p className="clima-fonte-compacta">Última leitura: {data(ultima.data)} · {fonteLegivel(ultima.fonte)}</p>}
        </section>

        <aside className="bloco clima-info" aria-labelledby="t-clima-info">
          <p className="pagina-kicker">FONTE E ACTUALIZAÇÃO</p><h2 id="t-clima-info">O que estes dados significam</h2>
          <dl className="clima-info-lista">
            <div><dt><Icone nome="chuva" /> Fonte</dt><dd><strong>{fontesResumo.length ? fonteLegivel(fontesResumo[0].fonte) : estacao?.nome ?? 'INAMET'}</strong><small>{fontesResumo[0]?.descricao ?? `${estacao?.nome ?? 'Estação'} · ${estacao?.provinciaNome ?? ''}`}</small></dd></div>
            <div><dt><Icone nome="relogio" /> Última actualização</dt><dd><strong>{actualizado ? dataHora(actualizado) : ultima ? data(ultima.data) : 'Sem leitura recente'}</strong><small>{estacao?.nome ?? 'Estação de referência'}{distancia != null ? ` · cerca de ${numero(distancia)} km da sua lavra` : ''}</small></dd></div>
            <div className="clima-atencao"><dt><Icone nome="info" /> Atenção</dt><dd>{foco.estadoNome}. {foco.mensagemSimples}</dd></div>
          </dl>
          {fases.length > 1 && <div className="clima-fases"><h3>Fases da apólice</h3>{fases.map((f) => <button key={f.faseId} type="button" className={f.faseId === foco.faseId ? 'seleccionada' : ''} onClick={() => setEscolhida(f.faseId)}><span>{f.nome}<small>{mm(f.acumuladoMm)} · {f.diasComDados}/{f.diasJanela} dias</small></span><BadgeFase estado={f.estado} /></button>)}</div>}
          <div className="clima-equivalencia"><Equivalencia /></div>
        </aside>
      </div>

      <MensagemSimples tom="milho" icone="aviso"><p><strong>Observado não é previsão.</strong> O cálculo do seguro usa a chuva medida pela estação indicada na apólice. A previsão ajuda apenas no planeamento.</p></MensagemSimples>
      <AvisoRiscoBase texto={`A chuva é medida na estação ${estacao?.nome ?? 'indicada na apólice'}, não na sua lavra. A quantidade de chuva na sua terra pode ser diferente.`} />
    </div>
  )
}

function GraficoChuva({ leituras, limite, fase }: { leituras: { data: string; milimetros: number; fonte: string }[]; limite: number; fase: string }) {
  const id = useId()
  const [tabela, setTabela] = useState(false)
  const maximo = Math.max(limite * 1.2, ...leituras.map((l) => l.milimetros), 10)
  const limitePos = Math.min(100, (limite / maximo) * 100)
  const resumo = `Chuva diária na fase ${fase}: ${leituras.length} leituras, ${numero(leituras.reduce((s, l) => s + l.milimetros, 0))} milímetros acumulados. Limite da apólice: ${mm(limite)}.`
  return (
    <figure className="clima-grafico">
      <div className="clima-grafico-area" role="img" aria-label={resumo}>
        <div className="clima-linha-guia guia-um" /><div className="clima-linha-guia guia-dois" />
        <div className="clima-limite-linha" style={{ bottom: `${limitePos}%` }}><span>Limite {numero(limite)} mm</span></div>
        {leituras.length ? leituras.map((l, i) => <div key={`${l.data}-${i}`} className={`clima-barra${i === leituras.length - 1 ? ' mais-recente' : ''}`} style={{ height: `${Math.max(l.milimetros > 0 ? 3 : 0, (l.milimetros / maximo) * 100)}%` }} title={`${data(l.data)}: ${mm(l.milimetros)}`} />) : <p className="secundario clima-sem-leituras">Ainda não há leituras observadas nesta fase.</p>}
      </div>
      <div className="clima-eixo-dias" aria-hidden="true">{leituras.map((l, i) => <span key={`${l.data}-label-${i}`}>{leituras.length <= 12 || i % Math.ceil(leituras.length / 12) === 0 ? i + 1 : ''}</span>)}</div>
      <button className="botao-texto clima-tabela-toggle" aria-expanded={tabela} aria-controls={`${id}-tabela`} onClick={() => setTabela((v) => !v)}>{tabela ? 'Ocultar leituras' : 'Ver leituras em tabela'}</button>
      {tabela && <div id={`${id}-tabela`} className="tabela-rolar" role="region" aria-label={`Leituras de chuva: ${fase}`} tabIndex={0}><table className="tabela"><thead><tr><th scope="col">Dia</th><th scope="col">Data</th><th scope="col" className="num">Chuva observada</th><th scope="col">Fonte</th></tr></thead><tbody>{leituras.map((l, i) => <tr key={`${l.data}-${i}`}><td>{i + 1}</td><td>{data(l.data)}</td><td className="num">{mm(l.milimetros)}</td><td>{fonteLegivel(l.fonte)}</td></tr>)}</tbody></table></div>}
    </figure>
  )
}

function km(a: number, b: number, c: number, d: number) {
  const r = (x: number) => (x * Math.PI) / 180
  const h = Math.sin(r(c - a) / 2) ** 2 + Math.cos(r(a)) * Math.cos(r(c)) * Math.sin(r(d - b) / 2) ** 2
  return Math.round(6371 * 2 * Math.atan2(Math.sqrt(h), Math.sqrt(1 - h)))
}
