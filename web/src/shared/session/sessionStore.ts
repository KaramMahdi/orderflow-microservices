import Keycloak from 'keycloak-js'
import { defineStore } from 'pinia'
import { ref, shallowRef } from 'vue'
import { config } from '../config'
import type { Language } from '../i18n/languages'
import { keepReturnPath, takeReturnPath } from './returnPath'
import { readRoles, type Role } from './roles'

export interface SessionUser {
  id: string
  name: string
  roles: readonly Role[]
}

/** Why the user has to sign in again, or could not. */
export type SessionProblem = 'ended' | 'failed' | 'unavailable'

/** Keycloak answered that the session is over. Any other error is one of the network or of Keycloak itself. */
function isRefused(error: unknown) {
  return (
    error instanceof Error &&
    'response' in error &&
    error.response instanceof Response &&
    error.response.status === 400
  )
}

/**
 * Who is signed in. The tokens stay inside keycloak-js, in memory only (ADR-0034): they are no state of this store, so no
 * tool and no plugin of Pinia can show or save them.
 */
export const useSessionStore = defineStore('session', () => {
  const { keycloakUrl, realm, clientId, callbackPath, minTokenValiditySeconds, checkTimeoutMs } =
    config.session
  const callbackUrl = window.location.origin + callbackPath
  const keycloak = new Keycloak({ url: keycloakUrl, realm, clientId })

  const user = shallowRef<SessionUser>()
  const isChecking = ref(true)
  const problem = ref<SessionProblem>()
  let check: Promise<void> | undefined

  function readUser() {
    const { sub, roles } = keycloak.tokenParsed ?? {}
    const name = keycloak.idTokenParsed?.['preferred_username']
    user.value = sub ? { id: sub, name: String(name ?? ''), roles: readRoles(roles) } : undefined
  }

  keycloak.onAuthSuccess = readUser
  // The roles can be others than five minutes ago.
  keycloak.onAuthRefreshSuccess = readUser
  // keycloak-js has thrown the tokens away: Keycloak does not renew them any more, or `end` was called.
  keycloak.onAuthLogout = () => {
    if (user.value) {
      problem.value = 'ended'
    }
    user.value = undefined
  }

  async function askKeycloak() {
    const isCallback = window.location.pathname === callbackPath
    try {
      await keycloak.init({
        onLoad: 'check-sso',
        redirectUri: callbackUrl,
        silentCheckSsoRedirectUri: callbackUrl,
        // Without it, a browser that blocks the cookies of the frame would lead every visitor through Keycloak.
        silentCheckSsoFallback: false,
        checkLoginIframe: false,
        messageReceiveTimeout: checkTimeoutMs,
        // The other way, GET, writes the ID token into an address.
        logoutMethod: 'POST',
        // The name of the user, for the header.
        scope: 'profile',
      })
    } catch {
      // Everything public works without a session. The sign-in page says what went wrong.
      problem.value = isCallback ? 'failed' : 'unavailable'
    } finally {
      isChecking.value = false
    }
  }

  /** Finds out once whether the user is signed in: from the answer of the sign-in page, or silently after a refresh. */
  function whenChecked() {
    check ??= askKeycloak()
    return check
  }

  /** Whoever leaves for a Keycloak that is down gets an error page of the browser, and no way back. */
  async function isKeycloakThere() {
    const address = `${keycloakUrl}/realms/${realm}/.well-known/openid-configuration`
    try {
      // eslint-disable-next-line no-restricted-globals -- this asks Keycloak, not the API, and sends nothing of the user
      const { ok } = await fetch(address, { signal: AbortSignal.timeout(checkTimeoutMs) })
      return ok
    } catch {
      return false
    }
  }

  /** Leaves the website for the sign-in page of Keycloak, which then has the same language. */
  async function signIn(returnPath: string, language: Language) {
    problem.value = undefined
    if (!(await isKeycloakThere())) {
      problem.value = 'unavailable'
      return
    }
    keepReturnPath(returnPath)
    try {
      await keycloak.login({ locale: language })
    } catch {
      problem.value = 'failed'
    }
  }

  /** Leaves the website, ends the session at Keycloak too, and comes back to the callback address (ADR-0040). */
  async function signOut() {
    // Sends a form with the ID token, so the tokens go after it. The browser can keep this page and show it again after
    // "back": nothing of the user may be left in it.
    await keycloak.logout()
    takeReturnPath()
    user.value = undefined
    await keycloak.clearToken()
  }

  /** The API refused the token. */
  function end() {
    return keycloak.clearToken()
  }

  /** The token for a request, renewed when it is about to end. Undefined for a visitor. */
  async function readAccessToken() {
    if (keycloak.authenticated) {
      try {
        await keycloak.updateToken(minTokenValiditySeconds)
      } catch (error) {
        if (isRefused(error)) {
          // keycloak-js does this too, but does not wait for it. The request then goes on as one of a visitor.
          await keycloak.clearToken()
        } else if (keycloak.isTokenExpired()) {
          throw error
        }
        // Without an answer of Keycloak, the old token is good until its end.
      }
    }
    return keycloak.token
  }

  return { user, isChecking, problem, whenChecked, signIn, signOut, end, readAccessToken }
})
