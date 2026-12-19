/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** URL base da API CadeLabs, sem barra final. Vazio = mesma origem (proxy do dev). */
  readonly VITE_API_URL?: string
  /** "1" mostra as ferramentas de demonstração (só fora de produção). */
  readonly VITE_DEMO?: string
  /** Mosaicos do mapa da lavra ({z}/{x}/{y}). Vazio = OpenStreetMap e Esri World Imagery. */
  readonly VITE_MAPA_RUAS?: string
  readonly VITE_MAPA_SATELITE?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
