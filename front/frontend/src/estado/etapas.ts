import { criarStore } from './store'

/** Etapas ainda fechadas da missão aberta, para o menu lateral não as oferecer. */
export const etapasStore = criarStore<{ missaoId: string; fechadas: string[] } | null>(null)
