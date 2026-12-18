/**
 * Configuração da ligação à API, lida só de variáveis de ambiente (Vite: VITE_*).
 * A Vercel define VITE_API_URL por ambiente (dev → API dev, main → API prod).
 * Em desenvolvimento local sem URL explícito, usa caminhos relativos encaminhados pelo proxy do Vite.
 *
 * Sem VITE_API_URL o build não parte: a app usa a mesma origem ('' → caminhos relativos,
 * útil com o proxy do `npm run dev`).
 */
// Em desenvolvimento local, a origem fica vazia para passar pelo proxy do Vite
// (evita CORS). O destino padrão do proxy é a API dev publicada; pode ser trocado
// por uma API local via API_PROXY_ALVO. Em produção, VITE_API_URL é explícita.
const bruto = (import.meta.env.VITE_API_URL ?? '').trim()

/** Base da API sem barra final ('' = mesma origem). */
export const BASE_URL = bruto.replace(/\/+$/, '')

/** true quando há um URL de API explícito. */
export const API_CONFIGURADA = BASE_URL !== ''

/** Build de produção (Vercel, ambos os ramos). Usado para esconder ferramentas de protótipo. */
export const EH_BUILD_PRODUCAO = import.meta.env.PROD
