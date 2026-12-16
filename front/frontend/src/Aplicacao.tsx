import { createBrowserRouter, Link, Outlet, RouterProvider } from 'react-router'
import { Faixas, Toasts } from './componentes/Global'
import { Entrada } from './perfis/Entrada'
import { LayoutAgricultor, LayoutTrabalho } from './perfis/Layouts'
import { Inicio } from './perfis/agricultor/Inicio'
import { Fazendas } from './perfis/agricultor/Fazendas'
import { Localizacao } from './perfis/agricultor/Localizacao'
import { Simular } from './perfis/agricultor/Simular'
import { Contratar, Pagar, Pagamentos } from './perfis/agricultor/Contratar'
import { ApoliceDetalhe, Apolices } from './perfis/agricultor/Apolices'
import { Clima } from './perfis/agricultor/Clima'
import { Indemnizacoes } from './perfis/agricultor/Indemnizacoes'
import { Ajuda, Avisos, PedidosVisitas, Problema } from './perfis/agricultor/Apoio'
import { VisaoGeral } from './perfis/nossa/VisaoGeral'
import { ClimaDados, Eventos } from './perfis/nossa/Eventos'
import { CasoDetalhe, Casos, Indemnizacoes as IndemnizacoesNossa } from './perfis/nossa/Casos'
import { Agricultores, Apolices as ApolicesNossa, Auditoria, Provincias } from './perfis/nossa/Carteira'
import { Parametros } from './perfis/nossa/Parametros'
import { Cobrancas, MissoesNossa, PagamentosNossa, ProdutosNossa, RelatoriosNossa } from './perfis/nossa/Operacao'
import { MissaoDetalhe, Missoes } from './perfis/inspector/Inspector'

function Raiz() {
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
  return <main id="conteudo" className="principal pilha"><h1>Esta página não existe</h1><p><Link to="/">Voltar à entrada</Link></p></main>
}

const router = createBrowserRouter([
  {
    element: <Raiz />,
    children: [
      { path: '/', element: <Entrada /> },
      {
        path: '/agricultor',
        element: <LayoutAgricultor />,
        children: [
          { index: true, element: <Inicio /> },
          { path: 'fazendas', element: <Fazendas /> },
          { path: 'localizacao', element: <Localizacao /> },
          { path: 'simular', element: <Simular /> },
          { path: 'contratar', element: <Contratar /> },
          { path: 'pagamento', element: <Pagamentos /> },
          { path: 'pagar/:id', element: <Pagar /> },
          { path: 'apolices', element: <Apolices /> },
          { path: 'apolices/:id', element: <ApoliceDetalhe /> },
          { path: 'clima', element: <Clima /> },
          { path: 'indemnizacoes', element: <Indemnizacoes /> },
          { path: 'problema', element: <Problema /> },
          { path: 'pedidos', element: <PedidosVisitas /> },
          { path: 'avisos', element: <Avisos /> },
          { path: 'ajuda', element: <Ajuda /> },
        ],
      },
      {
        path: '/nossa',
        element: <LayoutTrabalho perfil="nossa" />,
        children: [
          { index: true, element: <VisaoGeral /> },
          { path: 'eventos', element: <Eventos /> },
          { path: 'clima', element: <ClimaDados /> },
          { path: 'casos', element: <Casos /> },
          { path: 'casos/:id', element: <CasoDetalhe /> },
          { path: 'indemnizacoes', element: <IndemnizacoesNossa /> },
          { path: 'cobrancas', element: <Cobrancas /> },
          { path: 'pagamentos', element: <PagamentosNossa /> },
          { path: 'apolices', element: <ApolicesNossa /> },
          { path: 'agricultores', element: <Agricultores /> },
          { path: 'produtos', element: <ProdutosNossa /> },
          { path: 'parametros', element: <Parametros /> },
          { path: 'provincias', element: <Provincias /> },
          { path: 'auditoria', element: <Auditoria /> },
          { path: 'missoes', element: <MissoesNossa /> },
          { path: 'relatorios', element: <RelatoriosNossa /> },
        ],
      },
      {
        path: '/inspector',
        element: <LayoutTrabalho perfil="inspector" />,
        children: [
          { index: true, element: <Missoes /> },
          { path: 'missoes/:id', element: <MissaoDetalhe /> },
        ],
      },
      { path: '*', element: <NaoEncontrado /> },
    ],
  },
])

export function Aplicacao() {
  return <RouterProvider router={router} />
}
