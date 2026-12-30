/** What the HTTP layer needs from the website. It knows neither the router nor vue-i18n. */
interface ApiConnection {
  readLanguage: () => string
  /** The API does not know the user: the token is missing, wrong or too old. */
  onUnauthorized: () => void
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
