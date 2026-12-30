import { vi } from 'vitest'

interface Account {
  id: string
  name: string
  roles: string[]
}

const FIVE_MINUTES = 300

/** What Keycloak would do. A test sets it before it opens the website. */
export const keycloakServer = {
  /** Who has a session at Keycloak, and is found without a password. */
  signedIn: undefined as Account | undefined,
  /** The start fails: Keycloak is down, or refuses the answer of the sign-in page. */
  startFails: false,
  /** What happens to the next renewal. */
  renewal: 'works' as 'works' | 'refused' | 'no answer',
  /** How long the token is still good. */
  secondsLeft: FIVE_MINUTES,
  login: vi.fn<(options: { locale: string }) => Promise<void>>(),
  logout: vi.fn<() => Promise<void>>(),
  initOptions: undefined as Record<string, unknown> | undefined,
}

export function resetKeycloakServer() {
  keycloakServer.signedIn = undefined
  keycloakServer.startFails = false
  keycloakServer.renewal = 'works'
  keycloakServer.secondsLeft = FIVE_MINUTES
  keycloakServer.login.mockReset().mockResolvedValue()
  keycloakServer.logout.mockReset().mockResolvedValue()
}

/** keycloak-js as the website uses it. The real one needs a server; it is proven in a browser. */
export default class FakeKeycloak {
  authenticated = false
  token: string | undefined
  tokenParsed: Record<string, unknown> | undefined
  idTokenParsed: Record<string, unknown> | undefined
  onAuthSuccess?: () => void
  onAuthRefreshSuccess?: () => void
  onAuthLogout?: () => void
  #renewals = 0

  login = keycloakServer.login
  logout = keycloakServer.logout

  async init(options: Record<string, unknown>) {
    keycloakServer.initOptions = options
    if (keycloakServer.startFails) {
      throw new Error('Timeout')
    }
    if (keycloakServer.signedIn) {
      this.#setTokens(keycloakServer.signedIn)
      this.onAuthSuccess?.()
    }
    return this.authenticated
  }

  async updateToken(minValidity: number) {
    if (keycloakServer.secondsLeft > minValidity) {
      return false
    }
    if (keycloakServer.renewal === 'refused') {
      // Not awaited, as in the real one.
      void this.clearToken()
      throw Object.assign(new Error('Refused'), { response: new Response(null, { status: 400 }) })
    }
    if (keycloakServer.renewal !== 'works') {
      throw new Error('Failed to refresh token')
    }
    this.#renewals += 1
    keycloakServer.secondsLeft = FIVE_MINUTES
    if (keycloakServer.signedIn) {
      this.#setTokens(keycloakServer.signedIn)
    }
    this.onAuthRefreshSuccess?.()
    return true
  }

  async clearToken() {
    if (this.token) {
      await undefined
      await undefined
      this.authenticated = false
      this.token = this.tokenParsed = this.idTokenParsed = undefined
      this.onAuthLogout?.()
    }
  }

  isTokenExpired() {
    return keycloakServer.secondsLeft <= 0
  }

  #setTokens({ id, name, roles }: Account) {
    this.authenticated = true
    this.token = `token-${this.#renewals}`
    this.tokenParsed = { sub: id, roles }
    this.idTokenParsed = { preferred_username: name }
  }
}
