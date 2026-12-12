/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** URL base da API CadeLabs, sem barra final. */
  readonly VITE_API_URL?: string
  /** "1" liga o modo contingência (dados de exemplo, sem servidor). */
  readonly VITE_USE_MOCK?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
