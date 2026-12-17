import { useEffect } from 'react'
import { createBrowserRouter, Link, Outlet, RouterProvider } from 'react-router'
import { Faixas, Toasts } from './componentes/Global'
import { retomarSessao } from './estado/sessao'
import { CriarConta, Entrar } from './perfis/Entrada'
import { Publica } from './perfis/Publica'
import { Layout } from './perfis/Layouts'
import { Fazendas, Inicio, Localizacao } from './ecras/agricultor/Lavra'
import { ApoliceDetalhe, Apolices, Clima, Indemnizacoes, Pagamento, Propostas, Simular } from './ecras/agricultor/Seguro'
import { Avisos, Pedidos, Problema } from './ecras/agricultor/Apoio'
import { Distribuicao, VisaoGeral } from './ecras/nossa/Painel'
import { Agricultores, CasoDetalhe, Casos, Cobrancas, Eventos, Missoes, Pagamentos, Produtos, PropostasApolices, RelatoriosEquipa } from './ecras/nossa/Operacao'
import { RegrasAprovacoes } from './ecras/nossa/Regras'
import { HubDados } from './ecras/nossa/Dados'
import { Inicio as InicioInspector, Missao, Sincronizacao } from './ecras/inspector/Campo'
import { Demo } from './ecras/demo/Demo'
import { DEMO_ACTIVA } from './ecras/demo/flag'

function Raiz() {
  useEffect(() => { void retomarSessao() }, [])
  return (
    <>
      <a href="#conteudo" className="saltar">Saltar para o conteúdo</a>
      <Faixas />
      <Outlet />
      <Toasts />
    </>
  )
}

function NaoEncontrado() {
  return <main id="conteudo" className="principal pilha"><h1>Esta página não existe</h1><p><Link to="/">Voltar à página inicial</Link></p></main>
}

const router = createBrowserRouter([
  {
    element: <Raiz />,
    children: [
      { path: '/', element: <Publica /> },
      { path: '/entrar', element: <Entrar /> },
      { path: '/criar-conta', element: <CriarConta /> },
      {
        path: '/agricultor',
        element: <Layout perfil="agricultor" />,
        children: [
          { index: true, element: <Inicio /> },
          { path: 'fazendas', element: <Fazendas /> },
          { path: 'localizacao', element: <Localizacao /> },
          { path: 'clima', element: <Clima /> },
          { path: 'simular', element: <Simular /> },
          { path: 'propostas', element: <Propostas /> },
          { path: 'pagamento', element: <Pagamento /> },
          { path: 'apolices', element: <Apolices /> },
          { path: 'apolices/:id', element: <ApoliceDetalhe /> },
          { path: 'indemnizacoes', element: <Indemnizacoes /> },
          { path: 'problema', element: <Problema /> },
          { path: 'pedidos', element: <Pedidos /> },
          { path: 'avisos', element: <Avisos /> },
        ],
      },
      {
        path: '/nossa',
        element: <Layout perfil="nossa" />,
        children: [
          { index: true, element: <VisaoGeral /> },
          { path: 'agricultores', element: <Agricultores /> },
          { path: 'provincias', element: <Distribuicao /> },
          { path: 'produtos', element: <Produtos /> },
          { path: 'parametros', element: <RegrasAprovacoes /> },
          { path: 'apolices', element: <PropostasApolices /> },
          { path: 'cobrancas', element: <Cobrancas /> },
          { path: 'pagamentos', element: <Pagamentos /> },
          { path: 'clima', element: <HubDados /> },
          { path: 'eventos', element: <Eventos /> },
          { path: 'casos', element: <Casos /> },
          { path: 'casos/:id', element: <CasoDetalhe /> },
          { path: 'missoes', element: <Missoes /> },
          { path: 'relatorios', element: <RelatoriosEquipa /> },
          ...(DEMO_ACTIVA ? [{ path: 'demo', element: <Demo /> }] : []),
        ],
      },
      {
        path: '/inspector',
        element: <Layout perfil="inspector" />,
        children: [
          { index: true, element: <InicioInspector /> },
          { path: 'missoes/:id', element: <Missao /> },
          { path: 'sincronizacao', element: <Sincronizacao /> },
        ],
      },
      { path: '*', element: <NaoEncontrado /> },
    ],
  },
])

export function Aplicacao() {
  return <RouterProvider router={router} />
}
