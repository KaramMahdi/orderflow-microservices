# ADR-0035: The website and the API have different origins, with CORS

Date: 2026-12-29

Status: Accepted

Decided by: Karam

Risks: R-033

## Context

The host has no CORS code (Q-01 of ADR-0032), so a browser refuses every call from a page of another origin. Keycloak is another
origin in any case, and its client `web` allows `http://localhost:5173`. The plan proposes one origin: nginx passes `/api` on to the host.

## Options considered

- A. One origin: nginx in front of the API, and a proxy in the Vite dev server.
- B. Different origins, with a list of allowed origins from Options.
- C. One origin, plus CORS code with an empty list.

## Decision

Option chosen: **B, different origins with CORS.** The browser calls the API directly, on its own port.

- The allowed origins come from Options and `.env`. Each one is written in full. There is no wildcard.
- **The website has one origin, `http://localhost:5173`,** for the container and for the Vite dev server.

## Consequences

- This differs from the plan: nginx has no `/api` proxy (Milestone 11), and in Phase 5 the address of the API changes in the
  website, not the target of a proxy.
- The container and the Vite dev server cannot run at the same time: stop the container of the website first.
- The realm file does not change, so existing volumes keep working.
- The preflight has no token. It must be answered before the authorization and the rate limits, or it gets 401 or uses a permit.
- Most calls need a preflight, because of the header `Authorization`.
- A page of another origin reads only the headers that the API names: `X-Correlation-ID`, `Retry-After`, `Content-Disposition` and `Location`.
  An error answer needs the CORS headers too, or the page sees a network error instead of our `ErrorDto`.
- Credentials (cookies) are not allowed: the token travels in a header (ADR-0034).
- CORS protects the users of a browser. It is no access control: other programs ignore it.
- Tests: the preflight of the allowed origin, another origin that is refused, the exposed headers, and the CORS headers of 401, 422,
  429 and 500.

## Revisit when

The website moves to the gateway of Phase 5, or a BFF (ADR-0034) needs one origin.
