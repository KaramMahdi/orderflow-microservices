/** What the HTTP layer needs from the website. It knows neither the router nor vue-i18n. */
interface ApiConnection {
  readLanguage: () => string
  /** Undefined for a visitor. It can take a moment, because an old token is renewed first. */
  readAccessToken: () => Promise<string | undefined>
  /** The API does not know the user: the token is missing, wrong or too old. */
  onUnauthorized: () => Promise<void>
}

let connection: ApiConnection | undefined

export function connectApi(newConnection: ApiConnection) {
  connection = newConnection
}

export function readConnection(): ApiConnection {
  if (!connection) {
    throw new Error('connectApi must be called before the first request.')
  }
  return connection
}
