import { useState } from 'react'
import { useNavigate } from 'react-router'
import { api, ApiErro } from '../api'
import { Conteudo } from '../componentes/Estados'
import { ConsolaDemo } from '../componentes/Global'
import { Icone } from '../componentes/Icone'
import { Campo } from '../componentes/Campo'
import { usePedido } from '../hooks/usePedido'
import { actualizarSessao, NOME_OMISSAO, type Perfil } from '../estado/sessao'
import { dadosMudaram } from '../estado/dados'
import type { Agricultor } from '../api'
import type { Pedido } from '../hooks/usePedido'

type ListaAgricultores = Pedido<Agricultor[]>

/** Entrada sem autenticação real: escolher perfil (só na demo) e, no agricultor, quem é. */
export function Entrada() {
  const navegar = useNavigate()
  const [perfil, setPerfil] = useState<Perfil>('agricultor')
  const [ecrã, setEcrã] = useState<'perfis' | 'login'>('perfis')
  const [filtro, setFiltro] = useState('')
  const [criar, setCriar] = useState(false)
  const [identificador, setIdentificador] = useState('')
  const [senha, setSenha] = useState('')
  const [mostrarSenha, setMostrarSenha] = useState(false)
  const [credenciaisInvalidas, setCredenciaisInvalidas] = useState(false)
  const lista = usePedido((signal) => api.agricultores({ signal }), [])

  function entrarComo(p: Perfil) {
    actualizarSessao({ perfil: p, nome: NOME_OMISSAO[p], agricultorId: null })
    navegar(`/${p}`)
  }
  function entrarAgricultor(id: string, nome: string) {
    actualizarSessao({ perfil: 'agricultor', agricultorId: id, nome })
    navegar('/agricultor')
  }

  function selecionarPerfil(p: Perfil) {
    setPerfil(p)
    setCriar(false)
    setFiltro('')
    setCredenciaisInvalidas(false)
    setEcrã('login')
  }

  function entrar(e: React.FormEvent) {
    e.preventDefault()
    setCredenciaisInvalidas(false)
    if (perfil !== 'agricultor') {
      entrarComo(perfil)
      return
    }
    const valor = identificador.trim().toLocaleLowerCase().replace(/\s+/g, '')
    const conta = lista.dados?.find((a) => [a.nome, a.nif, a.telefone].some((v) => v && v.toLocaleLowerCase().replace(/\s+/g, '') === valor))
    if (conta) entrarAgricultor(conta.id, conta.nome)
    else setCredenciaisInvalidas(true)
  }

  return (
    <div className="entrada">
      <header className="entrada-cabeca">
        <div className="entrada-topo">
          <div className="entrada-marca"><span className="marca-simbolo"><Icone nome="folha" tamanho={27} /></span><span><strong>AgroProtecção</strong><small>PARAMÉTRICA ANGOLA</small></span></div>
          <span className="entrada-chip">PROTÓTIPO DEMONSTRATIVO</span>
        </div>
        <div className="entrada-hero-copy">
          <p className="entrada-kicker">SEGURO AGRÍCOLA PARAMÉTRICO</p>
          <h1>Protecção que acompanha cada estação.</h1>
          <p className="entrada-sub">Clima, seguro e acompanhamento no terreno — unidos numa experiência simples e segura.</p>
        </div>
        <div className="entrada-beneficios"><span><Icone nome="escudo" tamanho={17} /> Regras transparentes</span><span><Icone nome="chuva" tamanho={17} /> Dados climáticos</span><span><Icone nome="mapa" tamanho={17} /> Feito para Angola</span></div>
      </header>

      {ecrã === 'perfis' && <section className="entrada-escolha" aria-labelledby="t-quem">
        <MarcaPainel />
        <div className="entrada-painel-head"><p className="entrada-kicker">BEM-VINDO</p><h2 id="t-quem">Como pretende entrar?</h2><p>Escolha um perfil para explorar a demonstração. Numa aplicação real, as permissões são determinadas pela identidade autenticada.</p></div>
        <div className="perfis" role="list">
          <PerfilOpcao perfil="agricultor" nome="Agricultor" desc="Consulte a sua fazenda, acompanhe o clima e gira o seu seguro." icone="planta" onSelect={selecionarPerfil} />
          <PerfilOpcao perfil="nossa" nome="Funcionário NOSSA" desc="Acompanhe agricultores, apólices, eventos e pagamentos." icone="edificio" onSelect={selecionarPerfil} />
          <PerfilOpcao perfil="inspector" nome="Inspector" desc="Consulte missões, realize visitas e envie relatórios." icone="prancheta" onSelect={selecionarPerfil} />
        </div>
        <p className="entrada-privacidade"><Icone nome="escudo" tamanho={16} /> Os seus dados são protegidos e tratados com confidencialidade.</p>
      </section>}

      {ecrã === 'login' && <TelaLogin perfil={perfil} identificador={identificador} senha={senha} mostrarSenha={mostrarSenha} erro={credenciaisInvalidas} onIdentificador={setIdentificador} onSenha={setSenha} onMostrarSenha={() => setMostrarSenha((x) => !x)} onVoltar={() => { setCriar(false); setEcrã('perfis') }} onSubmit={entrar} onInvalidas={() => setCredenciaisInvalidas(true)} criar={criar} filtro={filtro} lista={lista} onCriar={() => setCriar(true)} onFiltro={setFiltro} onCancelarCriar={() => setCriar(false)} onSelecionar={entrarAgricultor} onCriado={(id, nome) => { dadosMudaram(); entrarAgricultor(id, nome) }} />}

      <div className="entrada-consola"><ConsolaDemo /></div>
    </div>
  )
}

function PerfilOpcao({ perfil, nome, desc, icone, onSelect }: { perfil: Perfil; nome: string; desc: string; icone: 'planta' | 'edificio' | 'prancheta'; onSelect: (perfil: Perfil) => void }) {
  return <button type="button" className="perfil-opcao" onClick={() => onSelect(perfil)} role="listitem"><span className={`perfil-icone perfil-${perfil}`}><Icone nome={icone} tamanho={25} /></span><span><strong>{nome}</strong><span className="secundario">{desc}</span></span><Icone nome="avancar" tamanho={23} /></button>
}

function MarcaPainel() {
  return <div className="entrada-marca entrada-marca-painel"><span className="marca-simbolo"><Icone nome="folha" tamanho={27} /></span><span><strong>AgroProtecção</strong><small>PARAMÉTRICA ANGOLA</small></span></div>
}

function TelaLogin({ perfil, identificador, senha, mostrarSenha, erro, onIdentificador, onSenha, onMostrarSenha, onVoltar, onSubmit, onInvalidas, criar, filtro, lista, onCriar, onFiltro, onCancelarCriar, onSelecionar, onCriado }: { perfil: Perfil; identificador: string; senha: string; mostrarSenha: boolean; erro: boolean; onIdentificador: (value: string) => void; onSenha: (value: string) => void; onMostrarSenha: () => void; onVoltar: () => void; onSubmit: (event: React.FormEvent) => void; onInvalidas: () => void; criar: boolean; filtro: string; lista: ListaAgricultores; onCriar: () => void; onFiltro: (value: string) => void; onCancelarCriar: () => void; onSelecionar: (id: string, nome: string) => void; onCriado: (id: string, nome: string) => void }) {
  const agricultor = perfil === 'agricultor'
  const nome = agricultor ? 'AGRICULTOR' : perfil === 'nossa' ? 'FUNCIONÁRIO NOSSA' : 'INSPECTOR'
  const icone = agricultor ? 'planta' : perfil === 'nossa' ? 'edificio' : 'prancheta'
  return <section className="entrada-escolha entrada-login" aria-labelledby="t-login">
    <MarcaPainel />
    <button className="entrada-voltar" onClick={onVoltar}><Icone nome="voltar" tamanho={18} /> Alterar perfil</button>
    <div className={`login-icone login-${perfil}`}><Icone nome={icone} tamanho={28} /></div>
    <div className="entrada-painel-head"><p className="entrada-kicker">{nome}</p><h2 id="t-login">Entre na sua conta</h2><p>{agricultor ? 'Use os dados da sua conta ou escolha uma conta de demonstração abaixo.' : 'Use qualquer dado fictício para entrar neste protótipo.'}</p></div>
    <form className="login-form" onSubmit={onSubmit}>
      <div className="campo"><label htmlFor="login-identificador">{agricultor ? 'Telefone ou identificador' : 'E-mail profissional'}</label><div className="campo-caixa"><input id="login-identificador" type={agricultor ? 'tel' : 'email'} placeholder={agricultor ? '923 000 000' : 'nome@nossa.co.ao'} value={identificador} onChange={(e) => onIdentificador(e.target.value)} autoComplete="username" /></div></div>
      <div className="campo"><label htmlFor="login-senha">Palavra-passe</label><div className="campo-caixa"><input id="login-senha" type={mostrarSenha ? 'text' : 'password'} placeholder="••••••••" value={senha} onChange={(e) => onSenha(e.target.value)} autoComplete="current-password" /><button type="button" className="login-mostrar" onClick={onMostrarSenha} aria-label={mostrarSenha ? 'Ocultar palavra-passe' : 'Mostrar palavra-passe'}>{mostrarSenha ? 'Ocultar' : 'Mostrar'}</button></div></div>
      <button type="button" className="login-esqueci" onClick={() => {}}>Esqueci a palavra-passe</button>
      {erro && <p className="login-erro" role="alert">{agricultor ? 'Conta não encontrada. Use o telefone ou NIF de uma conta abaixo, ou crie um agricultor.' : 'As credenciais são apenas demonstrativas. Pode entrar com qualquer valor.'}</p>}
      <button className="botao login-submit">Entrar com segurança <Icone nome="avancar" tamanho={19} /></button>
      <button type="button" className="login-demo" onClick={onInvalidas}>Demonstrar credenciais inválidas</button>
    </form>
    {agricultor && <AcessoAgricultor criar={criar} filtro={filtro} lista={lista} onCriar={onCriar} onFiltro={onFiltro} onCancelarCriar={onCancelarCriar} onSelecionar={onSelecionar} onCriado={onCriado} />}
  </section>
}

function AcessoAgricultor({ criar, filtro, lista, onCriar, onFiltro, onCancelarCriar, onSelecionar, onCriado }: { criar: boolean; filtro: string; lista: ListaAgricultores; onCriar: () => void; onFiltro: (value: string) => void; onCancelarCriar: () => void; onSelecionar: (id: string, nome: string) => void; onCriado: (id: string, nome: string) => void }) {
  return <section className="login-agricultor-extra" aria-labelledby="t-contas-agricultor">
    {!criar ? <div className="login-criar">
      <div><strong>Ainda não tem conta?</strong><span className="secundario pequeno">Crie o seu registo de agricultor para começar.</span></div>
      <button type="button" className="botao botao-sec" onClick={onCriar}><Icone nome="mais" /> Criar agricultor</button>
    </div> : <CriarAgricultor onCancelar={onCancelarCriar} onCriado={onCriado} />}
    <div className="login-contas-demo">
      <div className="entrada-painel-head"><h3 id="t-contas-agricultor">Contas disponíveis</h3><p>Selecione uma conta existente para o debug local.</p></div>
      <Campo rotulo="Procurar por nome ou NIF" valor={filtro} onMudar={onFiltro} tipo="search" />
      <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <p className="secundario">Ainda não há agricultores. Crie um ou carregue um cenário na consola demo.</p> : null}>
        {(l) => (
          <ul className="lista-escolha">
            {l.filter((a) => `${a.nome} ${a.nif}`.toLowerCase().includes(filtro.toLowerCase())).slice(0, 30).map((a) => (
              <li key={a.id}><button onClick={() => onSelecionar(a.id, a.nome)}><Icone nome="pessoa" /><span><strong>{a.nome}</strong><span className="secundario pequeno">NIF {a.nif}{a.telefone ? ` · ${a.telefone}` : ''}</span></span><Icone nome="avancar" /></button></li>
            ))}
          </ul>
        )}
      </Conteudo>
    </div>
  </section>
}

function CriarAgricultor({ onCancelar, onCriado }: { onCancelar: () => void; onCriado: (id: string, nome: string) => void }) {
  const [f, setF] = useState({ nome: '', nif: '', telefone: '', email: '' })
  const [erro, setErro] = useState('')
  const [aEnviar, setAEnviar] = useState(false)
  const erros = {
    nome: f.nome.trim().length < 3 ? 'Escreva o nome completo.' : '',
    nif: !/^[0-9A-Za-z]{9,14}$/.test(f.nif.trim()) ? 'BI: 9 números + 2 letras + 3 números. NIF: 10 números.' : '',
    email: !/^\S+@\S+\.\S+$/.test(f.email.trim()) ? 'Indique um e-mail válido (pode ser do agente de campo).' : '',
  }
  const [tocado, setTocado] = useState(false)
  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    setTocado(true)
    if (Object.values(erros).some(Boolean)) return
    setAEnviar(true); setErro('')
    try {
      const a = await api.criarAgricultor({ nome: f.nome.trim(), nif: f.nif.trim().toUpperCase(), email: f.email.trim(), telefone: f.telefone.trim() || null })
      onCriado(a.id, a.nome)
    } catch (x) {
      setErro(x instanceof ApiErro ? x.message : 'Não foi possível criar.')
    } finally { setAEnviar(false) }
  }
  return (
    <form className="pilha form" onSubmit={enviar} noValidate>
      <h3>Primeiro acesso: os seus dados</h3>
      <p className="secundario">Precisamos de 4 dados. Pode pedir ajuda ao agente de campo.</p>
      <Campo rotulo="Nome completo" valor={f.nome} onMudar={(v) => setF({ ...f, nome: v })} erro={tocado ? erros.nome : ''} autoComplete="name" />
      <Campo rotulo="BI ou NIF" valor={f.nif} onMudar={(v) => setF({ ...f, nif: v })} erro={tocado ? erros.nif : ''} ajuda="Como aparece no documento." />
      <Campo rotulo="Telefone (opcional)" valor={f.telefone} onMudar={(v) => setF({ ...f, telefone: v })} tipo="tel" prefixo="+244" ajuda="Para receber avisos por SMS." />
      <Campo rotulo="E-mail" valor={f.email} onMudar={(v) => setF({ ...f, email: v })} tipo="email" erro={tocado ? erros.email : ''} />
      {erro && <p className="erro-texto" role="alert">{erro} Nada foi guardado.</p>}
      <div className="linha"><button className="botao" disabled={aEnviar}>{aEnviar ? 'A criar…' : 'Criar e entrar'}</button><button type="button" className="botao botao-sec" onClick={onCancelar}>Voltar à lista</button></div>
    </form>
  )
}
