# ADR-0038: An nginx container serves the website

Date: 2026-12-29

Status: Accepted

Decided by: Karam

Risks: R-036

## Context

The built website is a folder of static files. Something has to serve it, and `docker compose up` must still start the whole system.

## Options considered

- A. An nginx container in Compose.
- B. Static hosting outside Compose.
- C. The host serves the files itself. It contradicts ADR-0035, because it gives one origin.

## Decision

Option chosen: **A, an nginx container in Compose.** Its image is built in stages: Node builds, nginx serves.

- **It only serves files.** It passes nothing on to the API (ADR-0035).
- **It is published on 127.0.0.1 only,** as Keycloak is, on the port 5173 from `.env`.
- **The public addresses are put in while the image is built** (Karam, 2026-12-31). Compose takes them from `.env`: `API_PUBLIC_URL` and
  `KEYCLOAK_PUBLIC_URL`. They go into the built files and into the policy of nginx, so the two always fit. After a change the image is built again.
- **nginx makes a nonce for every answer** (Karam, 2026-12-31): a random number in the Content-Security-Policy and in the page, for the
  colours of Vuetify ([ADR-0042](ADR-0042-vuetify-4.md)).

The prompt of Milestone 11 asked for a proxy from `/api` to the host, with its address in a variable. Karam kept this decision instead
(2026-12-31): there is no proxy, so there is no such variable.

## Consequences

- A seventh service in Compose, with a memory limit, a log limit, a health check, `restart: unless-stopped` and a user that is not root.
- nginx answers an unknown path with `index.html`, compresses, and sends the security headers, among them the
  Content-Security-Policy of ADR-0034. The policy must name the addresses of the API and of Keycloak, and allow the images of products from the API.
- A missing file gets 404 and not the page: everything in `/assets`, and every name with an ending, such as `/robots.txt`. So an address of the
  website never has a dot in its last part. `/api/...` and `/hangfire` on the port of the website are unknown paths: they get the page, never the host.
- One image works for one pair of addresses. Phase 6 looks at this again: an image in a registry must work in more than one environment.
- The page itself is never kept and never answered with "not modified": an old page has an old nonce. The files in `/assets` have the hash of
  their content in their name, so the browser keeps them for a year.
- The policy lets the page send forms to Keycloak: that is how `keycloak-js` signs out. Without it the page forgets the user, but the session at
  Keycloak stays open, and the next visit is signed in again.
- The website may show itself in a frame, and nobody else may: the silent sign-in comes back to our own address inside a frame.
- The log of nginx has no query string: it can hold what a user searched for.
- The build of the image does not check the types. That also covers the tests, which read files outside `web/`. The CI does it.
- The size limit of nginx and its header `Host` do not matter: uploads go straight to the API.
- The website works only on the machine that runs Compose, as the sign-in of Keycloak does.
- Tests: `DockerFilesTests` covers the new Dockerfile and service. The end-to-end tests run against this container.

## Revisit when

Phase 5 (the gateway) or Phase 6 (production, TLS and public addresses).
