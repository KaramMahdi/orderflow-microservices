# Project state

The open book of the project: where the work stands now. It is loaded at the start of every AI session
and updated during the work (rules in [AGENTS.md](../AGENTS.md), "Project state"). It holds the current
state only. Decisions live in [decisions/](decisions/) and risks in [risks.md](risks.md).

Last updated: 2026-12-25

## Now

| | |
|---|---|
| Phase | 1, modular monolith |
| Last finished milestone | 7, Identity on Keycloak (pushed, pull request to the base branch) |
| Current milestone | None. Milestone 8 starts after the pull request of Milestone 7 |
| In progress | The review of the Milestone 7 pull request |
| Next step | Merge the Milestone 7 pull request when its CI is green and Karam asks; then Karam sends the Milestone 8 part A prompt |

## Branches

| Role | Branch | State |
|------|--------|-------|
| Working branch | `phase-1-modular-monolith-Milestone7` | Created from `38b747b`. Pushed, with a pull request to the base branch |
| Base branch (milestone pull requests go here) | `phase-1-modular-monolith` | `38b747b`, Milestone 6 |
| Default branch (GitHub HEAD) | `main` | `6194c07`, Phase 0. Receives one pull request when Phase 1 ends (ADR-0019) |

Milestone pull requests are squash-merged. Start each milestone branch from the updated base branch, never
from the previous milestone branch, or the next pull request conflicts.

## Phase 1 milestones

- [x] 1. Solution skeleton and architecture tests (pull request 1)
- [x] 2. Domain.Shared.Layer (pull request 1)
- [x] 3. Domain model with unit tests (pull request 2)
- [x] 4. EntityFrameworkCore: mapping, indexes, audit, soft delete, first migration (pull request 3)
- [x] 5. DbMigrator: apply migrations, seed translations (Arabic and English) (pull request 4)
- [x] 6. Application: services, DTOs, Mapster, validators, paging (pull request 5)
- [x] 7. Identity: Keycloak in Compose, realm file with clients, roles and test users, token validation, policies, the service and the adapter that manage users and roles (ADR-0025)
- [ ] 8. Host and thin controllers (also users and roles, ADR-0025): error handler, CorrelationId, request context, rate limiting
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

- **Identity is Keycloak** (Karam, 2026-12-25, ADR-0025): Authorization Code with PKCE, its database in the existing
  SQL Server, registration on its page, users and roles managed in its console and through an admin endpoint of ours
  (list users, assign and remove roles, disable; no creation). It replaces ASP.NET Identity and `POST /api/auth/login`
  of the plan. The adapter for its Admin API lives in a new project, `Identity.Infrastructure`.
- **Test users per role** (Karam, 2026-12-24): `test-admin`, `test-manager` and `test-customer` in the Keycloak realm
  file, passwords from `.env`. Built in Milestone 7.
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
| Delete the merged branches of Milestones 1, 3, 5 and 6? | Not set |
| How does a production realm leave out the test users? | Phase 5 |
| Does Phase 4 still build our own Identity service, when Keycloak does the work? | Phase 4 |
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
- The admin methods of the services check no role: the policies exist, the controllers that name them come with Milestone 8.
- No service collects or refunds a payment (Milestone 14), uploads a file or sets a product image (Milestone 13),
  or sends a notification.
- The realm file also brings the test users, one of them an Admin, to any environment that imports it (ADR-0025).
- The registration page of Keycloak says when a user name exists. The login page does not.
- No policy covers the file records: the access matrix of the plan
  does not name them. The Translations table is filled, but nothing reads it until Milestone 8.
- The SQL login of the application (`www`) is in `dbcreator`, so it could also drop the Keycloak database.
- The indexes in [indexes.md](indexes.md) are still Proposed, until the real queries exist.

## Last verified

2026-12-25, Milestone 7: Release build with 0 warnings; 575 tests passed, 49 of them for Keycloak and the token checks.
`docker compose up --build` in a separate project, from an empty volume: the migrator exited with 0, Keycloak and the
host were healthy, and the three test users signed in with their roles. The passwords are stored as Argon2 hashes, and
no container log holds a password, a secret or a token. Memory at rest: Keycloak 653 MB of 1 GB, SQL Server 769 MB of
2 GB, host 38 MB. On Karam's local environment, the existing volume (Milestone 5) got two migrations, 32 texts and the
Keycloak database, and the test users signed in; Keycloak used 796 MB there.
Earlier: a second run of the migrator added nothing (Milestone 6). With a wrong connection string the migrator exited
with 1 and the host did not start (Milestone 5).

## Working notes

- `dotnet test` needs Docker running (Testcontainers).
- An existing `.env` needs `DOTNET_RUNTIME_IMAGE`, `MIGRATOR_IMAGE`, `MIGRATOR_MEM_LIMIT` and
  `SQL_DATABASE=OrderFlow` (Milestone 5). Karam's local `.env` has them.
- An existing `.env` also needs the Keycloak block of `.env.example`, with the passwords of the test users, and
  `KEYCLOAK_IMAGE` (Milestone 7). Karam's local `.env` has them since 2026-12-25.
- Run at most two test projects that start a database at the same time. With three, a commit in SQL Server once waited
  longer than its timeout on Karam's machine.
- Keycloak reads the realm file on the first start only. After a change of the file, delete the realm in the console or
  use an empty volume. The first start takes about a minute and a half.
- With a wrong SQL server name or password the migrator fails only after about a minute: EF Core retries.
- On a slow connection the first `docker compose up --build` after a package change takes many minutes: the images
  download the NuGet packages again. "Failed to download package" lines are retried; the build goes on.
- The global `dotnet-ef` is 7.0.2, too old for this project. For a migration, install 10.0.16 in a temporary
  folder with `dotnet tool install dotnet-ef --version 10.0.16 --tool-path <folder>`.
- `gh` is not installed. Pull requests are opened and merged in the built-in browser, where Karam is signed in to
  GitHub, and only when Karam asks. The app cannot follow their CI: read the checks on the page.

## Log

Newest first, one line per event. Keep the last 15; older history is in Git.

- 2026-12-25: Milestone 7 branch pushed, to open its pull request to `phase-1-modular-monolith`.
- 2026-12-25: Karam's local environment runs Milestone 7: Keycloak added to the existing volume.
- 2026-12-25: Milestone 7 part B: test users per role, tests for login, tampered, expired and foreign tokens, hashes and logs, and the commit.
- 2026-12-25: Karam decided that administrators cannot disable themselves or remove their own role Admin (ADR-0025); built.
- 2026-12-25: Milestone 7 part A built on Keycloak: Compose, realm file, token validation, policies, user service, `Identity.Infrastructure`.
- 2026-12-25: Karam decided the order for managing users and roles: service and adapter in Milestone 7, controller in Milestone 8.
- 2026-12-25: Karam decided that the Keycloak adapter lives in its own project, `Identity.Infrastructure` (ADR-0025).
- 2026-12-25: Karam decided that an admin endpoint of our API also manages users and roles: list, roles, disable (ADR-0025).
- 2026-12-25: Karam decided for Keycloak as the identity server from Milestone 7 (ADR-0025, R-021).
- 2026-12-25: branch `phase-1-modular-monolith-Milestone7` created from `38b747b`.
- 2026-12-25: pull request 5 (Milestone 6) merged into `phase-1-modular-monolith`, both CI checks green.
- 2026-12-25: Milestone 6 branch pushed, to open its pull request to `phase-1-modular-monolith`.
- 2026-12-25: Karam decided: no maximum number of items in an order, and one payment per order; the second is built.
- 2026-12-25: Milestone 6 part B: paging, contract, mapping and uniqueness tests, review against the golden rules, and the commit.
- 2026-12-24: Karam decided that the customer sees the date of an order (`PlacedAt`).
