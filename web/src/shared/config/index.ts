/** Every value that somebody may want to change. The addresses come from web/.env. */
export const config = {
  api: {
    /** The paths, which start with /api, are part of the generated client. */
    origin: import.meta.env.VITE_API_ORIGIN,
    requestTimeoutMs: 30_000,
    /** Longer than the 30 seconds that the API waits for the virus scan. */
    uploadTimeoutMs: 60_000,
  },
  /** How the website reads from the API (ADR-0043). */
  reading: {
    maxRetries: 2,
    staleTimeMs: 30_000,
  },
  /** The same values as "Paging" in the appsettings.json of the API, which enforces them. */
  paging: {
    defaultPageSize: 10,
    maxPageSize: 1000,
  },
  languageStorageKey: 'orderflow.language',
} as const
