const simples = (t: string) => t.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase()

/** Busca sem acentos nem maiúsculas: todas as palavras têm de aparecer em algum dos campos. */
export function contemTexto(texto: string, campos: (string | null | undefined)[]) {
  const alvo = simples(campos.filter(Boolean).join(' '))
  return simples(texto).split(/\s+/).filter(Boolean).every((p) => alvo.includes(p))
}
