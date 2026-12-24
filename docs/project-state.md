# Project state

The open book of the project: where the work stands now. It is loaded at the start of every AI session
and updated during the work (rules in [AGENTS.md](../AGENTS.md), "Project state"). It holds the current
state only. Decisions live in [decisions/](decisions/) and risks in [risks.md](risks.md).

Last updated: 2026-12-25

## Now

| | |
|---|---|
| Phase | 1, modular monolith |
| Last finished milestone | 6, Application (parts A and B committed on its branch, not merged) |
| Current milestone | 6 is built and proved; 7, Identity, is not started |
| In progress | The review of the Milestone 6 pull request |
| Next step | Merge the Milestone 6 pull request when its CI is green and Karam asks; then Milestone 7 |

## Branches

| Role | Branch | State |
|------|--------|-------|
| Working branch | `phase-1-modular-monolith-Milestone6` | Created from `95bf629`. Pushed, with a pull request to the base branch |
| Base branch (milestone pull requests go here) | `phase-1-modular-monolith` | `95bf629`, Milestone 5 |
| Default branch (GitHub HEAD) | `main` | `6194c07`, Phase 0. Receives one pull request when Phase 1 ends (ADR-0019) |

Milestone pull requests are squash-merged. Start each milestone branch from the updated base branch, never
from the previous milestone branch, or the next pull request conflicts.

## Phase 1 milestones

- [x] 1. Solution skeleton and architecture tests (pull request 1)
- [x] 2. Domain.Shared.Layer (pull request 1)
- [x] 3. Domain model with unit tests (pull request 2)
- [x] 4. EntityFrameworkCore: mapping, indexes, audit, soft delete, first migration (pull request 3)
- [x] 5. DbMigrator: apply migrations, seed translations (Arabic and English) (pull request 4)
- [x] 6. Application: services, DTOs, Mapster, validators, paging (pull request open, not merged)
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
- **Milestone 6** (Karam, 2026-12-24), all built: a customer has a name; the order number is
  `ORD-2026-000123` (ADR-0024); the search ignores the case of Latin letters (ADR-0014); validators are our own
  classes (`IInputValidator<T>`), without a package; an inactive product cannot be ordered; nobody cancels an order
  by hand for now; the index `IX_Orders_CreationTime` serves the administration list; the customer sees the date of
  an order as `PlacedAt`, read from `CreationTime`.
- **Orders and payments** (Karam, 2026-12-25): an order has no maximum number of items, and it has one payment
  (ADR-0001). Built after the Milestone 6 commit.
- **The seed only adds missing texts** and never changes an existing row (Karam, 2026-12-24, ADR-0021).
- **Every new `MessageKey`** needs its text in `src/OrderFlow.DbMigrator/Translations/` in both languages, or
  `TranslationSeedFileTests` fails. The generic keys of the error handler come with Milestone 8.

## Waiting for Karam

| Question | Needed by |
|----------|-----------|
| Pin the SDK in `global.json`? The machine has SDK 11, CI uses 10.0.x | Not set |
| CI runs twice for a push with an open pull request (`phase-*` also matches milestone branches). Change it? | Not set |
| Make "Build and test" a required status check on GitHub? | Not set |
| Delete the merged branches of Milestones 1, 3 and 5? | Not set |
| Record the "minimal CI before Phase 5" exception in the phase README? | Milestone 17 |

## Known gaps in the code

- Concurrent stock reservations can oversell until Milestone 12.
- `OrderNumberGenerator` locks the counter row of the year until the transaction ends. Today the statement runs
  alone. If Milestone 12 opens a transaction, take the number before it, or every new order waits for the others.
- The lists of files and of payments sort by `CreationTime`, which their index does not hold. Only the few rows of
  one record are sorted.
- `KeysetBatchReader` is tested, but no export uses it yet.
- The host binds and checks the options of the Application layer, but registers no service, repository or
  `IRequestContext` yet (Milestone 8). Domain events are not dispatched, and the shared error handler does not call
  `EfExceptionMapper`.
- The admin methods of the services check no role: the policies come with Milestones 7 and 8.
- No service collects or refunds a payment (Milestone 14), uploads a file or sets a product image (Milestone 13),
  or sends a notification.
- The Identity tables do not exist yet. The Translations table is filled, but nothing reads it until Milestone 8.
- The indexes in [indexes.md](indexes.md) are still Proposed, until the real queries exist.

## Last verified

2026-12-25, after the one-payment rule: Release build with 0 warnings; 509 tests passed. The host starts with
its options, and stops at startup when `Paging:DefaultPageSize` is above the maximum.
Docker Compose, on the Milestone 6 commit, in a separate project: from an empty volume the migrator applied 3 migrations, added
132 texts and exited with 0, then the host was healthy. A second run added nothing. On the Milestone 5 commit, with a
wrong connection string, the migrator exited with 1 and the host did not start.

## Working notes

- `dotnet test` needs Docker running (Testcontainers).
- An existing `.env` needs `DOTNET_RUNTIME_IMAGE`, `MIGRATOR_IMAGE`, `MIGRATOR_MEM_LIMIT` and
  `SQL_DATABASE=OrderFlow` (Milestone 5). Karam's local `.env` has them.
- With a wrong SQL server name or password the migrator fails only after about a minute: EF Core retries.
- On a slow connection the first `docker compose up --build` after a package change takes many minutes: the images
  download the NuGet packages again. "Failed to download package" lines are retried; the build goes on.
- The global `dotnet-ef` is 7.0.2, too old for this project. For a migration, install 10.0.16 in a temporary
  folder with `dotnet tool install dotnet-ef --version 10.0.16 --tool-path <folder>`.
- `gh` is not installed. Pull requests are opened and merged in the built-in browser, where Karam is signed in to
  GitHub, and only when Karam asks. The app cannot follow their CI: read the checks on the page.

## Log

Newest first, one line per event. Keep the last 15; older history is in Git.

- 2026-12-25: Milestone 6 branch pushed, to open its pull request to `phase-1-modular-monolith`.
- 2026-12-25: Karam decided: no maximum number of items in an order, and one payment per order; the second is built.
- 2026-12-25: Milestone 6 part B: paging, contract, mapping and uniqueness tests, review against the golden rules, and the commit.
- 2026-12-24: Karam decided that the customer sees the date of an order (`PlacedAt`).
- 2026-12-24: Milestone 6 part A built: DTOs, 8 application services, validators, Mapster, paging, keyset export helper, order numbers, one migration.
- 2026-12-24: Karam decided for Milestone 6: own validator classes, no order with an inactive product, no manual cancel, the index `IX_Orders_CreationTime`.
- 2026-12-24: branch `phase-1-modular-monolith-Milestone6` created from `95bf629`.
- 2026-12-24: pull request 4 (Milestone 5) merged into `phase-1-modular-monolith`, both CI checks green.
- 2026-12-24: Karam decided the order number format, that it starts again every year, and that gaps are allowed (ADR-0024).
- 2026-12-24: Karam decided that a customer has a name and that the search ignores the case of Latin letters.
- 2026-12-24: Milestone 5 branch pushed; pull request 4 opened to `phase-1-modular-monolith`.
- 2026-12-24: Milestone 5 part B: the migrator is proved (second run, failure, clean volume) and committed.
- 2026-12-24: Karam decided that the seed only adds missing texts.
- 2026-12-24: Milestone 5 part A built: DbMigrator, Translations table and seed, migrator service in Compose.
- 2026-12-24: Karam decided who applies the migrations, and moved the test users to Milestone 7.
