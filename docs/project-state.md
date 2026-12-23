# Project state

The open book of the project: where the work stands now. It is loaded at the start of every AI session
and updated during the work (rules in [AGENTS.md](../AGENTS.md), "Project state"). It holds the current
state only. Decisions live in [decisions/](decisions/) and risks in [risks.md](risks.md).

Last updated: 2026-12-24

## Now

| | |
|---|---|
| Phase | 1, modular monolith |
| Last finished milestone | 4, EntityFrameworkCore (merged, pull request 3) |
| Current milestone | 5, DbMigrator: not started, waiting for Karam's prompt |
| In progress | Nothing |
| Next step | Karam sends the Milestone 5 prompt, part A |

## Branches

| Role | Branch | State |
|------|--------|-------|
| Working branch | `phase-1-modular-monolith-Milestone5` | Created from `e5e1c7f`. Local only, not pushed |
| Base branch (milestone pull requests go here) | `phase-1-modular-monolith` | `e5e1c7f`, Milestone 4 |
| Default branch (GitHub HEAD) | `main` | `6194c07`, Phase 0. Receives one pull request when Phase 1 ends (ADR-0019) |

Milestone pull requests are squash-merged. Start each milestone branch from the updated base branch, never
from the previous milestone branch, or the next pull request conflicts.

## Phase 1 milestones

- [x] 1. Solution skeleton and architecture tests (pull request 1)
- [x] 2. Domain.Shared.Layer (pull request 1)
- [x] 3. Domain model with unit tests (pull request 2)
- [x] 4. EntityFrameworkCore: mapping, indexes, audit, soft delete, first migration (pull request 3)
- [ ] 5. DbMigrator: apply migrations, seed translations and test users
- [ ] 6. Application: services, DTOs, Mapster, validators, paging
- [ ] 7. Identity: JWT with `client_id`, roles, policies, login
- [ ] 8. Host and thin controllers: error handler, CorrelationId, request context, rate limiting
- [ ] 9. Swagger with the Authorize button
- [ ] 10. Logging: Serilog, `[LoggerMessage]`, request logging
- [ ] 11. Hangfire: server, internal dashboard, stock expiry job, stale files job
- [ ] 12. Stock reservation: the conditional UPDATE and the last-unit concurrency test
- [ ] 13. Files module: upload, scan, download, ClamAV
- [ ] 14. Payments with a simulated provider
- [ ] 15. Docker: Dockerfiles, Compose, `.env.example`
- [ ] 16. Tests: the remaining integration, architecture and one-million-Guid tests
- [ ] 17. Phase README, proof from a clean clone, pull request to `main`, tag `v1-monolith`

The full text of each milestone is in `orderflow-phases-plan.pdf`, Phase 1.

## Waiting for Karam

| Question | Needed by |
|----------|-----------|
| May the class that applies the migrations in `DbMigrator` receive the `DbContext`? `DbContextInjectionTests` allows only the repositories and `UnitOfWork` | Milestone 5 |
| The order number format, for `IOrderNumberGenerator` | Milestone 6 |
| Does a customer have a name? Today: `UserId`, `Email`, `Address` | Milestone 6 |
| Should product search ignore the case of Latin letters? `ProductNameNormalizer` does not change it | Milestone 6 |
| Pin the SDK in `global.json`? The machine has SDK 11, CI uses 10.0.x | Not set |
| CI runs twice for a push with an open pull request (`phase-*` also matches milestone branches). Change it? | Not set |
| Make "Build and test" a required status check on GitHub? | Not set |
| Delete the merged branches of Milestones 1 and 3? | Not set |
| Record the "minimal CI before Phase 5" exception in the phase README? | Milestone 17 |

## Known gaps in the code

- Concurrent stock reservations can oversell until Milestone 12.
- `IOrderTotalReader` and `IOrderNumberGenerator` have no implementation.
- Nothing is registered in dependency injection, domain events are not dispatched, and the shared error
  handler does not call `EfExceptionMapper`.
- The Identity and Translations tables do not exist yet.
- `OrderFlow.Application.Tests` is empty, so the test command needs `--ignore-exit-code 8`.
- The indexes in [indexes.md](indexes.md) are still Proposed, until the real queries exist.

## Last verified

2026-12-24, on `e5e1c7f`: Release build with 0 warnings; 400 tests passed.
Docker Compose was last run on 2026-12-24, before pull request 3: host and SQL Server healthy.

## Working notes

- `dotnet test` needs Docker running (Testcontainers).
- `gh` is not installed. Pull requests are opened in the browser.

## Log

Newest first, one line per event. Keep the last 15; older history is in Git.

- 2026-12-24: this file was created and committed, with its rules in `AGENTS.md`.
- 2026-12-24: branch `phase-1-modular-monolith-Milestone5` created from `e5e1c7f`.
- 2026-12-24: pull request 3 (Milestone 4) merged into `phase-1-modular-monolith`.
- 2026-12-24: Milestone 4 finished. Category added to Catalog; `DeletedAt` added to every covering index.
- 2026-11-28: pull request 2 (Milestone 3) merged.
- 2026-11-27: pull request 1 (Milestones 1 and 2) merged.
