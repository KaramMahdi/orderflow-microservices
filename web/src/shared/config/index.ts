/** Every value that somebody may want to change. The addresses come from web/.env. */
export const config = {
  api: {
    /** The paths, which start with /api, are part of the generated client. */
    origin: import.meta.env.VITE_API_ORIGIN,
    requestTimeoutMs: 30_000,
    /** Longer than the 30 seconds that the API waits for the virus scan. */
    uploadTimeoutMs: 60_000,
  },
  /** The sign-in with Keycloak (ADR-0025, ADR-0034). The realm file knows this client and this one address. */
  session: {
    keycloakUrl: import.meta.env.VITE_KEYCLOAK_ORIGIN,
    realm: 'orderflow',
    clientId: 'web',
    callbackPath: '/callback',
    /** A token that ends sooner than this is renewed before a request. */
    minTokenValiditySeconds: 30,
    /** How long the start waits for Keycloak. After that the user is a visitor. */
    checkTimeoutMs: 5_000,
    returnPathStorageKey: 'orderflow.returnPath',
  },
  /** How the website reads from the API (ADR-0043). */
  reading: {
    maxRetries: 2,
    staleTimeMs: 30_000,
  },
  /** How often a screen asks again whether something has changed, while it still can. */
  polling: {
    statusMs: 10_000,
  },
  /** The same values as "Paging" in the appsettings.json of the API, which enforces them. */
  paging: {
    defaultPageSize: 10,
    maxPageSize: 1000,
  },
  /** The API enforces its own values: "FileStorage" in its appsettings.json. It also takes PDF, which cannot be a picture. */
  upload: {
    maxBytes: 5_242_880,
    imageTypes: ['image/png', 'image/jpeg', 'image/gif'],
  },
  download: {
    /** The browser may still read the file from the memory of the page for a moment after the click. */
    releaseAfterMs: 10_000,
    /** For a file whose name has nothing that can be used. */
    fallbackName: 'file',
  },
  search: {
    /** A search starts this long after the last key, not with every letter. */
    debounceMs: 300,
  },
  /** The screens that another screen leads to. */
  paths: {
    createOrder: '/orders/new',
    myOrders: '/orders',
    myDetails: '/my-details',
    productImage: '/product-image',
  },
  /** The same values as in the domain of the API, which enforces them. The fields take no more letters than this. */
  limits: {
    customerName: 200,
    email: 254,
    street: 200,
    city: 100,
    postalCode: 20,
    countryCode: 2,
  },
  languageStorageKey: 'orderflow.language',
} as const
