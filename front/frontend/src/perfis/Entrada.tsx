import { useState } from 'react'
import { useNavigate } from 'react-router'
import { api, ApiErro } from '../api'
import { Conteudo } from '../componentes/Estados'
import { ConsolaDemo } from '../componentes/Global'
import { Icone } from '../componentes/Icone'
import { Pluviometro } from '../componentes/Pluviometro'
import { Campo } from '../componentes/Campo'
import { usePedido } from '../hooks/usePedido'
import { actualizarSessao, NOME_OMISSAO, type Perfil } from '../estado/sessao'
import { dadosMudaram } from '../estado/dados'

/** Entrada sem autenticação real: escolher perfil (só na demo) e, no agricultor, quem é. */
export function Entrada() {
  const navegar = useNavigate()
  const [perfil, setPerfil] = useState<Perfil>('agricultor')
  const [filtro, setFiltro] = useState('')
  const [criar, setCriar] = useState(false)
  const lista = usePedido((signal) => api.agricultores({ signal }), [])

  function entrarComo(p: Perfil) {
    actualizarSessao({ perfil: p, nome: NOME_OMISSAO[p], agricultorId: null })
    navegar(`/${p}`)
  }
  function entrarAgricultor(id: string, nome: string) {
    actualizarSessao({ perfil: 'agricultor', agricultorId: id, nome })
    navegar('/agricultor')
  }

  return (
    <div className="entrada">
      <header className="entrada-cabeca">
        <div>
          <p className="marca"><Icone nome="escudo" tamanho={26} /> Seguro de chuva <span className="secundario">NOSSA</span></p>
          <h1>Quando a chuva falta, o seguro paga.</h1>
          <p className="entrada-sub">Medimos a chuva na estação do INAMET mais próxima da sua lavra. Se chover menos do que a cultura precisa, recebe dinheiro, sem vistoria e sem papelada.</p>
        </div>
        <div className="entrada-pluvio" aria-hidden="false"><Pluviometro milimetros={44} gatilhoMm={90} saidaMm={30} capital={500000} pesoCapital={0.6} encher titulo="Exemplo: floração com 44 mm" /></div>
      </header>

      <section className="entrada-escolha" aria-labelledby="t-quem">
        <h2 id="t-quem">Quem está a usar?</h2>
        <fieldset className="perfis">
          <legend className="pequeno secundario">Escolha de perfil só na demonstração (não há palavra-passe).</legend>
          {([['agricultor', 'Agricultor', 'Ver o meu seguro, a chuva e quanto vou receber.'], ['nossa', 'Funcionário NOSSA', 'Carteira, eventos, casos, autorizações e parâmetros.'], ['inspector', 'Inspector', 'Missões de vistoria e relatório técnico.']] as const).map(([p, nome, desc]) => (
            <label key={p} className={`perfil-opcao${perfil === p ? ' activo' : ''}`}>
              <input type="radio" name="perfil" value={p} checked={perfil === p} onChange={() => setPerfil(p)} />
              <span><strong>{nome}</strong><span className="secundario">{desc}</span></span>
            </label>
          ))}
        </fieldset>

        {perfil !== 'agricultor' && <button className="botao botao-grande" onClick={() => entrarComo(perfil)}>Entrar como {perfil === 'nossa' ? 'funcionário NOSSA' : 'inspector'}</button>}

        {perfil === 'agricultor' && !criar && (
          <div className="pilha">
            <div className="linha entre"><h3>Escolha o agricultor</h3><button className="botao botao-sec" onClick={() => setCriar(true)}><Icone nome="mais" /> Criar agricultor</button></div>
            <Campo rotulo="Procurar por nome ou NIF" valor={filtro} onMudar={setFiltro} tipo="search" />
            <Conteudo pedido={lista} vazio={(l) => l.length === 0 ? <p className="secundario">Ainda não há agricultores. Crie um, ou carregue um cenário na consola demo.</p> : null}>
              {(l) => (
                <ul className="lista-escolha">
                  {l.filter((a) => `${a.nome} ${a.nif}`.toLowerCase().includes(filtro.toLowerCase())).slice(0, 30).map((a) => (
                    <li key={a.id}><button onClick={() => entrarAgricultor(a.id, a.nome)}><Icone nome="pessoa" /><span><strong>{a.nome}</strong><span className="secundario pequeno">NIF {a.nif}{a.telefone ? ` · ${a.telefone}` : ''}</span></span><Icone nome="avancar" /></button></li>
                  ))}
                </ul>
              )}
            </Conteudo>
          </div>
        )}
        {perfil === 'agricultor' && criar && <CriarAgricultor onCancelar={() => setCriar(false)} onCriado={(id, nome) => { dadosMudaram(); entrarAgricultor(id, nome) }} />}
      </section>
      <div className="entrada-consola"><ConsolaDemo /></div>
    </div>
  )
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
