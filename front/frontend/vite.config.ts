/// <reference types="vitest/config" />
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  // API_PROXY_ALVO só serve o servidor de desenvolvimento; não é exposta ao bundle (sem prefixo VITE_).
  // Sem configuração, encaminha para a API dev publicada para não exigir backend/BD local.
  const alvo = loadEnv(mode, process.cwd(), '').API_PROXY_ALVO?.trim() || 'https://cadelabs-api-dev.onrender.com'
  const proxy = alvo
    ? Object.fromEntries(['/api', '/health', '/ready'].map((p) => [p, { target: alvo, changeOrigin: true, secure: true }]))
    : undefined
  return {
    plugins: [react()],
    build: { chunkSizeWarningLimit: 700 },
    server: { proxy },
    test: {
      environment: 'node',
      include: ['src/**/*.test.ts'],
      testTimeout: 60_000,
    },
  }
})
