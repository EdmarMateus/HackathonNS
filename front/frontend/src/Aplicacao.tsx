import { useEffect } from 'react'
import { Navigate, createBrowserRouter, Link, Outlet, RouterProvider } from 'react-router'
import { Faixas, Toasts } from './componentes/Global'
import { ErroDaPagina } from './componentes/ErroDaPagina'
import { Carregando } from './componentes/Estados'
import { retomarSessao } from './estado/sessao'
import { Layout } from './perfis/Layouts'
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
    errorElement: <ErroDaPagina />,
    hydrateFallbackElement: <main className="principal"><Carregando texto="A abrir a página…" /></main>,
    children: [
      { path: '/', lazy: async () => ({ Component: (await import('./perfis/Publica')).Publica }) },
      { path: '/entrar', lazy: async () => ({ Component: (await import('./perfis/Entrada')).Entrar }) },
      { path: '/criar-conta', lazy: async () => ({ Component: (await import('./perfis/Entrada')).CriarConta }) },
      {
        path: '/agricultor',
        element: <Layout perfil="agricultor" />,
        children: [{ errorElement: <ErroDaPagina />, children: [
          { index: true, lazy: async () => ({ Component: (await import('./ecras/agricultor/Lavra')).Inicio }) },
          { path: 'fazendas', lazy: async () => ({ Component: (await import('./ecras/agricultor/Lavra')).Fazendas }) },
          { path: 'fazendas/nova', lazy: async () => ({ Component: (await import('./ecras/agricultor/EditorParcela')).NovaFazenda }) },
          { path: 'fazendas/:id/editar', lazy: async () => ({ Component: (await import('./ecras/agricultor/EditorFazenda')).EditorFazenda }) },
          { path: 'fazendas/parcela/:id', lazy: async () => ({ Component: (await import('./ecras/agricultor/EditorParcela')).EditorParcela }) },
          { path: 'localizacao', lazy: async () => ({ Component: (await import('./ecras/agricultor/Lavra')).Localizacao }) },
          { path: 'clima', lazy: async () => ({ Component: (await import('./ecras/agricultor/Seguro')).Clima }) },
          { path: 'simular', lazy: async () => ({ Component: (await import('./ecras/agricultor/Simular')).Simular }) },
          { path: 'propostas', lazy: async () => ({ Component: (await import('./ecras/agricultor/Seguro')).Propostas }) },
          { path: 'pagamento', lazy: async () => ({ Component: (await import('./ecras/agricultor/Seguro')).Pagamento }) },
          { path: 'apolices', lazy: async () => ({ Component: (await import('./ecras/agricultor/Seguro')).Apolices }) },
          { path: 'apolices/:id', lazy: async () => ({ Component: (await import('./ecras/agricultor/Seguro')).ApoliceDetalhe }) },
          { path: 'indemnizacoes', lazy: async () => ({ Component: (await import('./ecras/agricultor/Seguro')).Indemnizacoes }) },
          { path: 'problema', lazy: async () => ({ Component: (await import('./ecras/agricultor/Apoio')).Problema }) },
          { path: 'pedidos', lazy: async () => ({ Component: (await import('./ecras/agricultor/Apoio')).Pedidos }) },
          { path: 'notificacoes', lazy: async () => ({ Component: (await import('./ecras/agricultor/Notificacoes')).Notificacoes }) },
          { path: 'ajuda', lazy: async () => ({ Component: (await import('./ecras/agricultor/Apoio')).AjudaConta }) },
          { path: 'avisos', element: <Navigate to="/agricultor/notificacoes" replace /> },
        ] }],
      },
      {
        path: '/nossa',
        element: <Layout perfil="nossa" />,
        children: [{ errorElement: <ErroDaPagina />, children: [
          { index: true, lazy: async () => ({ Component: (await import('./ecras/nossa/Painel')).VisaoGeral }) },
          { path: 'agricultores', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).Agricultores }) },
          { path: 'provincias', lazy: async () => ({ Component: (await import('./ecras/nossa/Painel')).Distribuicao }) },
          { path: 'produtos', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).Produtos }) },
          { path: 'parametros', lazy: async () => ({ Component: (await import('./ecras/nossa/Regras')).RegrasAprovacoes }) },
          { path: 'risco', lazy: async () => ({ Component: (await import('./ecras/nossa/Risco')).Risco }) },
          { path: 'apolices', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).PropostasApolices }) },
          { path: 'cobrancas', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).Cobrancas }) },
          { path: 'pagamentos', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).Pagamentos }) },
          { path: 'clima', lazy: async () => ({ Component: (await import('./ecras/nossa/Dados')).HubDados }) },
          { path: 'eventos', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).Eventos }) },
          { path: 'casos', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).Casos }) },
          { path: 'casos/:id', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).CasoDetalhe }) },
          { path: 'missoes', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).Missoes }) },
          { path: 'missoes/nova', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).NovaMissao }) },
          { path: 'relatorios', lazy: async () => ({ Component: (await import('./ecras/nossa/Operacao')).RelatoriosEquipa }) },
          ...(DEMO_ACTIVA ? [{ path: 'demo', lazy: async () => ({ Component: (await import('./ecras/demo/Demo')).Demo }) }] : []),
        ] }],
      },
      {
        path: '/inspector',
        element: <Layout perfil="inspector" />,
        children: [{ errorElement: <ErroDaPagina />, children: [
          { index: true, lazy: async () => ({ Component: (await import('./ecras/inspector/Campo')).Inicio }) },
          { path: 'missoes', lazy: async () => ({ Component: (await import('./ecras/inspector/Campo')).Missoes }) },
          { path: 'missoes/:id/:passo?', lazy: async () => ({ Component: (await import('./ecras/inspector/Campo')).Missao }) },
          { path: 'sincronizacao', lazy: async () => ({ Component: (await import('./ecras/inspector/Campo')).Sincronizacao }) },
        ] }],
      },
      { path: '*', element: <NaoEncontrado /> },
    ],
  },
])

export function Aplicacao() {
  return <RouterProvider router={router} />
}
