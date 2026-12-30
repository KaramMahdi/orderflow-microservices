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
- **The generator is Orval** (`orval`, chosen by Karam on 2026-12-30, in Milestone 4). It is a tool for the developer only and puts no package
  into the website. Compared on our document, in the versions of that day:
  - Orval 8.57.0: passes our strict TypeScript settings, keeps the names of `ErrorCode`, sends every request through one function of ours, and
    `npm audit` finds nothing in it.
  - `@hey-api/openapi-ts` 0.99.0: 12 type errors with our settings, a `fetch` layer of its own, and six vulnerabilities, three of them critical.
  - `openapi-typescript` 7.13.0: not tried. It makes types only, which is option C, and it asks for TypeScript 5.
- **Two steps, so that no running API is needed.** The host writes its document to `web/openapi.json`, and Orval makes the client from this file.
  Both are committed. A test of the host fails when the document of the API and the file differ. The comments of the code are in the document, so
  line endings are made the same: Git gives them others on Windows than on Linux.
- **The client is compared with the file** by `npm run check:client`: it generates again and fails when Git shows a difference. The test of the host
  runs in CI already. This script does not, until the workflow gets a job for `web/`.
- Tests: the CI check, and a test in the host that every operation has a unique `operationId`.

## Revisit when

The generator is no longer maintained, or Phase 5 brings one document per service.
