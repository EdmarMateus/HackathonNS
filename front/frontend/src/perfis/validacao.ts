/** Validação dos formulários de entrada (pura, testada em validacao.test.ts). Mensagens em PT-AO. */
import type { ApiErro } from '../api/erros'

export const MIN_PALAVRA_PASSE = 10
export const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/
export const CAMPOS_REGISTO = ['nomeCompleto', 'email', 'palavraPasse', 'nif', 'telefone'] as const
export type CampoRegisto = (typeof CAMPOS_REGISTO)[number]
export type Erros = Partial<Record<string, string>>

export function validarRegisto(f: Record<CampoRegisto, string>): Erros {
  const tel = f.telefone.replace(/[\s()+-]/g, '')
  return {
    nomeCompleto: f.nomeCompleto.trim().length < 2 ? 'Escreva o seu nome completo.' : undefined,
    email: !f.email.trim() ? 'Escreva o seu email.' : !EMAIL.test(f.email.trim()) ? 'O email não parece válido (ex.: nome@exemplo.ao).' : undefined,
    palavraPasse: f.palavraPasse.length < MIN_PALAVRA_PASSE ? `A palavra-passe precisa de pelo menos ${MIN_PALAVRA_PASSE} caracteres (tem ${f.palavraPasse.length}).`
      : f.palavraPasse.trim().toLowerCase() === f.email.trim().toLowerCase() ? 'A palavra-passe não pode ser igual ao email.' : undefined,
    nif: !f.nif.trim() ? 'Escreva o NIF.' : !/^[0-9A-Za-z]{1,20}$/.test(f.nif.trim()) ? 'O NIF só pode ter letras e números, sem espaços (máx. 20).' : undefined,
    telefone: tel && !/^\d{9,15}$/.test(tel) ? 'O telefone deve ter 9 dígitos (ex.: 923 000 000).' : undefined,
  }
}

/** Converte ProblemDetails.errors (chaves "Nif", "nif", "$.email"…) para os campos do formulário, em PT-AO. */
export function errosDoServidor(e: Pick<ApiErro, 'erros'>, campos: readonly string[]): Erros {
  const r: Erros = {}
  for (const [chave, msgs] of Object.entries(e.erros ?? {})) {
    const nome = chave.replace(/^\$\./, '')
    const campo = campos.find((c) => c.toLowerCase() === nome.toLowerCase())
    if (!campo) continue
    const m = (msgs ?? []).join(' ')
    r[campo] = /is required/i.test(m) ? 'Campo obrigatório.' : /not a valid|could not be converted/i.test(m) ? 'Valor inválido.' : m
  }
  return r
}
