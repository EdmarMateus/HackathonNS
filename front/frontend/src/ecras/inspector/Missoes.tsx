/** Escolha da missão a avançar: em que etapa está cada uma e o que falta. */
import { useState } from 'react'
import { Link } from 'react-router'
import { campo } from '../../api/servicos'
import type { MissaoResponse } from '../../api/openapi-tipos'
import { comCopia } from '../../campo/copiaLocal'
import { aEsperaDeOutros, etapaActual, etapasDaMissao, missaoAberta, type Etapa } from '../../campo/etapas'
import { Conteudo, Vazio } from '../../componentes/Estados'
import { contemTexto } from '../../dominio/busca'
import { usePedido } from '../../hooks/usePedido'
import { data, plural } from '../kit'
import { DiaMes, operacoesValidas, rotaMissao, Selo, useFila } from './comum'

type Linha = { m: MissaoResponse; etapas: Etapa[] }
const hoje = () => new Intl.DateTimeFormat('en-CA', { timeZone: 'Africa/Luanda' }).format(new Date())

export function Missoes() {
  const fila = useFila()
  const d = usePedido((s) => comCopia('missoes', () => campo.missoes({ signal: s })), [])
  const [texto, setTexto] = useState('')
  return <Conteudo pedido={d}>{(lista) => {
    const linhas = lista.filter((m) => contemTexto(texto, [m.referencia, m.parcela?.nomeFazenda, m.parcela?.nomeParcela, m.parcela?.localizacao?.provinciaNome]))
      .map((m): Linha => ({ m, etapas: etapasDaMissao(m, operacoesValidas(fila, m.id)) }))
      .sort((a, b) => (a.m.dataLimite ?? '').localeCompare(b.m.dataLimite ?? ''))
    const abertas = linhas.filter((l) => missaoAberta(l.m))
    const grupos: [string, string, Linha[]][] = [
      ['Pode avançar agora', 'Escolha a missão em que vai trabalhar. Cada uma continua na etapa em que ficou.', abertas.filter((l) => !aEsperaDeOutros(l.etapas))],
      ['À espera de resposta', 'Avançam quando o agricultor confirmar a visita ou a NOSSA rever o relatório.', linhas.filter((l) => l.m.estado !== 'Cancelada' && aEsperaDeOutros(l.etapas))],
      ['Terminadas', 'Só para consulta.', linhas.filter((l) => l.m.estado === 'Cancelada' || l.etapas.every((e) => e.estado === 'concluida')).reverse()],
    ]
    return <div className="inspector-missoes">
      {lista.length > 1 && <label className="campo"><span>Pesquisar por missão, fazenda, parcela ou província</span><input type="search" value={texto} onChange={(e) => setTexto(e.target.value)} /></label>}
      {lista.length === 0 && <section className="bloco"><Vazio titulo="Sem missões atribuídas">Quando a NOSSA lhe atribuir uma missão, aparece aqui.</Vazio></section>}
      {lista.length > 0 && linhas.length === 0 && <section className="bloco"><Vazio titulo="Nenhuma missão encontrada">Tente outra palavra.</Vazio></section>}
      {grupos.map(([titulo, nota, itens]) => itens.length > 0 && <section key={titulo} className="bloco">
        <h2>{titulo} · {plural(itens.length, 'missão', 'missões')}</h2><p className="secundario pequeno">{nota}</p>
        <ul className="inspector-missoes-lista">{itens.map((l) => <Cartao key={l.m.id} {...l} />)}</ul>
      </section>)}
    </div>
  }}</Conteudo>
}

function Cartao({ m, etapas }: Linha) {
  const actual = etapaActual(etapas)
  const aberta = missaoAberta(m)
  const atraso = aberta && !!m.dataLimite && m.dataLimite < hoje()
  const terminada = etapas.every((e) => e.estado === 'concluida')
  const avanca = aberta && !aEsperaDeOutros(etapas)
  return <li className="inspector-missao-cartao">
    <div><DiaMes iso={m.dataProposta ?? m.dataLimite} tom={atraso ? 'milho' : 'folha'} />
      <div><strong>{m.referencia} · {m.parcela?.nomeFazenda}</strong><small>{[m.parcela?.nomeParcela, m.parcela?.localizacao?.provinciaNome, m.dataLimite && `Prazo: ${data(m.dataLimite)}`].filter(Boolean).join(' · ')}</small></div>
      {atraso && <Selo tom="laterite">Em atraso</Selo>}
    </div>
    <div className="inspector-missao-barra" aria-hidden="true">{etapas.map((e) => <i key={e.slug} className={e.estado} />)}</div>
    <p>{m.estado === 'Cancelada' ? 'Missão cancelada' : terminada ? 'Missão concluída' : <>Etapa {etapas.indexOf(actual) + 1} de {etapas.length}: <strong>{actual.nome}</strong> · {actual.rotulo}</>}</p>
    <Link className={`botao ${avanca ? '' : 'botao-sec'}`} to={rotaMissao(m.id!, 'continuar')} aria-label={`${avanca ? 'Continuar' : 'Ver'} a missão ${m.referencia ?? ''}`}>{avanca ? 'Continuar missão' : 'Ver missão'}</Link>
  </li>
}
