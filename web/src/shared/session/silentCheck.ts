import { config } from '../config'

/**
 * After a refresh, a hidden frame asks Keycloak whether the user is still signed in, and Keycloak sends the frame to the
 * callback address. The frame then only passes its address on to the page around it, and starts no second website.
 * The answer is useless to others: the code in it needs the secret that keycloak-js made for this request (PKCE).
 */
export function answerSilentCheck(): boolean {
  if (window.parent === window || window.location.pathname !== config.session.callbackPath) {
    return false
  }
  window.parent.postMessage(window.location.href, window.location.origin)
  return true
}
