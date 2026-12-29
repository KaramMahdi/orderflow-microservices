# ADR-0036: The TypeScript client is generated from the OpenAPI document

Date: 2026-12-29

Status: Accepted

Decided by: Karam

Risks: R-034

## Context

The API has 41 operations. A frontend that describes them by hand drifts away from the API, and nobody notices before a user does.

## Options considered

- A. A TypeScript client generated from the OpenAPI document, checked in CI.
- B. A client written by hand, with contract tests.
- C. Generated types, with requests written by hand, checked in CI.

## Decision

Option chosen: **A, a generated client with a check in CI.** The build fails when the API changed and the client was not generated again.

## Consequences

- The OpenAPI document must be prepared first (Milestone 2): an `operationId` for every operation, a binary body for
  `GET /api/files/{id}/content`, and the errors 405, 409, 415 and 503 where an action answers them.
- The document must be stable: the same code gives the same document.
- Generated code is never edited. The token, the language and the errors are handled in one layer around it.
- The generator is chosen in Milestone 4, from its current documentation.
- Tests: the CI check, and a test in the host that every operation has a unique `operationId`.

## Revisit when

The generator is no longer maintained, or Phase 5 brings one document per service.
