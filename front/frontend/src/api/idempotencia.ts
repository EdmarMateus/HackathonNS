/**
 * Idempotency-Key (docs/front/paineis.md, "Convenções novas"): 8–200 caracteres [A-Za-z0-9-_:.].
 * Uma chave por acção do utilizador; os reenvios (rede, fila offline) usam a MESMA chave.
 * O servidor guarda-a 7 dias por método+caminho+pessoa; outro corpo com a mesma chave → 409 IDEMPOTENCY_CONFLICT.
 */

const FORMATO = /^[A-Za-z0-9\-_:.]{8,200}$/

function aleatorio() {
  // randomUUID só existe em contextos seguros (https/localhost); fora deles, 16 bytes aleatórios.
  if ((crypto as Partial<Crypto>).randomUUID) return crypto.randomUUID()
  const b = new Uint8Array(16)
  crypto.getRandomValues(b)
  return Array.from(b, (x) => x.toString(16).padStart(2, '0')).join('')
}

/** Nova chave para uma acção (ex.: novaChaveIdempotencia('checkin')). Guardar e reutilizar nos reenvios. */
export function novaChaveIdempotencia(accao: string) {
  const prefixo = accao.replace(/[^A-Za-z0-9\-_.]/g, '').slice(0, 40) || 'accao'
  return `${prefixo}:${aleatorio()}`
}

export function chaveValida(chave: string) {
  return FORMATO.test(chave)
}
