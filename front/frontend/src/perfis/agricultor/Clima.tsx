import { useState } from 'react'
import { Carregando, Erro } from '../../componentes/Estados'
import { GraficoAcumulado } from '../../componentes/GraficoAcumulado'
import { BadgeFase } from '../../componentes/EstadoBadge'
import { AvisoRiscoBase, Equivalencia, MensagemSimples } from '../../componentes/Texto'
import { data, dataHora, numero } from '../../dominio/formato'
import { useAgricultor } from './contexto'
import { faseEmFoco, fonteLegivel, PluviometroFase, SemApolice, useExplicacao } from './comum'

/** Quanto choveu: pluviómetro + gráfico acumulado com tabela, fonte, estação, distância, actualização. */
export function Clima() {
  const { pedido, apoliceActual: a, fazendaDe } = useAgricultor()
  const activa = a && (a.estado === 'Activa' || a.estado === 'Encerrada')
  const exp = useExplicacao(activa ? a!.id : null)
  const [escolhida, setEscolhida] = useState<string | null>(null)
  if (pedido.erro && !pedido.dados) return <Erro mensagem={pedido.erro} onRepetir={pedido.recarregar} />
  if (!pedido.dados) return <Carregando />
  if (!activa) return <div className="pilha-g"><h1>Quanto choveu</h1><SemApolice texto="A chuva é acompanhada quando tiver um seguro activo." /></div>
  if (exp.erro && !exp.dados) return <Erro mensagem={exp.erro} onRepetir={exp.recarregar} />
  if (!exp.dados) return <Carregando texto="A ler a chuva da estação…" />
  const { fases, estacao, fontes } = exp.dados
  const foco = fases.find((f) => f.faseId === escolhida) ?? faseEmFoco(fases)
  const todas = fases.flatMap((f) => f.leituras)
  const ultima = todas.length ? todas.reduce((m, l) => (l.data > m.data ? l : m)) : null
  const fazenda = fazendaDe(a!.parcelaId)
  const distancia = estacao && fazenda?.localizacao.latitude != null ? km(fazenda.localizacao.latitude, fazenda.localizacao.longitude!, estacao.latitude, estacao.longitude) : null

  return (
    <div className="pilha-g">
      <header className="pilha">
        <h1>Quanto choveu</h1>
        <dl className="meta">
          <div><dt>Estação</dt><dd>{estacao?.nome ?? '—'} · {estacao?.provinciaNome}</dd></div>
          <div><dt>Distância à sua lavra</dt><dd>{distancia != null ? `cerca de ${numero(distancia)} km` : 'sem coordenadas da lavra'}</dd></div>
          <div><dt>Fonte</dt><dd>{ultima ? fonteLegivel(ultima.fonte) : 'INAMET'}</dd></div>
          <div><dt>Última leitura</dt><dd>{ultima ? `dia ${data(ultima.data)}` : 'ainda não chegou'}{exp.dados.linhaTempo.length ? ` · recebida ${dataHora(exp.dados.linhaTempo.filter((x) => x.tipo === 'Chuva').at(-1)?.quando)}` : ''}</dd></div>
        </dl>
        <Equivalencia />
      </header>

      <div role="tablist" aria-label="Fases" className="separadores">
        {fases.map((f) => <button key={f.faseId} role="tab" aria-selected={f.faseId === foco.faseId} onClick={() => setEscolhida(f.faseId)}>{f.nome} <BadgeFase estado={f.estado} /></button>)}
      </div>
      <section role="tabpanel" aria-label={foco.nome} className="pilha-g">
        <div className="bloco"><PluviometroFase fase={foco} capital={a!.capital} /></div>
        <MensagemSimples tom={foco.estado === 'SuspensaDadosInsuficientes' ? 'laterite' : foco.estado === 'EmObservacao' ? 'milho' : 'chuva'}><p>{foco.mensagemSimples}</p></MensagemSimples>
        {foco.estado === 'EmObservacao' && <p className="secundario">Em observação: o valor só é decidido quando a fase fechar. Uma previsão de chuva não é indemnização.</p>}
        <div className="bloco"><GraficoAcumulado fase={foco} /></div>
      </section>
      <section className="bloco"><h2>Fontes</h2><ul className="lista-simples">{fontes.map((f) => <li key={f.fonte}><strong>{f.fonte}</strong> · {f.papel}: {f.descricao}</li>)}</ul></section>
      <AvisoRiscoBase texto={`A chuva é medida na estação ${estacao?.nome ?? ''}, não na sua lavra. Pode ter chovido mais ou menos na sua terra.`} />
    </div>
  )
}

function km(a: number, b: number, c: number, d: number) {
  const r = (x: number) => (x * Math.PI) / 180
  const h = Math.sin(r(c - a) / 2) ** 2 + Math.cos(r(a)) * Math.cos(r(c)) * Math.sin(r(d - b) / 2) ** 2
  return Math.round(6371 * 2 * Math.atan2(Math.sqrt(h), Math.sqrt(1 - h)))
}
