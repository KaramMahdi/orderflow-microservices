const API_BASE_PATH = '/api'

/** Every value that somebody may want to change. The addresses come from web/.env. */
export const config = {
  api: {
    baseUrl: `${import.meta.env.VITE_API_ORIGIN}${API_BASE_PATH}`,
    requestTimeoutMs: 30_000,
    /** Longer than the 30 seconds that the API waits for the virus scan. */
    uploadTimeoutMs: 60_000,
  },
  /** The same values as "Paging" in the appsettings.json of the API, which enforces them. */
  paging: {
    defaultPageSize: 10,
    maxPageSize: 1000,
  },
  languageStorageKey: 'orderflow.language',
} as const
