# ADR-0043: TanStack Query holds the data of the server

Date: 2026-12-30

Status: Accepted

Decided by: Karam

Risks: none (asked in Phase 2, Milestone 3)

## Context

Every screen of the website reads data from the API. Each one needs the same things: is it loading, did it fail, cancel the request when the user
leaves, read again after a change. Without a library, every screen writes this itself.

## Options considered

- A. TanStack Query for Vue. It is independent of Pinia, and it can read again at an interval.
- B. Pinia Colada. It keeps the data of the server inside Pinia.
- C. No library: a composable of our own. Enough for simple reads, but a cache and reading again are our work.

## Decision

Option chosen: **A, TanStack Query** (`@tanstack/vue-query`).

## Consequences

Checked on 2026-12-30 in the npm registry and the documentation: version 5.109.0, MIT licence, for Vue 3.3 or newer.

- The data of the server lives in the cache of TanStack Query and nowhere else. It is not copied into Pinia. Pinia is for what the screens share
  and the server does not know.
- The library sends no request itself. Its query functions call the generated client, through the one HTTP layer (ADR-0036).
- A query function gets a signal. The HTTP layer must accept it, so that a request is cancelled when the screen is left.
- A failed query does not reach the handler of unexpected errors: the screen shows its error.
- **The defaults do not all fit our API.** A failed read is tried three more times. That is wrong for an answer that will not change, such as 401,
  403, 404 or 422, and a 429 must wait for `Retry-After`.
- **The rule (Karam, 2026-12-30):** a failed read is tried two more times, only without an answer or after a 500 or 503, never after a 4xx. A
  change, such as an order or a payment, is never sent again by itself. An answer is fresh for 30 seconds. The numbers are in the config module.
- Orders that can still change are the exception: they are never fresh, and a screen reads them again every 10 seconds until all of them are paid or
  cancelled, never while the page is hidden (Milestone 8). That number is in the config module too.
- Without a connection, the library would keep a change and send it later, when the user no longer expects it. `networkMode: 'always'` for changes turns
  that off: the change fails at once, and the user decides.
- The cache is in memory only, as the token is (ADR-0034). It must be emptied when the user signs out (Milestone 5), or the next user of the same
  page could see the data of the one before.
- The developer tools of the library are another package, and that one is not approved.
- Tests: a screen can read through the plugin of the website. The retries and the empty cache are tested in their milestones.

## Revisit when

The library is no longer maintained, or it makes the first load too slow (Phase 8).
