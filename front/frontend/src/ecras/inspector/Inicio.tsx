/** I01 O meu trabalho: saudação, números e próximas tarefas do Inspector. */
import { useState } from 'react'
import { Link } from 'react-router'
import { campo } from '../../api/servicos'
import type { InspectorInicioResponse } from '../../api/openapi-tipos'
import { comCopia } from '../../campo/copiaLocal'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { useSessao } from '../../estado/sessao'
import { usePedido } from '../../hooks/usePedido'
import { Bloco, data, dataHora, Etiqueta, numero, plural } from '../kit'
import { DiaMes, rotaMissao, Selo, useFila, useOnline } from './comum'

const luanda = (o: Intl.DateTimeFormatOptions, d: Date) => new Intl.DateTimeFormat('pt-PT', { ...o, timeZone: 'Africa/Luanda' }).format(d)
const hora = (iso: string) => luanda({ hour: '2-digit', minute: '2-digit' }, new Date(iso))

function saudacao(nome: string) {
  const h = Number(luanda({ hour: 'numeric', hour12: false }, new Date()))
  const primeiro = nome.replace(/\[[^\]]*\]/g, '').trim().split(/\s+/)[0]
  return `${h < 12 ? 'Bom dia' : h < 19 ? 'Boa tarde' : 'Boa noite'}${primeiro ? `, ${primeiro}` : ''}`
}

type Linha = { id: string; chave: string; passo: string; titulo: string; nota: string; dia?: string | null; tom: 'folha' | 'milho' | 'chuva' | 'laterite'; estado: string }

/** Tarefas do servidor mais as visitas à espera do agricultor (que não são tarefa do inspector, mas estão na agenda). */
function agenda(x: InspectorInicioResponse): Linha[] {
  const hoje = luanda({ year: 'numeric', month: '2-digit', day: '2-digit' }, new Date()).split('/').reverse().join('-')
  const linhas: Linha[] = (x.proximasTarefas ?? []).map((t) => {
    const m = x.atribuidas?.find((a) => a.id === t.missaoId)
    const base = { id: t.missaoId!, chave: `${t.missaoId}-tarefa` }
    if (!m) return { ...base, passo: 'complementos', titulo: `Complementar relatório ${t.referencia ?? ''}`, nota: [t.fazendaNome, t.prazo && `Prazo: ${data(t.prazo)}`].filter(Boolean).join(' · '), dia: t.prazo, tom: 'chuva', estado: 'Complemento' }
    const atraso = !!t.prazo && t.prazo < hoje
    const visita = m.dataProposta
    return { ...base, passo: passoDaTarefa(t.tarefa ?? ''), titulo: visita ? `Visita · ${m.fazendaNome ?? ''}` : t.tarefa ?? '', dia: visita ?? t.prazo,
      nota: [visita ? t.tarefa : m.fazendaNome, m.provincia, visita ? hora(visita) : t.prazo && `Prazo: ${data(t.prazo)}`].filter(Boolean).join(' · '),
      tom: atraso ? 'laterite' : m.estadoVisita === 'Confirmada' ? 'folha' : 'milho', estado: atraso ? 'Em atraso' : m.estadoVisita === 'Confirmada' ? 'Confirmada' : 'Por tratar' }
  })
  for (const m of x.atribuidas ?? []) if (m.estadoVisita === 'Proposta' && !linhas.some((l) => l.id === m.id))
    linhas.push({ id: m.id!, chave: `${m.id}-visita`, passo: 'detalhe', titulo: `Visita · ${m.fazendaNome ?? ''}`, nota: [m.provincia, m.dataProposta && hora(m.dataProposta)].filter(Boolean).join(' · '), dia: m.dataProposta, tom: 'milho', estado: 'Por confirmar' })
  return linhas.sort((a, b) => (a.dia ?? '9').localeCompare(b.dia ?? '9'))
}

function passoDaTarefa(t: string) {
  return /Preparar/.test(t) ? 'preparacao' : /check-in/.test(t) ? 'visita' : /relatório/.test(t) ? 'relatorio' : 'detalhe'
}

export function Inicio() {
  const s = useSessao()
  const online = useOnline()
  const fila = useFila()
  const d = usePedido((sig) => comCopia('inicio', () => campo.inicio({ signal: sig })), [])
  const sinc = usePedido((sig) => comCopia('sincronizacao', () => campo.sincronizacao({ signal: sig })), [])
  const [tudo, setTudo] = useState(false)
  return <Conteudo pedido={d}>{(x) => {
    const linhas = agenda(x)
    const atrasadas = linhas.filter((l) => l.estado === 'Em atraso').length
    const porTratar = x.proximasTarefas?.length ?? 0
    const agora = new Date()
    return <div className="inspector-inicio">
      <section className="inspector-hero">
        <div>
          <p className="inspector-kicker">{saudacao(s.nome)}</p>
          <h2>{atrasadas ? `Tem ${plural(atrasadas, 'tarefa em atraso', 'tarefas em atraso')}.` : porTratar ? `Tem ${plural(porTratar, 'tarefa por tratar', 'tarefas por tratar')}.` : 'O seu trabalho está em dia.'}</h2>
          <p><Icone nome="ligacao" tamanho={16} /> {online ? 'Ligação disponível' : 'Sem ligação: o que registar fica guardado'}{sinc.dados?.ultimaOperacao && ` · Última sincronização: ${dataHora(sinc.dados.ultimaOperacao)}`}</p>
        </div>
        <span className="inspector-hero-data"><strong>{luanda({ day: '2-digit' }, agora)}</strong><small>{luanda({ month: 'short' }, agora).replace('.', '')}</small></span>
      </section>
      <Bloco className="inspector-numero"><span>Missões atribuídas</span><strong>{numero(x.missoesAtribuidas ?? 0)}</strong><small>{plural(x.prioritarias?.length ?? 0, 'prioritária', 'prioritárias')}</small></Bloco>
      <Bloco className="inspector-numero"><span>Visitas agendadas</span><strong>{numero(x.visitasAgendadas ?? 0)}</strong><small>{x.proximaVisita?.dataProposta ? `Próxima: ${dataHora(x.proximaVisita.dataProposta)}` : 'Sem visitas confirmadas'}</small></Bloco>
      <Bloco className="inspector-numero"><span>Rascunhos de relatório</span><strong>{numero(x.rascunhosPorEnviar ?? 0)}</strong>
        {fila.length > 0 ? <Link to="/inspector/sincronizacao"><Selo tom="milho">{plural(fila.length, 'envio por fazer', 'envios por fazer')}</Selo></Link> : (x.rascunhosPorEnviar ?? 0) > 0 ? <Selo tom="milho">Por enviar</Selo> : <small>Nada por enviar</small>}
      </Bloco>
      <section className="bloco inspector-agenda-bloco">
        <div className="inspector-agenda-cabeca"><h2>{tudo ? 'Todas as missões' : 'Próximas tarefas'}</h2>{(x.atribuidas?.length ?? 0) > 0 && <button type="button" className="botao-texto" onClick={() => setTudo(!tudo)}>{tudo ? 'Ver tarefas' : 'Ver agenda'}</button>}</div>
        {tudo
          ? <ul className="inspector-agenda-lista">{x.atribuidas!.map((m) => <li key={m.id}><Link to={rotaMissao(m.id!)}><DiaMes iso={m.dataProposta ?? m.dataLimite} tom={m.prioritaria ? 'milho' : 'folha'} /><span><strong>{m.referencia} · {m.fazendaNome}</strong><small>{[m.parcelaNome, m.provincia, `Prazo: ${data(m.dataLimite)}`].filter(Boolean).join(' · ')}</small></span><Etiqueta estado={m.estado} nome={m.estado === 'EmCurso' ? 'Em curso' : 'Atribuída'} /></Link></li>)}</ul>
          : linhas.length
            ? <ul className="inspector-agenda-lista">{linhas.slice(0, 6).map((l) => <li key={l.chave}><Link to={rotaMissao(l.id, l.passo)}><DiaMes iso={l.dia} tom={l.tom === 'milho' || l.tom === 'laterite' ? 'milho' : 'folha'} /><span><strong>{l.titulo}</strong><small>{l.nota}</small></span><Selo tom={l.tom}>{l.estado}</Selo></Link></li>)}</ul>
            : <Vazio titulo="Sem tarefas por tratar">Quando a NOSSA lhe atribuir uma missão, aparece aqui e nas notificações.</Vazio>}
      </section>
    </div>
  }}</Conteudo>
}
