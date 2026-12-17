/**
 * Ferramentas de demonstração (/demo/*): só com VITE_DEMO=1. Por omissão desligadas, por isso a build de produção
 * (https://cadelabs.vercel.app) nunca as mostra. O backend ainda exige o Gestor (PodeConfigurar).
 */
export const DEMO_ACTIVA = import.meta.env.VITE_DEMO === '1'
