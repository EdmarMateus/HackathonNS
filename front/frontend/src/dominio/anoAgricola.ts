/** Posição de uma data (AAAA-MM-DD) num ano que começa a 1 de Setembro, de 0 a 1, com doze meses da mesma largura. O fim inclui o próprio dia. */
export function posicaoNoAno(data: string, fim: boolean): number {
  const [ano, mes, dia] = data.slice(0, 10).split('-').map(Number)
  const diasDoMes = new Date(Date.UTC(ano, mes, 0)).getUTCDate()
  return ((mes + 3) % 12 + (dia - (fim ? 0 : 1)) / diasDoMes) / 12
}
