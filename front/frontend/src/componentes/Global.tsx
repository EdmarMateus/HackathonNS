import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { acordarServidor, api, ApiErro, BASE_URL } from '../api'
import type { CenarioDemo, Estacao, Opcao, VarianteRecusa } from '../api/tipos'
import { diasEnviadosMock } from '../api/mock'
import { dadosMudaram, mostrarToast, useToasts } from '../estado/dados'
import { definirContingencia, useModo } from '../estado/modo'
import { useServidor } from '../estado/servidor'
import { actualizarSessao, NOME_OMISSAO, NOMES_PERFIL, terminarSessao, useSessao, type Perfil } from '../estado/sessao'
import { dataHora, hoje } from '../dominio/formato'
import { Icone } from './Icone'

/** Faixas permanentes: modo contingência e servidor a acordar. */
export function Faixas() {
  const { contingencia } = useModo()
  const s = useServidor()
  return (
    <>
      {contingencia && <div className="faixa faixa-mock" role="status"><Icone nome="servidor" tamanho={18} /> Dados de exemplo, sem ligação ao servidor (modo contingência).</div>}
      <div aria-live="polite">
        {!contingencia && (s.lentos > 0 || s.aRepetir > 0) && <div className="faixa faixa-acordar"><span className="roda" aria-hidden="true" /> A acordar o servidor, pode demorar até 1 minuto. Os seus dados não se perdem.</div>}
      </div>
    </>
  )
}

export function FaixaPagamentoSimulado() {
  return <div className="faixa faixa-pagamento" role="note"><Icone nome="moeda" tamanho={18} /> PAGAMENTO SIMULADO · nenhum dinheiro real é movimentado nesta demonstração</div>
}

export function Toasts() {
  const lista = useToasts()
  return (
    <div className="toasts" aria-live="polite" aria-atomic="false">
      {lista.map((t) => <div key={t.id} className={`toast tom-${t.tom ?? 'chuva'}`}><strong>{t.titulo}</strong>{t.texto && <p>{t.texto}</p>}</div>)}
    </div>
  )
}

/** Selector de perfil, claramente rotulado como só de demonstração. */
export function SeletorPerfil() {
  const sessao = useSessao()
  const navegar = useNavigate()
  const mudar = (p: Perfil) => {
    actualizarSessao({ perfil: p, nome: p === 'agricultor' ? sessao.nome : NOME_OMISSAO[p] })
    navegar(p === 'agricultor' ? (sessao.agricultorId ? '/agricultor' : '/') : `/${p}`)
  }
  return (
    <label className="seletor-perfil">
      <span>Perfil <em>(só na demonstração)</em></span>
      <select value={sessao.perfil ?? ''} onChange={(e) => mudar(e.target.value as Perfil)}>
        {!sessao.perfil && <option value="">Escolher…</option>}
        {(Object.keys(NOMES_PERFIL) as Perfil[]).map((p) => <option key={p} value={p}>{NOMES_PERFIL[p]}</option>)}
      </select>
    </label>
  )
}

export function BotaoSair() {
  const navegar = useNavigate()
  return <button className="botao-texto botao-sair" onClick={() => { terminarSessao(); navegar('/') }}><Icone nome="sair" tamanho={18} /> Terminar sessão</button>
}

/** Consola de demonstração: acessível em qualquer perfil (botão discreto e Ctrl+Shift+D). */
export function ConsolaDemo() {
  const ref = useRef<HTMLDialogElement>(null)
  const botao = useRef<HTMLButtonElement>(null)
  const sessao = useSessao()
  const { contingencia } = useModo()
  const servidor = useServidor()
  const navegar = useNavigate()
  const [ocupado, setOcupado] = useState('')
  const [registo, setRegisto] = useState<{ ok: boolean; texto: string }[]>([])
  const [estacoes, setEstacoes] = useState<Estacao[]>([])
  const [provincias, setProvincias] = useState<Opcao[]>([])
  const [chuva, setChuva] = useState({ estacaoId: '', data: hoje(), milimetros: '12' })
  const [alerta, setAlerta] = useState({ provincia: 'Huila', descricao: 'Risco elevado de seca nas próximas duas semanas.', data: hoje() })
  const [variante, setVariante] = useState<VarianteRecusa>('CulturaSemProduto')

  useEffect(() => {
    const atalho = (e: KeyboardEvent) => {
      if (!(e.ctrlKey && e.shiftKey && e.key.toLowerCase() === 'd')) return
      // Há uma consola no menu lateral e outra no telemóvel: abre só a visível, e só uma vez.
      if (!botao.current?.offsetParent || document.querySelector('dialog.consola[open]')) return
      e.preventDefault(); abrir()
    }
    window.addEventListener('keydown', atalho)
    return () => window.removeEventListener('keydown', atalho)
  })

  function abrir() {
    ref.current?.showModal()
    api.estacoes().then((l) => { setEstacoes(l); setChuva((c) => ({ ...c, estacaoId: c.estacaoId || l[0]?.id || '' })) }).catch(() => {})
    api.provincias().then(setProvincias).catch(() => {})
  }

  async function correr(nome: string, f: () => Promise<string>) {
    setOcupado(nome)
    try {
      const texto = await f()
      setRegisto((r) => [{ ok: true, texto }, ...r].slice(0, 6))
      dadosMudaram()
    } catch (e) {
      setRegisto((r) => [{ ok: false, texto: e instanceof ApiErro ? e.message : 'Não foi possível concluir. Nada foi alterado.' }, ...r].slice(0, 6))
    } finally {
      setOcupado('')
    }
  }

  const carregar = (c: CenarioDemo) => correr(`cenario-${c}`, async () => {
    const r = await api.criarCenario(c, c === 'B2' ? variante : undefined)
    const ag = await api.agricultor(r.agricultorId)
    actualizarSessao({ perfil: 'agricultor', agricultorId: ag.id, nome: ag.nome, cenario: c === 'B2' ? null : c })
    ref.current?.close()
    navegar('/agricultor')
    mostrarToast({ titulo: `Cenário ${r.cenario} carregado`, texto: r.descricao })
    return `Cenário ${r.cenario}: ${r.descricao}`
  })

  const pode = !ocupado
  const cenarioAvancar = sessao.cenario
  const enviados = contingencia && cenarioAvancar ? diasEnviadosMock(cenarioAvancar) : null

  return (
    <>
      <button ref={botao} className="botao-consola" onClick={abrir} aria-keyshortcuts="Control+Shift+D" title="Consola de demonstração (Ctrl+Shift+D)">
        <Icone nome="consola" tamanho={18} /> <span>Consola demo</span>
      </button>
      <dialog ref={ref} className="consola" aria-labelledby="titulo-consola">
        <div className="consola-cabeca">
          <h2 id="titulo-consola">Consola de demonstração</h2>
          <button className="botao-texto" onClick={() => ref.current?.close()}><Icone nome="cruz" /> Fechar</button>
        </div>
        <p className="secundario pequeno">Só para a apresentação. Os dados criados aqui são de demonstração ([DEMO]).</p>

        <section aria-labelledby="c-cen">
          <h3 id="c-cen">Cenários</h3>
          <div className="grade-botoes">
            <button className="botao" disabled={!pode} onClick={() => carregar('A')}>Carregar A · com indemnização</button>
            <button className="botao" disabled={!pode} onClick={() => carregar('B')}>Carregar B · sem indemnização</button>
            <div className="linha">
              <button className="botao botao-sec" disabled={!pode} onClick={() => carregar('B2')}>Carregar B2 · recusado</button>
              <select aria-label="Motivo da recusa no B2" value={variante} onChange={(e) => setVariante(e.target.value as VarianteRecusa)}>
                <option value="CulturaSemProduto">cultura sem seguro</option>
                <option value="ForaDoPrazo">fora do prazo</option>
              </select>
            </div>
            <button className="botao botao-sec" disabled={!pode || !api.disponivel('cenarioC')} onClick={() => carregar('C')} title={api.disponivel('cenarioC') ? undefined : 'Só no modo contingência'}>Carregar C · dados em falta</button>
            <button className="botao botao-sec" disabled={!pode || !api.disponivel('carteira')} onClick={() => correr('carteira', async () => `Carteira fictícia: ${(await api.carteiraFicticia()).apolicesCriadas} apólices criadas.`)} title={api.disponivel('carteira') ? undefined : 'Só no modo contingência'}>Carteira fictícia</button>
          </div>
          {(!api.disponivel('cenarioC')) && <p className="pequeno secundario">O cenário C e a carteira fictícia só existem no modo contingência (o servidor ainda não os tem).</p>}
        </section>

        <section aria-labelledby="c-chuva">
          <h3 id="c-chuva">Chuva e alertas</h3>
          <button className="botao" disabled={!pode || !cenarioAvancar} onClick={() => correr('avancar', async () => { const r = await api.avancarCenario(cenarioAvancar!); return `${r.mensagem} (${r.leiturasEnviadas.length} leituras INAMET)` })}>
            <Icone nome="chuva" /> Avançar 10 dias de chuva (INAMET){cenarioAvancar ? ` · cenário ${cenarioAvancar}` : ''}
          </button>
          {!cenarioAvancar && <p className="pequeno secundario">Carregue primeiro o cenário A, B ou C.</p>}
          {enviados !== null && <p className="pequeno secundario">Floração: {enviados} de 30 dias enviados.</p>}
          <form className="form-linha" onSubmit={(e) => { e.preventDefault(); void correr('chuva', async () => (await api.chuvaInamet({ estacaoId: chuva.estacaoId, data: chuva.data, milimetros: Number(chuva.milimetros.replace(',', '.')) })).explicacaoSimples) }}>
            <label>Estação<select value={chuva.estacaoId} onChange={(e) => setChuva({ ...chuva, estacaoId: e.target.value })}>{estacoes.map((s) => <option key={s.id} value={s.id}>{s.nome}</option>)}</select></label>
            <label>Data<input type="date" value={chuva.data} onChange={(e) => setChuva({ ...chuva, data: e.target.value })} /></label>
            <label>Chuva (mm)<input inputMode="decimal" value={chuva.milimetros} onChange={(e) => setChuva({ ...chuva, milimetros: e.target.value })} /></label>
            <button className="botao botao-sec" disabled={!pode || !chuva.estacaoId}>Enviar chuva</button>
          </form>
          <form className="form-linha" onSubmit={(e) => { e.preventDefault(); void correr('ggpen', async () => { const r = await api.alertaGgpen({ provincia: alerta.provincia as never, descricao: alerta.descricao, data: alerta.data }); return `GGPEN ${r.provinciaNome}: ${r.apolicesNotificadas} apólices avisadas. ${r.nota}` }) }}>
            <label>Província<select value={alerta.provincia} onChange={(e) => setAlerta({ ...alerta, provincia: e.target.value })}>{provincias.map((p) => <option key={p.codigo} value={p.codigo}>{p.nome}</option>)}</select></label>
            <label className="largo">Alerta<input value={alerta.descricao} onChange={(e) => setAlerta({ ...alerta, descricao: e.target.value })} /></label>
            <button className="botao botao-sec" disabled={!pode}>Enviar alerta GGPEN</button>
          </form>
        </section>

        <section aria-labelledby="c-srv">
          <h3 id="c-srv">Servidor e contingência</h3>
          <label className="interruptor">
            <input type="checkbox" role="switch" checked={contingencia} onChange={(e) => { definirContingencia(e.target.checked); dadosMudaram() }} />
            <span>Modo contingência (dados de exemplo, sem servidor)</span>
          </label>
          <p className="pequeno">Servidor: <code>{BASE_URL}</code> · {servidor.ultimoOk ? `respondeu às ${dataHora(new Date(servidor.ultimoOk).toISOString()).slice(11)}` : 'sem resposta ainda'}{servidor.ultimoErro ? ` · último erro: ${servidor.ultimoErro}` : ''}</p>
          <div className="linha">
            <button className="botao botao-sec" disabled={!pode || contingencia} onClick={() => correr('acordar', async () => { await acordarServidor(); return 'Servidor acordado e a responder.' })}>Acordar servidor</button>
            <button className="botao botao-perigo" disabled={!pode} onClick={() => { if (window.confirm('Apagar todos os dados [DEMO]? Esta acção não se pode desfazer.')) void correr('limpar', async () => `Demo limpa: ${(await api.limparDemo()).agricultoresRemovidos} agricultores removidos.`) }}>Limpar demo</button>
          </div>
        </section>

        <section aria-live="polite" aria-labelledby="c-reg">
          <h3 id="c-reg">Resultado</h3>
          {ocupado && <p><span className="roda" aria-hidden="true" /> A trabalhar…</p>}
          <ul className="consola-registo">{registo.map((r, i) => <li key={i} className={r.ok ? 'ok' : 'falhou'}><Icone nome={r.ok ? 'certo' : 'aviso'} tamanho={16} /> {r.texto}</li>)}</ul>
        </section>
      </dialog>
    </>
  )
}
