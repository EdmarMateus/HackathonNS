/** Escala de um eixo que começa em zero: 3 a 5 intervalos com passo redondo (1, 2, 2,5 ou 5 × 10ⁿ). */
export function escalaDoEixo(maior: number): { maximo: number; marcas: number[] } {
  const alvo = maior > 0 ? maior : 1
  const base = 10 ** Math.floor(Math.log10(alvo / 4))
  const passo = [1, 2, 2.5, 5, 10].map((m) => m * base).find((p) => alvo / p <= 5 + 1e-9)!
  const n = Math.ceil(alvo / passo - 1e-9)
  return { maximo: n * passo, marcas: Array.from({ length: n + 1 }, (_, i) => i * passo) }
}
