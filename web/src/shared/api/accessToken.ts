// In memory only (ADR-0034): never in a storage, a cookie, a URL or a log.
let accessToken: string | undefined

export function setAccessToken(token: string | undefined) {
  accessToken = token
}

export function readAccessToken() {
  return accessToken
}
