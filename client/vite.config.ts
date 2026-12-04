import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// API runs on :5080 in dev (see api/src/DotDapper.Api/Properties/launchSettings.json).
// The public demo is served from https://sp1zy.github.io/dot-and-dapper/ (BASE_PATH set by the Pages workflow).
export default defineConfig({
  base: process.env.BASE_PATH ?? '/',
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
