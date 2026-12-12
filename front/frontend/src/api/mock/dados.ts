import type { Estacao, Opcao, ParametrosProduto, Produto, Provincia } from '../tipos'

export const PROVINCIAS: Opcao[] = [
  ['Bengo', 'Bengo'], ['Benguela', 'Benguela'], ['Bie', 'Bié'], ['Cabinda', 'Cabinda'], ['Cuando', 'Cuando'], ['CuanzaNorte', 'Cuanza Norte'],
  ['CuanzaSul', 'Cuanza Sul'], ['Cubango', 'Cubango'], ['Cunene', 'Cunene'], ['Huambo', 'Huambo'], ['Huila', 'Huíla'], ['IcoloEBengo', 'Icolo e Bengo'],
  ['Luanda', 'Luanda'], ['LundaNorte', 'Lunda Norte'], ['LundaSul', 'Lunda Sul'], ['Malanje', 'Malanje'], ['Moxico', 'Moxico'], ['MoxicoLeste', 'Moxico Leste'],
  ['Namibe', 'Namibe'], ['Uige', 'Uíge'], ['Zaire', 'Zaire'],
].map(([codigo, nome]) => ({ codigo, nome }))

export const CULTURAS: Opcao[] = [
  ['Amendoim', 'Amendoim'], ['Arroz', 'Arroz'], ['BatataDoce', 'Batata-doce'], ['Feijao', 'Feijão'], ['Mandioca', 'Mandioca'],
  ['Massambala', 'Massambala'], ['Massango', 'Massango'], ['Milho', 'Milho'], ['Soja', 'Soja'],
].map(([codigo, nome]) => ({ codigo, nome }))

export const nomeProvincia = (p: Provincia) => PROVINCIAS.find((x) => x.codigo === p)?.nome ?? p
export const nomeCultura = (c: string) => CULTURAS.find((x) => x.codigo === c)?.nome ?? c

/** As mesmas 5 estações do seed do back (DadosReferenciaSeeder). */
export const ESTACOES: Estacao[] = ([
  ['e-lubango', 'INAMET Lubango', 'Huila', -14.9177, 13.4925],
  ['e-huambo', 'INAMET Huambo', 'Huambo', -12.7761, 15.7392],
  ['e-benguela', 'INAMET Benguela', 'Benguela', -12.5763, 13.4055],
  ['e-sumbe', 'INAMET Sumbe', 'CuanzaSul', -11.2061, 13.8437],
  ['e-malanje', 'INAMET Malanje', 'Malanje', -9.5402, 16.341],
] as const).map(([id, nome, provincia, latitude, longitude]) => ({ id, nome, provincia, provinciaNome: nomeProvincia(provincia), latitude, longitude, fonte: 'Inamet' as const }))

/** Parâmetros da versão 1 do produto de milho (iguais ao seed do back). */
export const PARAMETROS_MILHO_V1: ParametrosProduto = {
  taxaPremio: 0.042,
  margemPercentual: 0.28,
  impostoPercentual: 0.03,
  capitalPorHectare: 250_000,
  prazoAdesaoDiasAposSementeira: 15,
  qualidadeMinimaDados: 0.8,
  limiteAutorizacaoAutomatica: 250_000,
  fases: [
    { nome: 'Fase 1 · Estabelecimento', diaInicio: 0, diaFim: 29, pesoCapital: 0.4, gatilhoMm: 60, saidaMm: 20 },
    { nome: 'Fase 2 · Floração', diaInicio: 30, diaFim: 59, pesoCapital: 0.6, gatilhoMm: 90, saidaMm: 30 },
  ],
}

export function produtoDeParametros(p: ParametrosProduto): Produto {
  return {
    id: 'p-milho', nome: 'Milho de sequeiro · seca', cultura: 'Milho', culturaNome: 'Milho',
    taxaPremio: p.taxaPremio, margemPercentual: p.margemPercentual, impostoPercentual: p.impostoPercentual,
    capitalPorHectare: p.capitalPorHectare, prazoAdesaoDiasAposSementeira: p.prazoAdesaoDiasAposSementeira, activo: true,
    fases: p.fases.map((f, i) => ({ id: `f-milho-${i + 1}`, ...f })),
  }
}

/** Roteiros de chuva do back (RoteirosChuva), 30 dias cada. */
export const ROTEIRO_FASE1 = [0, 0, 5, 12, 0, 0, 3, 0, 8, 0, 0, 6, 0, 0, 10, 0, 0, 4, 0, 0, 7, 0, 0, 9, 0, 0, 0, 6, 0, 4]
export const ROTEIRO_FASE2_A = [0, 0, 0, 3, 0, 0, 0, 0, 6, 0, 0, 0, 2, 0, 0, 0, 9, 0, 0, 0, 0, 4, 0, 0, 0, 12, 0, 0, 8, 0]
export const ROTEIRO_FASE2_B = [6, 0, 9, 0, 4, 12, 0, 0, 7, 3, 0, 10, 0, 5, 0, 8, 0, 0, 11, 2, 0, 6, 9, 0, 4, 0, 7, 0, 5, 4]
/** Cenário C (só front/mock): a estação falha 11 dos 30 dias da floração → 19/30 = 63% < 80% → suspensa. `null` = sem leitura. */
export const ROTEIRO_FASE2_C: (number | null)[] = [2, null, 0, null, 5, 0, null, 0, 3, null, 0, null, 6, 0, null, 0, null, 4, 0, null, null, 0, 7, null, 0, 2, null, 0, 3, 1]
