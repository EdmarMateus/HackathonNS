import { Icone, type NomeIcone } from './Icone'
import type { EstadoApolice, EstadoAvaliacaoFase, EstadoCaso, EstadoDecisao, EstadoIndemnizacao, Prioridade } from '../api/tipos'

export type Tom = 'chuva' | 'milho' | 'folha' | 'laterite' | 'neutro'

/** Estado sempre com texto + ícone, nunca só cor. */
export function EstadoBadge({ tom, icone, children }: { tom: Tom; icone: NomeIcone; children: React.ReactNode }) {
  return <span className={`badge badge-${tom}`}><Icone nome={icone} tamanho={16} />{children}</span>
}

type Def = [Tom, NomeIcone, string]

const APOLICE: Record<EstadoApolice, Def> = {
  Cotada: ['neutro', 'documento', 'Cotada'],
  AguardaPagamento: ['milho', 'relogio', 'A aguardar pagamento'],
  Activa: ['folha', 'escudo', 'Cobertura activa'],
  Recusada: ['laterite', 'cruz', 'Recusada'],
  Encerrada: ['neutro', 'certo', 'Encerrada'],
}
const FASE: Record<EstadoAvaliacaoFase, Def> = {
  EmObservacao: ['milho', 'relogio', 'Em observação'],
  Fechada: ['folha', 'certo', 'Fechada'],
  SuspensaDadosInsuficientes: ['laterite', 'pausa', 'Dados insuficientes'],
}
const INDEMNIZACAO: Record<EstadoIndemnizacao, Def> = {
  Calculada: ['milho', 'documento', 'Calculado, por autorizar'],
  Autorizada: ['chuva', 'certo', 'Autorizado, por pagar'],
  PagaSimulada: ['folha', 'moeda', 'Pago (simulação)'],
  SemDireito: ['neutro', 'cruz', 'Sem direito'],
  Suspensa: ['laterite', 'pausa', 'Suspenso'],
}
const DECISAO: Record<EstadoDecisao, Def> = {
  PorActivar: ['milho', 'relogio', 'Por activar'],
  Recusada: ['laterite', 'cruz', 'Recusada'],
  EmCurso: ['milho', 'relogio', 'Em observação'],
  Suspensa: ['laterite', 'pausa', 'Decisão suspensa'],
  ComIndemnizacao: ['folha', 'moeda', 'Com indemnização'],
  SemIndemnizacao: ['neutro', 'certo', 'Sem indemnização'],
}
const CASO: Record<EstadoCaso, Def> = {
  Aberto: ['milho', 'mensagem', 'Aberto'],
  EmAnalise: ['chuva', 'lupa', 'Em análise'],
  AguardaAgricultor: ['milho', 'relogio', 'Aguarda resposta'],
  Decidido: ['folha', 'certo', 'Decidido'],
  Fechado: ['neutro', 'certo', 'Fechado'],
}
const PRIORIDADE: Record<Prioridade, Def> = { Alta: ['laterite', 'aviso', 'Alta'], Media: ['milho', 'info', 'Média'], Baixa: ['neutro', 'info', 'Baixa'] }

const de = (d: Def | undefined, fallback: string) => {
  const [tom, icone, texto] = d ?? ['neutro', 'info', fallback]
  return <EstadoBadge tom={tom} icone={icone}>{texto}</EstadoBadge>
}

export const BadgeApolice = ({ estado }: { estado: EstadoApolice }) => de(APOLICE[estado], estado)
export const BadgeFase = ({ estado }: { estado: EstadoAvaliacaoFase }) => de(FASE[estado], estado)
export const BadgeIndemnizacao = ({ estado }: { estado: EstadoIndemnizacao }) => de(INDEMNIZACAO[estado], estado)
export const BadgeDecisao = ({ estado }: { estado: EstadoDecisao }) => de(DECISAO[estado], estado)
export const BadgeCaso = ({ estado }: { estado: EstadoCaso }) => de(CASO[estado], estado)
export const BadgePrioridade = ({ prioridade }: { prioridade: Prioridade }) => de(PRIORIDADE[prioridade], prioridade)
