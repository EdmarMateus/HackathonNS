import type { ParametrosProduto } from '../api/tipos'

/** Validação em linha dos parâmetros de um produto (ecrã de parâmetros e mock). */
export function validarParametros(p: ParametrosProduto): string[] {
  const e: string[] = []
  if (!(p.taxaPremio > 0 && p.taxaPremio < 0.5)) e.push('A taxa tem de estar entre 0% e 50%.')
  if (p.margemPercentual < 0 || p.margemPercentual > 1) e.push('A margem tem de estar entre 0% e 100%.')
  if (p.impostoPercentual < 0 || p.impostoPercentual > 0.5) e.push('O imposto tem de estar entre 0% e 50%.')
  if (p.capitalPorHectare <= 0) e.push('O capital por hectare tem de ser maior que zero.')
  if (p.prazoAdesaoDiasAposSementeira < 0) e.push('O prazo de adesão não pode ser negativo.')
  if (p.qualidadeMinimaDados < 0.5 || p.qualidadeMinimaDados > 1) e.push('A qualidade mínima de dados tem de estar entre 50% e 100%.')
  if (p.limiteAutorizacaoAutomatica < 0) e.push('O limite de autorização automática não pode ser negativo.')
  const pesos = p.fases.reduce((s, f) => s + f.pesoCapital, 0)
  if (Math.abs(pesos - 1) > 0.001) e.push(`Os pesos das fases têm de somar 100% (agora ${Math.round(pesos * 100)}%).`)
  p.fases.forEach((f) => {
    if (f.saidaMm >= f.gatilhoMm) e.push(`${f.nome}: a saída tem de ser menor que o gatilho.`)
    if (f.diaFim < f.diaInicio) e.push(`${f.nome}: o último dia tem de vir depois do primeiro.`)
  })
  return e
}
