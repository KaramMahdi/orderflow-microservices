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

## Consequences

- A seventh service in Compose, with a memory limit, a log limit, a health check, `restart: unless-stopped` and a user that is not root.
- nginx answers every unknown path with `index.html`, compresses, and sends the security headers, among them the
  Content-Security-Policy of ADR-0034. The policy must name the addresses of the API and of Keycloak, and allow the images of products from the API.
- The browser needs the public addresses of the API and of Keycloak. They come from `.env`, never from the code. How they get into the built
  files is settled in Milestone 11.
- The size limit of nginx and its header `Host` do not matter: uploads go straight to the API.
- The website works only on the machine that runs Compose, as the sign-in of Keycloak does.
- Tests: `DockerFilesTests` covers the new Dockerfile and service. The end-to-end tests run against this container.

## Revisit when

Phase 5 (the gateway) or Phase 6 (production, TLS and public addresses).
