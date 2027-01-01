import { defineConfig } from 'orval'

/** The client of the API (ADR-0036). Every request goes through `sendRequest`, the one HTTP layer. */
export default defineConfig({
  api: {
    input: './openapi.json',
    output: {
      target: './src/shared/api/generated/api.ts',
      mode: 'split',
      client: 'fetch',
      clean: true,
      // An id can come from the address of a page. Without this, "../categories" would lead to another address of the API.
      urlEncodeParameters: true,
      override: {
        // An operation returns its data. A failure is an ApiError.
        fetch: { includeHttpResponseReturnType: false },
        mutator: { path: './src/shared/api/http.ts', name: 'sendRequest' },
      },
    },
  },
})
