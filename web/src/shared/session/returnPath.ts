import { config } from '../config'

const START_PAGE = config.paths.products
const key = config.session.returnPathStorageKey

/** Only a path of this website. Anybody can write a link to the sign-in page with another address in it. */
export function toReturnPath(value: unknown): string {
  return typeof value === 'string' && /^\/(?![/\\])/.test(value) ? value : START_PAGE
}

// The page is left for Keycloak, so the path has to wait in a storage. It is no secret, and it is deleted after its use.
// A browser that blocks the storage throws at every access. The user then comes back to the start page.

export function keepReturnPath(path: string): void {
  try {
    sessionStorage.setItem(key, path)
  } catch {
    // The start page is good enough.
  }
}

export function takeReturnPath(): string {
  try {
    const path = sessionStorage.getItem(key)
    sessionStorage.removeItem(key)
    return toReturnPath(path)
  } catch {
    return START_PAGE
  }
}
