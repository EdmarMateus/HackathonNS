import type * as T from './tipos'

type O = { signal?: AbortSignal }

/**
 * Interface única que os ecrãs usam. Implementada pelo client real (client.ts)
 * e pelo adaptador mock (mock/). `disponivel` diz se a função existe no servidor
 * actual, para os ecrãs explicarem "ainda não disponível" em vez de mostrar vazio.
 */
export interface Api {
  readonly origem: 'servidor' | 'mock'
  disponivel(funcao: FuncaoOpcional): boolean

  provincias(o?: O): Promise<T.Opcao[]>
  culturas(o?: O): Promise<T.Opcao[]>
  estacoes(o?: O): Promise<T.Estacao[]>
  produtos(o?: O): Promise<T.Produto[]>

  agricultores(o?: O): Promise<T.Agricultor[]>
  agricultor(id: T.Guid, o?: O): Promise<T.Agricultor>
  criarAgricultor(c: T.CriarAgricultor): Promise<T.Agricultor>
  fazendas(agricultorId?: T.Guid, o?: O): Promise<T.Fazenda[]>
  criarFazenda(c: T.CriarFazenda): Promise<T.Fazenda>
  parcelas(fazendaId?: T.Guid, o?: O): Promise<T.Parcela[]>
  criarParcela(c: T.CriarParcela): Promise<T.Parcela>

  cotar(p: T.PedidoCotacao, o?: O): Promise<T.Cotacao>
  apolices(agricultorId?: T.Guid, o?: O): Promise<T.Apolice[]>
  apolice(id: T.Guid, o?: O): Promise<T.Apolice>
  criarApolice(p: T.PedidoCotacao): Promise<T.Apolice>
  pagarPremio(apoliceId: T.Guid): Promise<T.Apolice>
  explicacao(apoliceId: T.Guid, o?: O): Promise<T.Explicacao>
  pagarIndemnizacao(apoliceId: T.Guid): Promise<T.Indemnizacao>

  eventos(limite?: number, o?: O): Promise<T.Evento[]>
  chuvaInamet(c: T.ChuvaInamet): Promise<T.Ingestao>
  alertaGgpen(a: T.AlertaGgpen): Promise<T.Alerta>
  notificacoes(agricultorId: T.Guid, desde?: string, o?: O): Promise<T.Notificacao[]>
  marcarLida(id: T.Guid): Promise<T.Notificacao>
  painel(o?: O): Promise<T.PainelResumo>

  criarCenario(c: T.CenarioDemo, variante?: T.VarianteRecusa): Promise<T.DemoCenario>
  avancarCenario(c: T.CenarioDemo): Promise<T.DemoAvancar>
  limparDemo(): Promise<T.DemoRemocao>
  carteiraFicticia(): Promise<{ apolicesCriadas: number }>

  // Contrato proposto (o servidor devolve vazio enquanto não existir)
  casos(f?: T.FiltroCasos, o?: O): Promise<T.Caso[]>
  caso(id: T.Guid, o?: O): Promise<T.Caso | null>
  criarCaso(c: T.CriarCaso): Promise<T.Caso>
  mensagemCaso(id: T.Guid, texto: string, autor: T.MensagemCaso['autor'], visivelAgricultor: boolean): Promise<T.Caso>
  decidirCaso(id: T.Guid, codigo: string, motivo: string | null): Promise<T.Caso>
  indemnizacoes(o?: O): Promise<T.IndemnizacaoDetalhe[]>
  autorizarIndemnizacao(id: T.Guid): Promise<T.IndemnizacaoDetalhe>
  suspenderIndemnizacao(id: T.Guid, motivo: string): Promise<T.IndemnizacaoDetalhe>
  pagarIndemnizacaoPorId(id: T.Guid): Promise<T.IndemnizacaoDetalhe>
  versoesProduto(produtoId: T.Guid, o?: O): Promise<T.VersaoProduto[]>
  simularImpacto(produtoId: T.Guid, p: T.ParametrosProduto, o?: O): Promise<T.ImpactoParametros | null>
  publicarVersao(produtoId: T.Guid, p: T.ParametrosProduto, motivo: string): Promise<T.VersaoProduto>
  auditoria(o?: O): Promise<T.RegistoAuditoria[]>
  missoes(o?: O): Promise<T.Missao[]>
  missao(id: T.Guid, o?: O): Promise<T.Missao | null>
  enviarRelatorio(id: T.Guid, r: T.RelatorioTecnico): Promise<T.Missao>
  formulas(o?: O): Promise<T.Formula[]>
}

export type FuncaoOpcional = 'casos' | 'indemnizacoes' | 'parametros' | 'auditoria' | 'missoes' | 'cenarioC' | 'carteira'
