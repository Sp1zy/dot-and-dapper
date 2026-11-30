import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// API runs on :5080 in dev (see api/src/DotDapper.Api/Properties/launchSettings.json).
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: { '/api': 'http://localhost:5080' },
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    css: true,
  },
})
