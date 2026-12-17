import { useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router'
import { Icone } from '../componentes/Icone'
import { Carregando } from '../componentes/Estados'
import { auth } from '../api/servicos'
import { mensagemDeErro } from '../api/erros'
import { entrar, rotaInicial, useSessao } from '../estado/sessao'

/** I1: entrada com conta real (POST /auth/entrar) e registo do agricultor (POST /auth/registar). Sem perfis de demonstração. */
export function Entrada() {
  const s = useSessao()
  const navegar = useNavigate()
  const [modo, setModo] = useState<'entrar' | 'registar'>('entrar')
  const [form, setForm] = useState({ email: '', palavraPasse: '', nomeCompleto: '', telefone: '', nif: '' })
  const [erro, setErro] = useState('')
  const [info, setInfo] = useState('')
  const [ocupado, setOcupado] = useState(false)

  if (s.estado === 'a-verificar') return <main id="conteudo" className="principal pilha"><Carregando texto="A retomar a sessão…" /></main>
  if (s.estado === 'autenticado' && s.perfil) return <Navigate to={rotaInicial(s.perfil)} replace />

  const mudar = (k: keyof typeof form) => (e: { target: { value: string } }) => setForm((f) => ({ ...f, [k]: e.target.value }))

  async function submeter(e: FormEvent) {
    e.preventDefault()
    setErro(''); setInfo(''); setOcupado(true)
    try {
      if (modo === 'registar') {
        await auth.registar({ email: form.email, palavraPasse: form.palavraPasse, nomeCompleto: form.nomeCompleto, nif: form.nif.trim(), telefone: form.telefone || null })
        setInfo('Conta criada. A entrar…')
      }
      const area = await entrar(form.email, form.palavraPasse)
      navegar(rotaInicial(area), { replace: true })
    } catch (x) {
      setErro(mensagemDeErro(x, 'Não foi possível entrar. Verifique a ligação e tente de novo.'))
    } finally {
      setOcupado(false)
    }
  }

  return (
    <main id="conteudo" className="entrada">
      <section className="entrada-painel bloco" aria-labelledby="t-login">
        <div className="lateral-marca"><span className="marca-simbolo"><Icone nome="escudo" tamanho={26} /></span><span><strong>AgroProtecção</strong><small>PARAMÉTRICA ANGOLA</small></span></div>
        <div className="entrada-painel-head">
          <h1 id="t-login">{modo === 'entrar' ? 'Entre na sua conta' : 'Criar conta de agricultor'}</h1>
          <p className="secundario">{modo === 'entrar' ? 'Agricultores, funcionários da NOSSA e inspectores entram com o email e a palavra-passe da sua conta.' : 'A conta fica ligada aos seus dados de agricultor. A palavra-passe precisa de pelo menos 10 caracteres.'}</p>
        </div>
        <form className="pilha" onSubmit={submeter} noValidate>
          {modo === 'registar' && <label className="campo"><span>Nome completo</span><input required autoComplete="name" value={form.nomeCompleto} onChange={mudar('nomeCompleto')} /></label>}
          <label className="campo"><span>Email</span><input type="email" required autoComplete="username" value={form.email} onChange={mudar('email')} /></label>
          <label className="campo"><span>Palavra-passe</span><input type="password" required minLength={10} autoComplete={modo === 'entrar' ? 'current-password' : 'new-password'} value={form.palavraPasse} onChange={mudar('palavraPasse')} /></label>
          {/* O NIF só é pedido aqui; nunca é mostrado em lado nenhum depois. */}
          {modo === 'registar' && <label className="campo"><span>NIF</span><input required autoComplete="off" inputMode="text" value={form.nif} onChange={mudar('nif')} /></label>}
          {modo === 'registar' && <label className="campo"><span>Telefone (opcional)</span><input type="tel" autoComplete="tel" value={form.telefone} onChange={mudar('telefone')} /></label>}
          {erro && <p className="estado estado-erro" role="alert"><Icone nome="aviso" /> {erro}</p>}
          {info && <p className="secundario" role="status">{info}</p>}
          <button className="botao" type="submit" disabled={ocupado || !form.email || form.palavraPasse.length < (modo === 'registar' ? 10 : 1) || (modo === 'registar' && form.nif.trim().length < 5)}>
            {ocupado ? 'A entrar…' : modo === 'entrar' ? 'Entrar' : 'Criar conta e entrar'}
          </button>
        </form>
        <p className="secundario pequeno">
          {modo === 'entrar'
            ? <>É agricultor e ainda não tem conta? <button className="botao-texto" onClick={() => { setModo('registar'); setErro('') }}>Criar conta</button></>
            : <>Já tem conta? <button className="botao-texto" onClick={() => { setModo('entrar'); setErro('') }}>Entrar</button></>}
        </p>
        <p className="secundario pequeno">Contas de funcionário e de inspector são criadas pelo Gestor da NOSSA. A recuperação da palavra-passe ainda não está disponível: fale com o Gestor.</p>
      </section>
    </main>
  )
}
