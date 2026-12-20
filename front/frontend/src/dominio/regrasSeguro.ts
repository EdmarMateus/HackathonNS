/**
 * Regras comerciais do ecrã "Preço e cobertura": temas, textos e contas de exemplo.
 * Os valores vêm sempre da API; aqui só está a forma de os mostrar. O backend repete todas as validações.
 */
import type { RegraSeguroResponse } from '../api/openapi-tipos'
import { arredondar } from './formato'

export type Tema = 'premio' | 'indemnizacao' | 'capital' | 'geral'
export type Regra = { codigo: string; rotulo: string; ajuda: string; unidade: string; interruptor?: boolean }
export type Grupo = { titulo: string; texto: string; regras: Regra[] }
export type Valores = Record<string, number>

export const GRAUS = [{ grau: 1, nome: 'Ligeira' }, { grau: 2, nome: 'Moderada' }, { grau: 3, nome: 'Severa' }] as const
export const codigoNivel = (tipo: 'SECA' | 'EXCESSO', grau: number, campo: 'LIMITE' | 'INDEMNIZACAO') => `${tipo}_${grau}_${campo}_PCT`

export const GRUPOS: Record<Tema, Grupo[]> = {
  premio: [
    {
      titulo: 'Encargos e margem', texto: 'O que se junta ao custo do risco para chegar ao preço final. São percentagens do prémio, não do capital.',
      regras: [
        { codigo: 'ENCARGO_GESTAO_PCT', rotulo: 'Gestão', ajuda: 'Custos de administrar o seguro.', unidade: '% do prémio' },
        { codigo: 'ENCARGO_DISTRIBUICAO_PCT', rotulo: 'Distribuição', ajuda: 'Comissões e custos de venda.', unidade: '% do prémio' },
        { codigo: 'ENCARGO_MARGEM_PCT', rotulo: 'Margem da seguradora', ajuda: 'Lucro esperado.', unidade: '% do prémio' },
        { codigo: 'IMPOSTOS_PCT', rotulo: 'Impostos e taxas', ajuda: 'Somam-se no fim, conforme a lei.', unidade: '% do prémio' },
      ],
    },
    {
      titulo: 'Margem de segurança', texto: 'Protege a NOSSA nos anos piores do que a média. Quanto maior o valor, mais caro fica o seguro nas zonas de chuva irregular.',
      regras: [
        { codigo: 'LAMBDA_PADRAO', rotulo: 'Com muitos anos de dados', ajuda: 'Peso dado à variação entre anos (λ).', unidade: 'λ' },
        { codigo: 'LAMBDA_PRUDENTE', rotulo: 'Com poucos anos ou satélite', ajuda: 'Deve ser igual ou maior, porque há menos certeza.', unidade: 'λ' },
        { codigo: 'LAMBDA_ANOS_MIN', rotulo: 'O que conta como muitos anos', ajuda: 'Abaixo disto usa-se o valor prudente.', unidade: 'anos' },
      ],
    },
    {
      titulo: 'Limites do preço', texto: 'O mínimo que se cobra e o ponto a partir do qual não se vende nas condições normais.',
      regras: [
        { codigo: 'PREMIO_MINIMO_AOA', rotulo: 'Prémio mínimo', ajuda: 'Cobra-se este valor quando a conta dá menos.', unidade: 'Kz' },
        { codigo: 'TAXA_COMERCIAL_MAX_PCT', rotulo: 'Taxa máxima', ajuda: 'Acima disto só se propõem alternativas mais baratas.', unidade: '% do capital' },
      ],
    },
  ],
  indemnizacao: [
    {
      titulo: 'Aprovação e pagamento', texto: 'O que acontece depois de um evento ser confirmado.',
      regras: [
        { codigo: 'APROVACAO_AUTOMATICA_LIMIAR_AOA', rotulo: 'Aprovação automática até', ajuda: 'Acima deste valor, decide uma pessoa da NOSSA.', unidade: 'Kz' },
        { codigo: 'PAGAMENTO_PRAZO_DIAS_UTEIS', rotulo: 'Prazo para pagar', ajuda: 'Conta a partir da aprovação.', unidade: 'dias úteis' },
      ],
    },
  ],
  capital: [
    {
      titulo: 'Custo de produção por hectare', texto: 'Dá o capital seguro: área segurada × custo por hectare. Subir o custo sobe o capital, o prémio e a indemnização.',
      regras: [
        { codigo: 'CUSTO_PRODUCAO_MILHO_HA', rotulo: 'Milho', ajuda: '', unidade: 'Kz por ha' },
        { codigo: 'CUSTO_PRODUCAO_FEIJAO_HA', rotulo: 'Feijão', ajuda: '', unidade: 'Kz por ha' },
        { codigo: 'CUSTO_PRODUCAO_BATATADOCE_HA', rotulo: 'Batata-doce', ajuda: '', unidade: 'Kz por ha' },
      ],
    },
    {
      titulo: 'Capital por apólice', texto: 'O intervalo aceite em cada seguro.',
      regras: [
        { codigo: 'CAPITAL_MIN_AOA', rotulo: 'Capital mínimo', ajuda: '', unidade: 'Kz' },
        { codigo: 'CAPITAL_MAX_AOA', rotulo: 'Capital máximo', ajuda: '', unidade: 'Kz' },
      ],
    },
    {
      titulo: 'Exposição total da NOSSA', texto: 'Evita que uma só seca atinja demasiado capital ao mesmo tempo. Chegado o limite, deixa de se vender ali nesse período, incluindo cotações ainda por emitir.',
      regras: [
        { codigo: 'ACUMULACAO_CELULA_MAX_AOA', rotulo: 'Por zona', ajuda: 'Uma zona tem cerca de 5 × 5 km.', unidade: 'Kz' },
        { codigo: 'ACUMULACAO_REGIAO_MAX_AOA', rotulo: 'Por província', ajuda: '', unidade: 'Kz' },
      ],
    },
  ],
  geral: [
    {
      titulo: 'Venda', texto: 'Quando se pode comprar e durante quanto tempo vale uma cotação.',
      regras: [
        { codigo: 'VENDA_FECHO_DIAS', rotulo: 'Fecho da venda', ajuda: 'Dias antes do início da cobertura.', unidade: 'dias' },
        { codigo: 'COTACAO_VALIDADE_DIAS', rotulo: 'Validade da cotação', ajuda: 'Durante este tempo o preço não muda.', unidade: 'dias' },
        { codigo: 'VENDA_SUSPENSA', rotulo: 'Suspender as vendas', ajuda: 'Por exemplo, com uma previsão de época muito má. Também trava as cotações ainda por emitir.', unidade: '', interruptor: true },
      ],
    },
    {
      titulo: 'Parcela', texto: 'A área declarada pelo agricultor compara-se com a área desenhada no mapa.',
      regras: [
        { codigo: 'AREA_TOLERANCIA_PCT', rotulo: 'Diferença de área aceite', ajuda: 'Quanto a área declarada pode passar a do mapa.', unidade: '%' },
      ],
    },
  ],
}

const NIVEIS: Regra[] = (['SECA', 'EXCESSO'] as const).flatMap((t) => GRAUS.flatMap(({ grau, nome }) => {
  const evento = t === 'SECA' ? `Seca ${nome.toLowerCase()}` : `Excesso de chuva, nível ${grau}`
  return [
    { codigo: codigoNivel(t, grau, 'LIMITE'), rotulo: `${evento}: limite`, ajuda: '', unidade: '% da normal' },
    { codigo: codigoNivel(t, grau, 'INDEMNIZACAO'), rotulo: `${evento}: paga`, ajuda: '', unidade: '% do capital' },
  ]
}))

export const REGRAS_DO_TEMA: Record<Tema, Regra[]> = {
  premio: GRUPOS.premio.flatMap((g) => g.regras),
  indemnizacao: [...NIVEIS, ...GRUPOS.indemnizacao.flatMap((g) => g.regras)],
  capital: GRUPOS.capital.flatMap((g) => g.regras),
  geral: GRUPOS.geral.flatMap((g) => g.regras),
}
export const TODAS: Regra[] = Object.values(REGRAS_DO_TEMA).flat()

/** 250000 → "250 000"; 0.3 → "0,3". Sem arredondar: é o valor que se vai editar. */
export function escrever(n: number) {
  const [i, d] = String(n).split('.')
  return i.replace(/\B(?=(\d{3})+(?!\d))/g, ' ') + (d ? `,${d}` : '')
}

/** Lê o que a pessoa escreveu; nulo se não for um número. Em kwanzas, "5.000" são cinco mil. */
export function ler(texto: string, unidade = ''): number | null {
  let t = texto.replace(/\s/g, '')
  if (unidade.startsWith('Kz') && /^\d{1,3}(\.\d{3})+(,\d+)?$/.test(t)) t = t.replaceAll('.', '')
  t = t.replace(',', '.')
  return /^\d+(\.\d+)?$/.test(t) ? Number(t) : null
}

const INTEIRAS = ['dias', 'dias úteis', 'anos']

/** Erro de um campo sozinho, ou nulo. */
export function erroDoCampo(texto: string, regra: Regra, r: Pick<RegraSeguroResponse, 'valorMin' | 'valorMax'>): string | null {
  const n = ler(texto, regra.unidade)
  if (n === null) return 'Escreva um número.'
  if (INTEIRAS.includes(regra.unidade) && !Number.isInteger(n)) return 'Use um número inteiro.'
  if (r.valorMin != null && n < r.valorMin) return `O mínimo é ${escrever(r.valorMin)}.`
  if (r.valorMax != null && n > r.valorMax) return `O máximo é ${escrever(r.valorMax)}.`
  return null
}

/** Combinações impossíveis, por tema (as mesmas do backend). */
export function errosDoConjunto(v: Valores): { tema: Tema; texto: string }[] {
  const e: { tema: Tema; texto: string }[] = []
  if (v.ENCARGO_GESTAO_PCT + v.ENCARGO_DISTRIBUICAO_PCT + v.ENCARGO_MARGEM_PCT >= 100) e.push({ tema: 'premio', texto: 'A soma de gestão, distribuição e margem tem de ficar abaixo de 100 %.' })
  if (v.LAMBDA_PRUDENTE < v.LAMBDA_PADRAO) e.push({ tema: 'premio', texto: 'A margem de segurança com poucos dados não pode ser menor do que a normal.' })
  if (v.CAPITAL_MIN_AOA > v.CAPITAL_MAX_AOA) e.push({ tema: 'capital', texto: 'O capital máximo não pode ser menor do que o mínimo.' })
  if (v.ACUMULACAO_CELULA_MAX_AOA > v.ACUMULACAO_REGIAO_MAX_AOA) e.push({ tema: 'capital', texto: 'O limite por zona não pode passar o limite por província.' })
  const n = (t: 'SECA' | 'EXCESSO', g: number, c: 'LIMITE' | 'INDEMNIZACAO') => v[codigoNivel(t, g, c)]
  for (const g of [1, 2]) {
    if (n('SECA', g + 1, 'LIMITE') >= n('SECA', g, 'LIMITE')) e.push({ tema: 'indemnizacao', texto: `Seca: o limite do nível ${g + 1} tem de ser menor do que o do nível ${g}.` })
    if (n('EXCESSO', g + 1, 'LIMITE') <= n('EXCESSO', g, 'LIMITE')) e.push({ tema: 'indemnizacao', texto: `Excesso de chuva: o limite do nível ${g + 1} tem de ser maior do que o do nível ${g}.` })
    for (const t of ['SECA', 'EXCESSO'] as const)
      if (n(t, g + 1, 'INDEMNIZACAO') < n(t, g, 'INDEMNIZACAO')) e.push({ tema: 'indemnizacao', texto: `${t === 'SECA' ? 'Seca' : 'Excesso de chuva'}: o nível ${g + 1} não pode pagar menos do que o nível ${g}.` })
  }
  return e
}

/** Zonas inventadas só para mostrar o efeito das regras (perda esperada e desvio-padrão, em fracção do capital). */
export const ZONAS = {
  baixo: { nome: 'Risco baixo', perda: 0.02, desvio: 0.07 },
  medio: { nome: 'Risco médio', perda: 0.04, desvio: 0.12 },
  alto: { nome: 'Risco alto', perda: 0.06, desvio: 0.17 },
} as const
export type Zona = keyof typeof ZONAS
export const CAPITAL_EXEMPLO = 1_000_000

/** A conta do Anexo A.3 (a mesma do PremioCalculator), para o exemplo mudar enquanto se escreve. */
export function exemploPremio(capital: number, zona: Zona, v: Valores) {
  const { perda, desvio } = ZONAS[zona]
  const puro = capital * perda
  const risco = capital * (perda + v.LAMBDA_PADRAO * desvio)
  const comercial = risco / (1 - (v.ENCARGO_GESTAO_PCT + v.ENCARGO_DISTRIBUICAO_PCT + v.ENCARGO_MARGEM_PCT) / 100)
  const impostos = arredondar(arredondar(comercial) * v.IMPOSTOS_PCT / 100)
  const total = arredondar(comercial) + impostos
  const taxa = comercial / capital * 100
  return {
    puro: arredondar(puro), seguranca: arredondar(risco - puro), gestao: arredondar(comercial * v.ENCARGO_GESTAO_PCT / 100),
    distribuicao: arredondar(comercial * v.ENCARGO_DISTRIBUICAO_PCT / 100), margem: arredondar(comercial * v.ENCARGO_MARGEM_PCT / 100), impostos,
    aPagar: Math.max(total, v.PREMIO_MINIMO_AOA), minimoAplicado: total < v.PREMIO_MINIMO_AOA, taxa, vende: taxa <= v.TAXA_COMERCIAL_MAX_PCT,
  }
}
