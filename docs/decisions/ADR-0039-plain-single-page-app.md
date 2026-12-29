# ADR-0039: The website is a plain Vue single-page app

Date: 2026-12-29

Status: Accepted

Decided by: Karam

Risks: R-037

## Context

Vue can run only in the browser, or also build its pages on a server.

## Options considered

- A. A plain single-page app: static files.
- B. Server-side rendering with Nuxt: a faster first page, and content that search engines read.

## Decision

Option chosen: **A, a plain single-page app.**

## Consequences

- No Node process runs in the finished system. Node only builds.
- A server could not render the pages of a signed-in user anyway: the token is in the memory of the browser (ADR-0034).
- Search engines see an empty page, and the first load is slower. Both are accepted.
- Tests: opening the address of a screen directly works, because nginx answers with `index.html`.

## Revisit when

Search engines must find the products, or Phase 8 measures a first load that is too slow.
