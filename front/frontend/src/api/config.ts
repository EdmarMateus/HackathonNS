/**
 * Configuração da ligação à API, lida só de variáveis de ambiente (Vite: VITE_*).
 * Nenhum URL fixo no código: cada front da Vercel define VITE_API_URL
 * (dev → cadelabs-api-dev, main → cadelabs-api-prod). Ver .env.example.
 *
 * Sem VITE_API_URL o build não parte: a app usa a mesma origem ('' → caminhos relativos,
 * útil com o proxy do `npm run dev`) e mostra que a API não está configurada.
 */
const bruto = (import.meta.env.VITE_API_URL ?? '').trim()

/** Base da API sem barra final ('' = mesma origem). */
export const BASE_URL = bruto.replace(/\/+$/, '')

/** true quando há um URL de API explícito. */
export const API_CONFIGURADA = BASE_URL !== ''

/** Build de produção (Vercel, ambos os ramos). Usado para esconder ferramentas de protótipo. */
export const EH_BUILD_PRODUCAO = import.meta.env.PROD
