import vue from '@vitejs/plugin-vue'
import { loadEnv } from 'vite'
import { defineConfig } from 'vitest/config'

export default defineConfig(({ mode }) => {
  // Without this check, the website would start and every call would go to a wrong address.
  const env = loadEnv(mode, '.')
  for (const name of ['VITE_API_ORIGIN', 'VITE_KEYCLOAK_ORIGIN']) {
    if (mode !== 'test' && !env[name]) {
      throw new Error(`${name} must be set. Copy it from web/.env.example to web/.env.`)
    }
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
    html: {
      // nginx puts a new number in the place of this word with every answer (ADR-0042). The dev server sends no policy.
      cspNonce: 'CSP_NONCE',
    },
    build: {
      sourcemap: false,
    },
    test: {
      environment: 'jsdom',
      setupFiles: './test/setup.ts',
      env: { VITE_API_ORIGIN: 'http://api.test', VITE_KEYCLOAK_ORIGIN: 'http://keycloak.test' },
      // Vuetify imports CSS files, which Node cannot load by itself.
      server: { deps: { inline: ['vuetify'] } },
    },
  }
})
