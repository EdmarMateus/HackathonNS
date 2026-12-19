/** "/" pública: o que é o produto, como funciona e o que é verdade nesta demonstração. Só factos do produto, sem números. */
import { Link, Navigate } from 'react-router'
import { Icone, type NomeIcone } from '../componentes/Icone'
import { rotaInicial, useSessao } from '../estado/sessao'
import { Marca } from './Entrada'

const PASSOS: [NomeIcone, string, string][] = [
  ['mapa', 'Simular', 'Registe a fazenda e a parcela, escolha a cultura e a data da sementeira. Vê o prémio e quanto recebe em cada nível de falta de chuva antes de se comprometer.'],
  ['documento', 'Contratar', 'Aceite as condições e pague o prémio. A apólice fica activa e passa a acompanhar a chuva da sua zona, fase a fase da cultura.'],
  ['chuva', 'Receber conforme a chuva medida', 'Se a chuva medida na janela da apólice ficar fora do limite (abaixo do normal, na seca), o valor é calculado pela regra da apólice, sem vistoria para decidir.'],
]

export function Publica() {
  const s = useSessao()
  if (s.estado === 'autenticado' && s.perfil) return <Navigate to={rotaInicial(s.perfil)} replace />
  return (
    <div className="publica">
      <header className="publica-topo">
        <Marca />
        <nav aria-label="Conta" className="publica-accoes">
          <Link className="botao botao-sec botao-claro" to="/entrar">Entrar</Link>
          <Link className="botao botao-milho" to="/criar-conta">Criar conta</Link>
        </nav>
      </header>
      <main id="conteudo">
        <section className="publica-hero" aria-labelledby="t-hero">
          <div className="publica-hero-texto">
            <p className="entrada-kicker">SEGURO AGRÍCOLA PARAMÉTRICO · ANGOLA</p>
            <h1 id="t-hero">Seguro de chuva que paga pela chuva medida.</h1>
            <p className="publica-sub">Para agricultores: quando a chuva medida na sua zona fica abaixo do normal, o seguro calcula o valor a receber pela regra da apólice. Sem vistoria para decidir, sem papelada para provar a perda.</p>
            <div className="publica-cta">
              <Link className="botao botao-grande botao-milho" to="/criar-conta">Criar conta de agricultor <Icone nome="avancar" /></Link>
              <Link className="botao botao-grande botao-sec botao-claro" to="/entrar">Já tenho conta</Link>
            </div>
          </div>
        </section>

        <section className="publica-seccao" aria-labelledby="t-passos">
          <p className="pagina-kicker">COMO FUNCIONA</p>
          <h2 id="t-passos">Três passos</h2>
          <ol className="publica-passos">
            {PASSOS.map(([icone, titulo, texto], i) => (
              <li key={titulo} className="bloco">
                <span className="publica-passo-num" aria-hidden="true">{i + 1}</span>
                <span className="publica-passo-icone" aria-hidden="true"><Icone nome={icone} tamanho={24} /></span>
                <h3>{titulo}</h3>
                <p>{texto}</p>
              </li>
            ))}
          </ol>
        </section>

        <section className="publica-seccao publica-transparencia" aria-labelledby="t-transp">
          <p className="pagina-kicker">TRANSPARÊNCIA</p>
          <h2 id="t-transp">O que decide e o que é demonstração</h2>
          <ul className="publica-factos">
            <li><Icone nome="chuva" tamanho={22} /><div><strong>A chuva que conta é a da estação mais próxima.</strong><p>Usa-se a estação INAMET a menos de 20 km, na mesma província e a uma altitude parecida. O satélite CHIRPS só entra se não houver estação, ou como segunda fonte para confirmar. Os mapas e a vegetação do GGPEN ajudam a confirmar, mas não mudam o valor.</p></div></li>
            <li><Icone nome="balanca" tamanho={22} /><div><strong>O valor é calculado, não negociado.</strong><p>A regra está na apólice: limite de chuva, janela de cada fase da cultura e percentagem do capital por nível. Pode ver o cálculo passo a passo.</p></div></li>
            <li><Icone nome="moeda" tamanho={22} /><div><strong>Nesta demonstração o pagamento é simulado.</strong><p>Nenhum dinheiro real é movimentado: o prémio e as indemnizações seguem o percurso completo, mas em simulação.</p></div></li>
            <li><Icone nome="parametros" tamanho={22} /><div><strong>Alguns valores são ilustrativos.</strong><p>Parâmetros ainda não calibrados nem aprovados pela NOSSA aparecem com a etiqueta “valores ilustrativos”.</p></div></li>
          </ul>
        </section>

        <section className="publica-final" aria-labelledby="t-final">
          <h2 id="t-final">Comece por simular, sem compromisso.</h2>
          <p>Criar conta é gratuito. Só contrata depois de ver o prémio e as condições.</p>
          <div className="publica-cta">
            <Link className="botao botao-grande botao-milho" to="/criar-conta">Criar conta <Icone nome="avancar" /></Link>
            <Link className="botao botao-grande botao-sec botao-claro" to="/entrar">Entrar</Link>
          </div>
        </section>
      </main>
      <footer className="publica-rodape"><small>AgroProtecção · Paramétrica Angola. Funcionários da NOSSA e inspectores entram com a conta criada pelo Gestor.</small></footer>
    </div>
  )
}
