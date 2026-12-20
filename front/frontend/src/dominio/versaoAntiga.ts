/**
 * Depois de uma publicação, uma página já aberta ainda pede os ficheiros da versão anterior, que deixaram de existir.
 * Recarregar traz a versão nova; o registo por ficheiro impede que a página fique a recarregar sem fim.
 */
const CHAVE = 'cadelabs.recarregou'
const INTERVALO_MS = 60_000

/** O browser não conseguiu carregar uma parte da aplicação (mensagens do Chrome, Firefox e Safari, e do Vite para o CSS). */
export function falhouFicheiro(erro: unknown): boolean {
  const m = erro instanceof Error ? erro.message : ''
  return /dynamically imported module|importing a module script failed|valid javascript mime type|unable to preload css/i.test(m)
}

/** Verdadeiro uma vez por minuto para o mesmo ficheiro. Sem armazenamento não há como travar a repetição: não recarrega. */
export function podeRecarregar(erro: unknown, armazem: Pick<Storage, 'getItem' | 'setItem'> | null, agora = Date.now()): boolean {
  if (!armazem || !falhouFicheiro(erro)) return false
  const ficheiro = (erro as Error).message
  try {
    const antes = JSON.parse(armazem.getItem(CHAVE) ?? 'null') as { ficheiro: string; em: number } | null
    if (antes?.ficheiro === ficheiro && agora - antes.em < INTERVALO_MS) return false
    armazem.setItem(CHAVE, JSON.stringify({ ficheiro, em: agora }))
    return true
  } catch { return false }
}
