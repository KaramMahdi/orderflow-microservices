import vue from '@vitejs/plugin-vue'
import { loadEnv } from 'vite'
import { defineConfig } from 'vitest/config'

export default defineConfig(({ mode }) => {
  // Without this check, the website would start and every call would go to a wrong address.
  if (mode !== 'test' && !loadEnv(mode, '.').VITE_API_ORIGIN) {
    throw new Error('VITE_API_ORIGIN must be set. Copy web/.env.example to web/.env.')
  }

  return {
    plugins: [vue()],
    resolve: {
      // The same alias as "paths" in tsconfig.json. The option tsconfigPaths of Vite does not cover imports in .vue files.
      alias: { '@': '/src' },
    },
    server: {
      // The API and Keycloak allow this origin only (ADR-0035). Another port would fail there, so do not take one.
      port: 5173,
      strictPort: true,
    },
    build: {
      sourcemap: false,
    },
    test: {
      environment: 'jsdom',
      setupFiles: './test/setup.ts',
      env: { VITE_API_ORIGIN: 'http://api.test' },
      // Vuetify imports CSS files, which Node cannot load by itself.
      server: { deps: { inline: ['vuetify'] } },
    },
  }
})
