/**
 * Telas que já existem no protótipo mobile do agricultor.
 * Os outros perfis serão adicionados sem alterar este fluxo.
 */
export type Screen = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9

export type Language = 'PT' | 'EN'
export type PaymentStatus = 'pending' | 'done' | 'failed'

export type FormState = {
  name: string
  bi: string
  phone: string
  province: string
  municipality: string
  complaint: string
}

export type Coverage = {
  title: string
  payout: string
  tone: 'orange' | 'green' | 'blue'
}
