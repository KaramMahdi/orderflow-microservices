# Project state

The open book of the project: where the work stands now. It is loaded at the start of every AI session
and updated during the work (rules in [AGENTS.md](../AGENTS.md), "Project state"). It holds the current
state only. Decisions live in [decisions/](decisions/) and risks in [risks.md](risks.md).

Last updated: 2026-12-24

## Now

| | |
|---|---|
| Phase | 1, modular monolith |
| Last finished milestone | 5, DbMigrator (committed on its branch, not merged) |
| Current milestone | 5 is built and proved (parts A and B); 6, Application, is not started |
| In progress | Nothing |
| Next step | Push the Milestone 5 branch and open its pull request to `phase-1-modular-monolith`, when Karam asks |

## Branches

| Role | Branch | State |
|------|--------|-------|
| Working branch | `phase-1-modular-monolith-Milestone5` | Created from `e5e1c7f`. Holds the Milestone 5 commit. Local only, not pushed |
| Base branch (milestone pull requests go here) | `phase-1-modular-monolith` | `e5e1c7f`, Milestone 4 |
| Default branch (GitHub HEAD) | `main` | `6194c07`, Phase 0. Receives one pull request when Phase 1 ends (ADR-0019) |

Milestone pull requests are squash-merged. Start each milestone branch from the updated base branch, never
from the previous milestone branch, or the next pull request conflicts.

## Phase 1 milestones

- [x] 1. Solution skeleton and architecture tests (pull request 1)
- [x] 2. Domain.Shared.Layer (pull request 1)
- [x] 3. Domain model with unit tests (pull request 2)
- [x] 4. EntityFrameworkCore: mapping, indexes, audit, soft delete, first migration (pull request 3)
- [x] 5. DbMigrator: apply migrations, seed translations (Arabic and English) (pull request not opened yet)
- [ ] 6. Application: services, DTOs, Mapster, validators, paging
- [ ] 7. Identity: JWT with `client_id`, roles, policies, login; seed the test users per role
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

## Decided for the next milestones

- **Test users per role** (Karam, 2026-12-24): seeded in Milestone 7, with the Identity tables.
- **The seed only adds missing texts** and never changes an existing row (Karam, 2026-12-24, ADR-0021).
- **Every new `MessageKey`** needs its text in `src/OrderFlow.DbMigrator/Translations/` in both languages, or
  `TranslationSeedFileTests` fails. The generic keys of the error handler come with Milestone 8.

## Waiting for Karam

| Question | Needed by |
|----------|-----------|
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
- Nothing is registered in dependency injection of the host (the DbMigrator registers what it needs), domain
  events are not dispatched, and the shared error handler does not call `EfExceptionMapper`.
- The Identity tables do not exist yet. The Translations table is filled, but nothing reads it until Milestone 8.
- `OrderFlow.Application.Tests` is empty, so the test command needs `--ignore-exit-code 8`.
- The indexes in [indexes.md](indexes.md) are still Proposed, until the real queries exist.

## Last verified

2026-12-24, on the Milestone 5 commit: Release build with 0 warnings; 418 tests passed.
Docker Compose, the same day: from an empty volume the migrator applied 2 migrations, added 108 texts and exited
with 0, then the host was healthy. Two more runs added nothing. With a wrong connection string the migrator
exited with 1 and the host did not start.

## Working notes

- `dotnet test` needs Docker running (Testcontainers).
- An existing `.env` needs `DOTNET_RUNTIME_IMAGE`, `MIGRATOR_IMAGE`, `MIGRATOR_MEM_LIMIT` and
  `SQL_DATABASE=OrderFlow` (Milestone 5). Karam's local `.env` has them.
- With a wrong SQL server name or password the migrator fails only after about a minute: EF Core retries.
- The global `dotnet-ef` is 7.0.2, too old for this project. For a migration, install 10.0.16 in a temporary
  folder with `dotnet tool install dotnet-ef --version 10.0.16 --tool-path <folder>`.
- `gh` is not installed. Pull requests are opened in the browser.

## Log

Newest first, one line per event. Keep the last 15; older history is in Git.

- 2026-12-24: Milestone 5 part B: the migrator is proved (second run, failure, clean volume) and committed.
- 2026-12-24: Karam decided that the seed only adds missing texts.
- 2026-12-24: Milestone 5 part A built: DbMigrator, Translations table and seed, migrator service in Compose.
- 2026-12-24: Karam decided who applies the migrations, and moved the test users to Milestone 7.
- 2026-12-24: this file was created and committed, with its rules in `AGENTS.md`.
- 2026-12-24: branch `phase-1-modular-monolith-Milestone5` created from `e5e1c7f`.
- 2026-12-24: pull request 3 (Milestone 4) merged into `phase-1-modular-monolith`.
- 2026-12-24: Milestone 4 finished. Category added to Catalog; `DeletedAt` added to every covering index.
- 2026-11-28: pull request 2 (Milestone 3) merged.
- 2026-11-27: pull request 1 (Milestones 1 and 2) merged.
