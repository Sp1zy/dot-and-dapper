/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_API_URL?: string
  /** "true" in the public GitHub Pages build: the API runs in the browser (src/api/demo). */
  readonly VITE_DEMO?: string
}
