/** I08 Sincronização: o que está na fila deste aparelho e o que o servidor já recebeu. */
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { campo } from '../../api/servicos'
import { comCopia } from '../../campo/copiaLocal'
import { etapasDaMissao } from '../../campo/etapas'
import { filaCampo, ROTULO_OPERACAO, type ItemFila } from '../../campo/fila'
import { DialogoConfirmar } from '../../componentes/Dialogo'
import { Conteudo } from '../../componentes/Estados'
import { Icone } from '../../componentes/Icone'
import { dadosMudaram } from '../../estado/dados'
import { usePedido } from '../../hooks/usePedido'
import { Campos, dataHora, numero, plural } from '../kit'
import { CabecaMissao, operacoesValidas, Progresso, rotaMissao, Selo, ultimaMissao, useFila, useOnline } from './comum'

const tamanho = (b: number) => (b >= 1024 * 1024 ? `${numero(Math.round(b / 104857.6) / 10)} MB` : `${numero(Math.ceil(b / 1024))} KB`)

export function Sincronizacao() {
  const navegar = useNavigate()
  const fila = useFila()
  const online = useOnline()
  const id = ultimaMissao()
  const missao = usePedido(id ? (s) => comCopia(`missao-${id}`, () => campo.missao(id, { signal: s })) : null, [id])
  const missoes = usePedido((s) => comCopia('missoes', () => campo.missoes({ signal: s })), [])
  const estado = usePedido((s) => comCopia('sincronizacao', () => campo.sincronizacao({ signal: s })), [])
  const [msg, setMsg] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const [descartar, setDescartar] = useState<ItemFila | null>(null)
  const referencia = (missaoId: string) => missoes.dados?.find((m) => m.id === missaoId)?.referencia ?? (missaoId === id ? missao.dados?.referencia : '') ?? ''

  async function sincronizar() {
    setMsg(''); setOcupado(true)
    try {
      const r = await filaCampo.reenviarPendentes()
      setMsg(r.falharam ? `${plural(r.enviadas, 'envio feito', 'envios feitos')}, ${numero(r.falharam)} por fazer.` : r.enviadas ? `${plural(r.enviadas, 'envio feito', 'envios feitos')}.` : 'Dados actualizados.')
      dadosMudaram()
    } finally { setOcupado(false) }
  }

  return <div className="inspector-missao">
    <section className="bloco inspector-cartao">
      <CabecaMissao titulo="Sincronização" missao={missao.dados} porEnviar={fila.length} />
      {!online && <p className="inspector-nota"><Icone nome="aviso" /><span><strong>Sem ligação</strong><small>Os envios ficam neste aparelho e seguem sozinhos quando a rede voltar.</small></span></p>}
      {msg && <p role="status" className="estado">{msg}</p>}
      <ul className="inspector-linhas">
        {fila.map((i) => <li key={i.id}>
          <span className={`inspector-quadro ${i.estado === 'rejeitada' ? 'erro' : 'milho'}`}><Icone nome={i.estado === 'rejeitada' ? 'aviso' : 'nuvem'} /></span>
          <div><strong>{ROTULO_OPERACAO[i.tipo]} {referencia(i.missaoId)}</strong>
            <small>{[i.tipo === 'evidencia' && tamanho(i.ficheiro.size), dataHora(i.criadaEm), i.tentativas > 0 && plural(i.tentativas, 'tentativa', 'tentativas')].filter(Boolean).join(' · ')}</small>
            {i.erro && <small className="erro-texto">{i.erro}</small>}
            {i.estado !== 'a-enviar' && <span className="inspector-linha-accoes">
              {i.estado === 'rejeitada' && <button type="button" className="botao-texto" onClick={() => void filaCampo.repor(i.id)}>Tentar de novo</button>}
              <button type="button" className="botao-texto" onClick={() => setDescartar(i)}>Descartar</button>
            </span>}
          </div>
          <Selo tom={i.estado === 'rejeitada' ? 'laterite' : 'milho'}>{i.estado === 'rejeitada' ? 'Recusada' : i.estado === 'a-enviar' ? 'A enviar' : 'Por enviar'}</Selo>
        </li>)}
        {(estado.dados?.recentes ?? []).map((r) => <li key={`${r.missaoId}-${r.versao}`}>
          <span className="inspector-quadro folha"><Icone nome="certo" /></span>
          <div><strong>Missão {r.referencia}</strong><small>Recebido em {dataHora(r.enviadoEm)} · Versão {r.versao}</small></div>
          <Selo tom="folha">Concluído</Selo>
        </li>)}
        {fila.length === 0 && estado.dados && !estado.dados.recentes?.length && <li><span className="inspector-quadro folha"><Icone nome="certo" /></span><div><strong>Nada por enviar</strong><small>Os relatórios que enviar aparecem aqui.</small></div></li>}
      </ul>
      <Conteudo pedido={estado}>{(x) => <details className="inspector-servidor"><summary>Estado no servidor</summary><Campos itens={[
        ['Hora do servidor', dataHora(x.agoraServidor)], ['Missões activas', numero(x.missoesActivas ?? 0)], ['Rascunhos por enviar', numero(x.rascunhosPorEnviar ?? 0)],
        ['Operações confirmadas', `${numero(x.operacoesConcluidas ?? 0)} de ${numero(x.operacoesRegistadas ?? 0)}`], ['Última operação', dataHora(x.ultimaOperacao)],
        ['Reenvio sem duplicar durante', plural(x.idempotenciaDias ?? 0, 'dia', 'dias')]]} /></details>}</Conteudo>
      <footer className="inspector-rodape">
        <button type="button" className="botao botao-sec" onClick={() => navegar(id ? rotaMissao(id, 'continuar') : '/inspector/missoes')}><Icone nome="voltar" /> Voltar</button>
        <button type="button" className="botao" disabled={!online || ocupado} onClick={() => void sincronizar()}>{ocupado ? 'A sincronizar…' : 'Sincronizar agora'} <Icone nome="actualizar" /></button>
      </footer>
    </section>
    {missao.dados && <Progresso missaoId={missao.dados.id!} etapas={etapasDaMissao(missao.dados, operacoesValidas(fila, missao.dados.id))} />}
    <DialogoConfirmar aberto={!!descartar} titulo="Descartar este envio?" confirmar="Descartar" perigo onCancelar={() => setDescartar(null)} onConfirmar={() => { if (descartar) void filaCampo.descartar(descartar.id); setDescartar(null) }}>
      <p>O que registou não chega à NOSSA e não pode ser recuperado.</p>
    </DialogoConfirmar>
  </div>
}
