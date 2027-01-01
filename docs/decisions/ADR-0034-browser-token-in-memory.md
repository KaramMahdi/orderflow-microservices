# ADR-0034: The browser keeps the token in memory only

Date: 2026-12-29

Status: Accepted

Decided by: Karam

Risks: R-032

## Context

The website of Phase 2 calls the API with a Bearer token that Keycloak issues (Authorization Code with PKCE, ADR-0025). The access token
lives five minutes and a refresh token works once. It must be decided where the browser keeps them, and what happens when the page is
refreshed.

The danger is a malicious script inside our own page (XSS). No option stops such a script from sending requests while the page is
open. The options differ in whether it can also take the token away.

## Options considered

- A. In memory only. Nothing is stored. After a refresh the browser goes to Keycloak and comes back with a new token.
- B. `sessionStorage`. It survives a refresh, and a script reads both tokens from a known place.
- C. An HttpOnly cookie through a backend-for-frontend (BFF). The strongest: the browser never has a token. The host would need sign-in,
  sign-out, renewal, a defence against CSRF, a client secret and stored keys, and the website would need the origin of the API.
- D. `localStorage`. As B, and it also stays after the browser is closed.

## Decision

Option chosen: **A, in memory only.** Karam compared the options and knows that C protects more.

- Neither token is written to `localStorage`, `sessionStorage`, IndexedDB or a cookie of ours.
- After a refresh the website asks Keycloak again. While its session lasts, no password is needed.
- The package is `keycloak-js` 26.2.5, and the sign-in page of the website is one button that opens Keycloak: it has no form of its own (Karam,
  2026-12-30, ADR-0025).

## Consequences

- A refresh costs a short trip to Keycloak and loses what was typed in a form that was not sent.
- The products are public. A visitor without a session must not be sent to the sign-in page only for opening or refreshing them.
- Every tab has its own tokens, so two tabs do not use up the refresh token of each other.
- **Accepted:** a script in the page can still ask Keycloak silently for a token of its own. The defence is that no such script gets in:
  a strict Content-Security-Policy from nginx (ADR-0038), and no `v-html` with data.
- The host does not change: it accepts Bearer tokens only, and without a cookie there is no CSRF to defend against.
- Between leaving for Keycloak and coming back, `keycloak-js` keeps the state and the PKCE secret of this one sign-in in `localStorage`, and the
  website keeps the path to come back to in `sessionStorage`. None of them is a token. Whoever gives up on the page of Keycloak leaves them there.
- Tests: after a sign-in no token and nothing of the sign-in is left in the storages of the browser, and after a refresh the user is still signed in.

## Revisit when

Phase 5 brings the gateway, the natural place for a BFF, or the system gets real customers.
