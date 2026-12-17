/**
 * Entrada pública: /entrar e /criar-conta. Ecrã dividido: painel de marca (hero do protótipo, recuperado do commit 7e7b041)
 * e painel do formulário. O botão nunca fica desactivado sem explicação: valida ao sair do campo e ao submeter,
 * com o erro junto ao campo; os erros do servidor (ProblemDetails.errors) também vão para o campo certo.
 */
import { useRef, useState, type FormEvent, type ReactNode } from 'react'
import { Link, Navigate, useNavigate } from 'react-router'
import { Icone } from '../componentes/Icone'
import { Carregando } from '../componentes/Estados'
import { auth } from '../api/servicos'
import { ApiErro } from '../api/erros'
import { entrar, rotaInicial, useSessao } from '../estado/sessao'
import { errosDoServidor, MIN_PALAVRA_PASSE, validarRegisto, type CampoRegisto, type Erros, CAMPOS_REGISTO, EMAIL } from './validacao'

export function Marca() {
  return (
    <Link to="/" className="entrada-marca" aria-label="AgroProtecção, página inicial">
      <span className="marca-simbolo"><Icone nome="folha" tamanho={24} /></span>
      <span><strong>AgroProtecção</strong><small>PARAMÉTRICA ANGOLA</small></span>
    </Link>
  )
}

function PainelMarca() {
  return (
    <header className="auth-marca">
      <Marca />
      <div className="auth-marca-texto">
        <p className="entrada-kicker">SEGURO AGRÍCOLA PARAMÉTRICO</p>
        <p className="auth-titulo">Protecção que acompanha cada estação.</p>
        <p className="auth-sub">Um seguro de chuva para agricultores: o valor é calculado pela chuva medida na sua zona, sem vistoria para decidir.</p>
      </div>
      <ul className="auth-beneficios">
        <li><Icone nome="escudo" tamanho={18} /> Regras transparentes</li>
        <li><Icone nome="chuva" tamanho={18} /> Chuva medida em estação</li>
        <li><Icone nome="mapa" tamanho={18} /> Feito para Angola</li>
      </ul>
    </header>
  )
}

function EcraAuth({ titulo, kicker, intro, children }: { titulo: string; kicker: string; intro: ReactNode; children: ReactNode }) {
  const s = useSessao()
  if (s.estado === 'a-verificar') return <main id="conteudo" className="principal pilha"><Carregando texto="A retomar a sessão…" /></main>
  if (s.estado === 'autenticado' && s.perfil) return <Navigate to={rotaInicial(s.perfil)} replace />
  return (
    <div className="auth">
      <PainelMarca />
      <main id="conteudo" className="auth-painel" aria-labelledby="t-auth">
        <div className="auth-cartao">
          <div className="entrada-painel-head">
            <p className="entrada-kicker">{kicker}</p>
            <h1 id="t-auth">{titulo}</h1>
            <p>{intro}</p>
          </div>
          {children}
        </div>
      </main>
    </div>
  )
}

/** Campo de formulário com rótulo, ajuda e erro ligados por aria-describedby. */
function CampoForm({ id, rotulo, ajuda, erro, children }: { id: string; rotulo: string; ajuda?: ReactNode; erro?: string; children: ReactNode }) {
  return (
    <div className={`campo ${erro ? 'campo-com-erro' : ''}`}>
      <label htmlFor={id}>{rotulo}</label>
      {children}
      {ajuda && <small id={`${id}-ajuda`} className="campo-ajuda">{ajuda}</small>}
      {erro && <small id={`${id}-erro`} className="campo-erro"><Icone nome="aviso" tamanho={15} /> {erro}</small>}
    </div>
  )
}

const descr = (id: string, erro?: string, ajuda = false) => [ajuda ? `${id}-ajuda` : '', erro ? `${id}-erro` : ''].filter(Boolean).join(' ') || undefined

function PalavraPasse({ id, valor, onMudar, onSair, erro, nova, ajuda }: { id: string; valor: string; onMudar: (v: string) => void; onSair: () => void; erro?: string; nova: boolean; ajuda?: ReactNode }) {
  const [ver, setVer] = useState(false)
  return (
    <CampoForm id={id} rotulo="Palavra-passe" erro={erro} ajuda={ajuda}>
      <div className="campo-caixa">
        <input id={id} name={id} type={ver ? 'text' : 'password'} autoComplete={nova ? 'new-password' : 'current-password'} value={valor}
          onChange={(e) => onMudar(e.target.value)} onBlur={onSair} aria-invalid={!!erro} aria-describedby={descr(id, erro, !!ajuda)} />
        <button type="button" className="login-mostrar" onClick={() => setVer((x) => !x)} aria-pressed={ver} aria-controls={id}>{ver ? 'Ocultar' : 'Mostrar'}</button>
      </div>
    </CampoForm>
  )
}

function focarPrimeiro(form: HTMLFormElement | null, erros: Erros, ordem: readonly string[]) {
  const primeiro = ordem.find((c) => erros[c])
  if (primeiro) form?.querySelector<HTMLInputElement>(`#${primeiro}`)?.focus()
}

const SEM_REDE = 'Sem ligação ao servidor. Verifique a internet e tente de novo.'

// ---------- /entrar ----------
export function Entrar() {
  const navegar = useNavigate()
  const ref = useRef<HTMLFormElement>(null)
  const [f, setF] = useState({ email: '', palavraPasse: '' })
  const [erros, setErros] = useState<Erros>({})
  const [global, setGlobal] = useState('')
  const [ocupado, setOcupado] = useState(false)
  const validar = (): Erros => ({
    email: !f.email.trim() ? 'Escreva o seu email.' : !EMAIL.test(f.email.trim()) ? 'O email não parece válido (ex.: nome@exemplo.ao).' : undefined,
    palavraPasse: !f.palavraPasse ? 'Escreva a palavra-passe.' : undefined,
  })
  async function submeter(ev: FormEvent) {
    ev.preventDefault()
    const e = validar(); setErros(e); setGlobal('')
    if (Object.values(e).some(Boolean)) { focarPrimeiro(ref.current, e, ['email', 'palavraPasse']); return }
    setOcupado(true)
    try {
      const area = await entrar(f.email.trim(), f.palavraPasse)
      navegar(rotaInicial(area), { replace: true })
    } catch (x) {
      setGlobal(x instanceof ApiErro
        ? x.status === 401 ? 'Email ou palavra-passe incorrectos.' : x.status === 0 ? SEM_REDE : x.message
        : 'Não foi possível entrar. Verifique a ligação e tente de novo.')
    } finally { setOcupado(false) }
  }
  return (
    <EcraAuth kicker="BEM-VINDO DE VOLTA" titulo="Entre na sua conta" intro="Agricultores, funcionários da NOSSA e inspectores entram com o email e a palavra-passe da sua conta.">
      <form ref={ref} className="login-form" onSubmit={submeter} noValidate>
        <CampoForm id="email" rotulo="Email" erro={erros.email}>
          <input id="email" name="email" type="email" inputMode="email" autoComplete="username" value={f.email}
            onChange={(e) => { setF({ ...f, email: e.target.value }); setErros((x) => ({ ...x, email: undefined })) }}
            onBlur={() => f.email && setErros((x) => ({ ...x, email: validar().email }))} aria-invalid={!!erros.email} aria-describedby={descr('email', erros.email)} />
        </CampoForm>
        <PalavraPasse id="palavraPasse" valor={f.palavraPasse} nova={false} erro={erros.palavraPasse}
          onMudar={(v) => { setF({ ...f, palavraPasse: v }); setErros((x) => ({ ...x, palavraPasse: undefined })) }} onSair={() => undefined} />
        {global && <p className="estado estado-erro" role="alert"><Icone nome="aviso" /> {global}</p>}
        <button className="botao botao-grande" type="submit" aria-busy={ocupado}>{ocupado ? <><span className="roda" aria-hidden="true" /> A entrar…</> : <>Entrar <Icone nome="avancar" /></>}</button>
      </form>
      <p className="auth-alternativa">É agricultor e ainda não tem conta? <Link to="/criar-conta">Criar conta</Link></p>
      <p className="secundario pequeno">Contas de funcionário e de inspector são criadas pelo Gestor da NOSSA. A recuperação da palavra-passe ainda não está disponível: fale com o Gestor.</p>
    </EcraAuth>
  )
}

// ---------- /criar-conta ----------
export function CriarConta() {
  const navegar = useNavigate()
  const ref = useRef<HTMLFormElement>(null)
  const [f, setF] = useState<Record<CampoRegisto, string>>({ nomeCompleto: '', email: '', palavraPasse: '', nif: '', telefone: '' })
  const [erros, setErros] = useState<Erros>({})
  const [global, setGlobal] = useState('')
  const [fase, setFase] = useState<'' | 'a-criar' | 'a-entrar'>('')
  const mudar = (k: CampoRegisto) => (v: string) => { setF((x) => ({ ...x, [k]: v })); if (erros[k]) setErros((e) => ({ ...e, [k]: undefined })) }
  const sair = (k: CampoRegisto) => () => { if (f[k]) setErros((e) => ({ ...e, [k]: validarRegisto(f)[k] })) }
  const restantes = MIN_PALAVRA_PASSE - f.palavraPasse.length

  async function submeter(ev: FormEvent) {
    ev.preventDefault()
    if (fase) return
    const e = validarRegisto(f); setErros(e); setGlobal('')
    if (Object.values(e).some(Boolean)) { focarPrimeiro(ref.current, e, CAMPOS_REGISTO); return }
    setFase('a-criar')
    try {
      await auth.registar({ nomeCompleto: f.nomeCompleto.trim(), email: f.email.trim(), palavraPasse: f.palavraPasse, nif: f.nif.trim(), telefone: f.telefone.trim() || null })
    } catch (x) {
      setFase('')
      if (!(x instanceof ApiErro)) { setGlobal('Não foi possível criar a conta. Verifique a ligação e tente de novo.'); return }
      if (x.status === 0) { setGlobal(SEM_REDE); return }
      const porCampo = errosDoServidor(x, CAMPOS_REGISTO)
      // Conflito (email ou NIF já usados): o servidor responde de forma neutra no campo email; mostra-se em cima.
      if (porCampo.email && /registar com estes dados/i.test(porCampo.email)) { setGlobal(porCampo.email); return }
      if (Object.keys(porCampo).length) { setErros(porCampo); setGlobal('Corrija os campos assinalados.'); focarPrimeiro(ref.current, porCampo, CAMPOS_REGISTO) } else setGlobal(x.message)
      return
    }
    setFase('a-entrar')
    try {
      const area = await entrar(f.email.trim(), f.palavraPasse)
      navegar(rotaInicial(area), { replace: true })
    } catch {
      setFase('')
      setGlobal('A conta foi criada, mas não foi possível entrar agora. Use "Entrar" com o mesmo email e palavra-passe.')
    }
  }

  const props = (k: CampoRegisto, ajuda = false) => ({
    id: k, name: k, value: f[k], onChange: (e: { target: { value: string } }) => mudar(k)(e.target.value), onBlur: sair(k),
    'aria-invalid': !!erros[k], 'aria-describedby': descr(k, erros[k], ajuda),
  })

  return (
    <EcraAuth kicker="AGRICULTOR" titulo="Criar conta" intro="Com a conta pode simular o seguro de chuva, contratar e acompanhar a sua parcela. Todos os campos são obrigatórios, excepto o telefone.">
      <form ref={ref} className="login-form" onSubmit={submeter} noValidate>
        <CampoForm id="nomeCompleto" rotulo="Nome completo" erro={erros.nomeCompleto}><input {...props('nomeCompleto')} autoComplete="name" /></CampoForm>
        <CampoForm id="email" rotulo="Email" erro={erros.email}><input {...props('email')} type="email" inputMode="email" autoComplete="email" /></CampoForm>
        <PalavraPasse id="palavraPasse" valor={f.palavraPasse} onMudar={mudar('palavraPasse')} onSair={sair('palavraPasse')} erro={erros.palavraPasse} nova
          ajuda={restantes > 0 ? `Pelo menos ${MIN_PALAVRA_PASSE} caracteres: faltam ${restantes}.` : <><Icone nome="certo" tamanho={14} /> Comprimento suficiente.</>} />
        <CampoForm id="nif" rotulo="NIF" erro={erros.nif} ajuda="Serve só para identificar a sua conta; não é mostrado em lado nenhum.">
          <input {...props('nif', true)} autoComplete="off" autoCapitalize="characters" spellCheck={false} />
        </CampoForm>
        <CampoForm id="telefone" rotulo="Telefone (opcional)" erro={erros.telefone}><input {...props('telefone')} type="tel" inputMode="tel" autoComplete="tel" placeholder="923 000 000" /></CampoForm>
        {global && <p className="estado estado-erro" role="alert"><Icone nome="aviso" /> {global}</p>}
        <button className="botao botao-grande" type="submit" aria-busy={!!fase}>
          {fase === 'a-criar' ? <><span className="roda" aria-hidden="true" /> A criar a conta…</> : fase === 'a-entrar' ? <><span className="roda" aria-hidden="true" /> Conta criada. A entrar…</> : <>Criar conta e entrar <Icone nome="avancar" /></>}
        </button>
      </form>
      <p className="auth-alternativa">Já tem conta? <Link to="/entrar">Entrar</Link></p>
    </EcraAuth>
  )
}
