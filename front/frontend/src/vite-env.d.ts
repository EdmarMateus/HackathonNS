/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** URL base da API CadeLabs, sem barra final. */
  readonly VITE_API_URL?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
