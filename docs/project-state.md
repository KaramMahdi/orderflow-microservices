# Project state

The open book of the project: where the work stands now. It is loaded at the start of every AI session
and updated during the work (rules in [AGENTS.md](../AGENTS.md), "Project state"). It holds the current
state only. Decisions live in [decisions/](decisions/) and risks in [risks.md](risks.md).

Last updated: 2026-12-27

## Now

| | |
|---|---|
| Phase | 1, modular monolith |
| Last finished milestone | 16, the remaining tests (pull request 15, merged) |
| Current milestone | 17, the phase README and the proof from a clean clone. Not started, and it has no branch yet |
| In progress | The fixes of the review of Milestone 16 (V1 to V15, C2, C3) are committed on their own branch. The pull request is next |
| Next step | The pull request of the fixes is merged. Then Karam sends the prompt of Milestone 17 |

## Branches

| Role | Branch | State |
|------|--------|-------|
| Working branch | `phase-1-modular-monolith-review-fixes` | Created from `337f4a1`. One commit, the fixes of the review |
| Base branch (milestone pull requests go here) | `phase-1-modular-monolith` | `337f4a1`, Milestone 16 |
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
- [x] 7. Identity: Keycloak in Compose, realm file with clients, roles and test users, token validation, policies, the service and the adapter that manage users and roles, ADR-0025 (pull request 6)
- [x] 8. Host and thin controllers (also users and roles, ADR-0025): error handler, CorrelationId, request context, rate limiting (pull request 7)
- [x] 9. Swagger with the Authorize button, on Keycloak (pull request 8)
- [x] 10. Logging: Serilog, `[LoggerMessage]`, request logging, Audit category (pull request 9)
- [x] 11. Hangfire: server, internal dashboard, stock expiry job, stale files job (pull request 10)
- [x] 12. Stock reservation: the conditional UPDATE and the last-unit concurrency test (pull request 11)
- [x] 13. Files module: upload, scan, download, ClamAV (pull request 12)
- [x] 14. Payments with a simulated provider, and the job that finishes abandoned payments (pull request 13)
- [x] 15. Docker: Dockerfiles, Compose, `.env.example` (pull request 14)
- [x] 16. Tests: the remaining integration, architecture and one-million-Guid tests (pull request 15)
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
- **Milestone 9** (Karam, 2026-12-25), all built: every XML comment is written and CS1591 is not suppressed (ADR-0015);
  the Authorize button signs in through Keycloak, and the test users stay in the realm file (ADR-0025); enums stay
  numbers in the JSON, and the OpenAPI document has their names (ADR-0021).
- **Milestone 10** (Karam, 2026-12-25), all built: every `ErrorException` below 500 is a Warning, a bare 401 is
  Information and a bare 404 is Debug (ADR-0021); the logins are in the log of Keycloak, and our host writes refused
  tokens and denied permissions to the category `Audit` (ADR-0025); the host keeps 31 log files of at most 100 MB.
  R-022 stays Open for Phase 5.
- **The expiry job skips an order it cannot release** (Karam, 2026-12-26, ADR-0001): it logs an Error and goes on with the
  orders after it. Built in Milestone 12, part A, as proposed to Karam: only an error below 500 is skipped, also one that
  the `IExceptionMapper` makes of a database conflict. When SQL Server is down or the host stops, the run ends and
  Hangfire runs it again.
- **The CHECK constraint on `StockItems` stays** (Karam, 2026-12-26, ADR-0001). The reference PDF still calls it not decided:
  the ADR is right.
- **Milestone 13** (Karam, 2026-12-27), built in part A: only an Admin or a Manager uploads; a download needs no login when
  everyone can see the record, as with a product; an Admin or a Manager reads the file records and sets the image of a
  product (ADR-0011); five uploads per user per minute, and 3 GB of memory for ClamAV (ADR-0012).
- **Milestone 14** (Karam, 2026-12-27), built in part A (ADR-0001): a declined payment keeps the order and its reservation, although
  the prompt said that the movement becomes Failed; without an answer of the provider no attempt is recorded, and the next one
  has the same key; `POST /api/payments` collects at once, and `POST /api/payments/{id}/attempts` tries again; five attempts to pay
  per user per minute, both endpoints together. The prompt of part B said again that a failure makes the movement Failed: the
  decision stands, and only the expiry job does it.
- **A job finishes abandoned payments** (Karam, 2026-12-27): without an answer of the provider, or with a refund that did not get
  through. Built after part B (ADR-0001): every five minutes, for answers that are missing for five minutes. It asks the provider and
  never collects. New column `Payments.ProviderAskedAt`, migration `AddPaymentProviderAskedAt`.
- **Milestone 15**: most of it came with the earlier milestones. New are the limit of the container logs (`json-file`, three
  files of 10 MB, the values of the reference PDF), every port, folder and address of `docker-compose.yml` in `.env`, SQL Server that
  listens on `SQL_PORT` itself, and `DockerFilesTests`. Still written in Compose: the names of the services and of the realm, the
  folders that belong to an image of others, and switches such as "no TLS between the containers".
- **A catch only where something is handled** (golden rule 20): the ten places of the solution are listed, with their reasons, in
  `ExceptionHandlingTests`, which fails for a new one. There is no listener loop yet.
- **The one-million-Guid test runs only on demand** (Karam, 2026-12-27), not with `dotnet test` and not in CI. Its command is in
  [golden-rule-tests.md](golden-rule-tests.md).
- **The violations of the golden rules are fixed before Milestone 17** (Karam, 2026-12-27). Built, with the migration
  `MatchIndexesToTheirQueries` (rows 11 and 15 of [indexes.md](indexes.md)) and the new setting `FileStorage:StaleBatchSize`.
- **Orders and payments** (Karam, 2026-12-25): an order has no maximum number of items, and it has one payment
  (ADR-0001). Built after the Milestone 6 commit.
- **The seed only adds missing texts** and never changes an existing row (Karam, 2026-12-24, ADR-0021).
- **Every new `MessageKey`** needs its text in `src/OrderFlow.DbMigrator/Translations/` in both languages, or
  `TranslationSeedFileTests` fails.

## Waiting for Karam

| Question | Needed by |
|----------|-----------|
| No container has a restart policy, so after a restart of the machine or of Docker everything stays stopped. The plan says nothing about it. Add `unless-stopped` to the four that keep running? | Not set |
| `private static readonly` fields are in PascalCase everywhere, but the convention says `_camelCase` for private fields (C1 in [golden-rule-tests.md](golden-rule-tests.md)). New names, or an exception in AGENTS.md and `.editorconfig`? | Milestone 17 |
| One million rows: the key of version 7 is as fragmented as a random one (both 99.3 %), see [golden-rule-tests.md](golden-rule-tests.md). Is that acceptable, or is ADR-0010 opened again (its options B and D)? | Not set |
| Categories and stock have no controller in the plan. They are actions of `ProductsController` for now. Keep them there? | Not set |
| An endpoint without `[Authorize]` is public: only the tests notice it. Add a fallback policy that asks for a token everywhere else? | Not set |
| 405 and 415 have no `ErrorCode`, so their body is empty. Add codes? | Not set |
| A refused order also uses the one permit of the minute. Keep it, or count accepted orders only? | Not set |
| Pin the SDK in `global.json`? The machine has SDK 11, CI uses 10.0.x | Not set |
| CI runs twice for a push with an open pull request (`phase-*` also matches milestone branches). Change it? | Not set |
| Make "Build and test" a required status check on GitHub? | Not set |
| Delete the merged branches of Milestones 1, 3, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 and 16? | Not set |
| How does a production realm leave out the test users? | Phase 5 |
| Does Phase 4 still build our own Identity service, when Keycloak does the work? | Phase 4 |
| Record the "minimal CI before Phase 5" exception in the phase README? | Milestone 17 |

## Known gaps in the code

- `AdjustOnHandAsync` still reads the stock and then writes `OnHand`. A reservation at the same moment is caught only by the
  CHECK constraint, and a payment that completes at the same moment loses its change of `OnHand`.
- The job of the abandoned payments sends a refund that the provider refuses again and again, with an Error in the log each time.
  Nobody is told, and there is no limit.
- The simulated provider remembers nothing: asked about an attempt it answers with its setting, never that it does not know it.
- The simulated provider also runs in every other environment: there is no other one. It says yes to everybody.
- Golden rule 18 has no test, and rules 2, 4, 8, 9, 10 and 15 are only partly covered: [golden-rule-tests.md](golden-rule-tests.md) says
  what no test sees.
- A deadlock (SQL Server error 1205) is not a known error: it answers 500, and it ends a run of the expiry job. The one
  known cause is fixed (ADR-0001).
- When a payment wins against the expiry job in the same moment, the job logs the skipped order as an Error, although
  nothing is wrong.
- A database that was seeded before Milestone 12 keeps the unused text `Catalog.InsufficientStock`: the key is now
  `OutOfStock`, and the seed only adds.
- An upload above about 28.6 MB is stopped by Kestrel: it answers 400 with the general message, not 422 with the limit.
- A large upload is kept in a temporary file of the container until the request ends: ASP.NET Core does it for every form.
- An upload while ClamAV is down leaves a Pending record and its file. The job marks the record as Failed, and the file stays.
- `RandomAccess.FlushToDisk` holds a thread until the disk has written the file: .NET has no asynchronous form. It runs once for
  each upload.
- Rejected and Failed files stay on the volume for ever (ADR-0005), infected ones included. An antivirus on the server that
  reads the volume can remove or lock them, and nothing measures how full the volume is (R-044).
- The memory of ClamAV while it loads new signatures was not measured, only after the start (962 MB).
- The image of a product can be replaced, not removed: nobody decided a way to remove it.
- Only PNG, JPEG and PDF have a signature in the code. Another type needs a line in `FileType`, not only a setting.
- A skipped run appears under "Deleted" in the Hangfire dashboard, because Hangfire has no other state for it (ADR-0008).
- The dashboard is not read-only: who can open it can delete, trigger and queue jobs. The other containers of the Compose
  network can open it too (ADR-0009).
- The keys of the dashboard forms are kept inside the container (a warning at the start). After the container is created
  again, an open dashboard page must be reloaded before its buttons work.
- A job that used all its attempts stays under "Failed" for ever, and nobody is told (Phase 5).
- If a host stands still for longer than `SlidingInvisibilityTimeout` (5 minutes) in the middle of a job, Hangfire gives the
  same job to another worker. If the lock is still held, that run is skipped, and Hangfire then marks the job, which has
  one id, as Deleted and cancels the first run. The next run of the schedule does the work.
- `OrderNumberGenerator` locks the counter row of the year until the transaction ends. Today the statement runs
  alone, before the transaction of the order. Inside it, every new order would wait for the others.
- The lists of files and of payments sort by `CreationTime`, which their index does not hold. Only the few rows of
  one record are sorted.
- `KeysetBatchReader` is tested, but no export uses it yet.
- Domain events are not dispatched. The stock items of a reservation are not tracked, so a dispatcher that reads the change
  tracker would not see their events.
- The OpenAPI document lists the seven errors of the Milestone 9 prompt for every action, public ones too. It does not
  list 409 and 503, which some actions also answer, or the headers `X-Correlation-ID` and `Accept-Language`.
- Keycloak 26.8 warns that the switch "Full scope allowed" of a client is deprecated. The clients of the realm file use it.
- `/health` is not in the OpenAPI document: it is no controller action.
- The admin methods of the services check no role themselves: only the policies of the controllers do.
- An endpoint without an attribute is public, because there is no fallback policy. `ControllerTests` and
  `AuthorizationMatrixTests` fail for it.
- Every user has the role Customer (default role of the realm), so a real administrator passes the Customer policies too:
  `GET /api/orders/mine` answers 404 (not registered as a customer), not 403.
- The migrator logs with the default console logger, not with Serilog: the prompt of Milestone 10 speaks of the host.
- Docker keeps 30 MB of the output of each container, then it deletes the oldest file: also the logins, which are only in the log of
  Keycloak.
- A line that ASP.NET Core or EF Core writes before the first middleware or after the last one has no correlation id
  ("Request starting", "Request finished", the end of a connection at Debug). The levels of the host leave them out.
- At the level Information, the category `Microsoft.AspNetCore.Hosting` logs the query string, which can hold what a user
  typed. Keep it at Warning.
- The logins are only in the log of the Keycloak container, with user name and IP address. They are not in our log file.
- Notifications have a service but no controller: the plan gives them one in Phase 3.
- Anyone can read an inactive product by its id: `IProductAppService.GetAsync` returns it on purpose.
- A duplicate value is no longer logged. Another database error is logged as a 500 with its exception, whose text can
  hold a value (R-023).
- No service sends a notification.
- The realm file also brings the test users, one of them an Admin, to any environment that imports it (ADR-0025).
- The registration page of Keycloak says when a user name exists. The login page does not.
- The SQL login of the application (`www`) is in `dbcreator`, so it could also drop the Keycloak database.
- The indexes in [indexes.md](indexes.md) are still Proposed, until the real queries exist.

## Last verified

2026-12-27, the fixes of the review: Release build with 0 warnings; 1273 tests passed and 1 was skipped, the Guid test (host 395, Application
147, EF Core 116, Identity 49, shared infrastructure 25, payments infrastructure 12, domain 336, architecture 193). No model
change is pending. With the two indexes as they were before, both tests of `IndexPlanTests` failed: the sort and the lookup were real, on an
empty database and with an index hint. `docker compose up --build` in a separate project, from empty volumes, ended with 0 after 487 seconds:
the migration ran, the two indexes have their new columns, the host logged its three schedules, and no password was in the logs of the
host and the migrator. Not checked: the migration on the existing volume of Karam.
2026-12-27, Milestone 16 part B: the whole suite three times in a row, each time in a new folder with only the files that Git would
have, restored and built from nothing (Release, 0 warnings): 1263 passed, 0 failed and 1 skipped (the Guid test) in every run, in
7m 48s, 6m 38s and 7m 04s, with all eight test projects at the same time. No flaky test. The packages came from the NuGet cache of
the machine, and the images of the containers were there already. The Guid test ran alone and passed: version 7 60.0 s and 99.29 %,
random 56.4 s and 99.33 %. The code was read against the 20 rules; nothing in `src` changed. Docker Compose was not run.
2026-12-27, Milestone 16 part A: Release build with 0 warnings; 1263 tests passed and 1 was skipped, the one-million-Guid test that runs
on demand (host 394, Application 144, EF Core 114, Identity 49, shared infrastructure 25, payments infrastructure 12, domain 335,
architecture 190). `dotnet ef migrations has-pending-model-changes` (tool 10.0.16) found no change. The Guid test ran on its own
and passed. Faults put into a copy of the code on purpose were caught by every new kind of check: references, packages, versions,
raw SQL, a query without the executer, DTOs, Mapster, literals, blocking calls, risks, ids, index names, an open controller. The
authorization matrix was only run on the real code, not against a fault. Docker Compose was not run: nothing in `src` changed.
2026-12-27, Milestone 15 part B, on a clean clone in its own folder, with the uncommitted changes of the commit, `.env` copied from the
example and filled in, and other names for the two images: `docker compose up --build` ended with 0 after 561 seconds (every NuGet
package was downloaded: the files of a clone on Windows have CRLF, so the build cache did not match). A job of 18 seconds finished
before `docker stop` returned (exit code 0). With `StopTimeout` 5 seconds, for this check only, a job was interrupted, was queued
again under the same id, ran after the start and succeeded once. While a new ClamAV container loaded its signatures, uploads
answered 503 in Arabic, and 201 after about half a minute. The commands of the README draft were run as they are written.
2026-12-27, Milestone 15 part A: Release build with 0 warnings; 1169 tests passed (architecture 98, the others as below). Six
faults put into the Docker files on purpose (project not copied, root user, no memory limit, variable missing in the example, a real
value for a password, `.env` in the build context) were each caught. `docker compose up --build` in a separate project, from
empty volumes, twice: with the values of the example, and with another value for every port and folder. Six containers: four
healthy, two ended with 0. Order, payment, rate limit, Arabic errors and an upload through ClamAV worked. After `down` and `up` the
file was still there. Every image has tzdata, and every container its memory limit, its log limit and the same time. Only the API
is published on every address; Keycloak and the dashboard only on 127.0.0.1. No password in the layers of our two images or in the
log of the host. Memory: host 131 MB of 512 MB, Keycloak 770 MB of 1 GB, SQL Server 1.2 GB of 2 GB, ClamAV 954 MB of 3 GB. Not
checked: a start with the `.env` and the volumes of Karam.
2026-12-27, the job of the abandoned payments: Release build with 0 warnings; 1148 tests passed (host 393, Application 143, EF Core
114, Identity 49, shared infrastructure 25, payments infrastructure 12, domain 335, architecture 77). Five faults put into the
code on purpose (failed change kept, job that collects, order asked as a customer, time saved after the call, provider error that
ends the run) were each caught.
Compose in a separate project, from empty volumes, with images built by their own Dockerfiles, the job every minute and a wait of
two minutes (for this check only): while the provider was down the job logged an Error and the payment kept waiting; a decline was
recorded and the order stayed Confirmed; collected money paid the order that still waited, and went back for the order that had
expired. One more run changed nothing. No password, secret or token in the log of the host. Memory: host 123 MB of 512 MB.
2026-12-27, Milestone 14 part B: Release build with 0 warnings; 1128 tests passed (host 393, Application 129, EF Core 112,
Identity 49, shared infrastructure 25, payments infrastructure 10, domain 333, architecture 77). In the first full run disk C was
full and Docker Desktop stopped: the host and the EF Core tests failed, and passed when they ran again. Eight faults put into
copies of the code on purpose (stock not completed, order not marked as paid, late payment not refunded, closed payment that
accepts attempts, retry that ignores the order, lost inner exception, timeout not translated, one more catch) were each caught.
Compose in a separate project, from empty volumes, with images built by their own Dockerfiles: a payment completed the movement
and paid the order, and a second one got 409; without an answer 503 in Arabic, with the original exception in the log; five
declined attempts kept the order waiting, the sixth got 429, and after the reservation expired (one minute, for this check only)
the movement was Failed and the order Cancelled. No password, secret or token in the log of the host.
2026-12-27, Milestone 13 part B: Release build with 0 warnings; 1093 tests passed (host 383, Application 118, EF Core 112,
Identity 49, shared infrastructure 25, domain 331, architecture 75), the last run after the change for Rejected files. 18 new tests go from the request to the disk and back with a
real SQL Server and a real ClamAV. Faults put into two copies of the code on purpose (a hash of the first block only, a Rejected
file that is served, an owner without an answer that means yes, a job that is too early, no scan result, no signature check, the
extension of the user, a higher size limit, an order for every customer, a byte[] in the record) were each caught by a test.
Compose in a separate project, from empty volumes, with images built by their own Dockerfiles: upload, anonymous download with the
same bytes, an Arabic name and a name with `../`, EICAR and EICAR in a PDF 422, too large 422, the sixth upload of a minute 429,
a customer 403, no token 401, the list of the records, and the product image. The host was killed while a file was
being scanned: the record stayed Pending, the job marked it as Failed, and the file stayed (a timeout of one minute and a job
every minute, set for this check only). No log line had a file name or a token. Memory: ClamAV 954 MB of 3 GB, host 110 MB
of 512 MB. Part A also showed 503 while ClamAV is stopped, and a file that survives a new host container. Karam's own containers
were not changed.
2026-12-27, Milestone 12 part B: Release build with 0 warnings; 979 tests passed (host 331, Application 95, EF Core 111,
Identity 49, domain 319, architecture 74), in several runs. Four concurrency tests ran 20 times each in a copy of the code:
the last unit, products in both directions, the mix of operations, payments against the job. The first repetition found a
deadlock between orders and payments of the same two products, now fixed and covered by two tests; the 80 rounds after the
fix passed. Seven faults put into the copy on purpose (no stock condition, no status condition, a counter that is not
lowered, no user, no time, no rollback, a job that takes recent reservations) were each caught. Docker Compose was not run.
2026-12-26, Milestone 11: Release build with 0 warnings; 954 tests passed (host 331, Application 82, EF Core 103, Identity 49,
domain 316, architecture 73). Faults put into a copy of the code on purpose (the dashboard on every port, a lock key per run,
a lost renewal of the fetch, a retry of every error, one attempt too many, no correlation id, no time to finish) were each
caught by a test. Compose in a separate project, from an empty volume, with images built by their own Dockerfiles: the
dashboard answered only on its own port, and the published port was closed on the address of the network card. The host was
stopped during a job three times: the job finished first (exit code 0), it was interrupted and ran again after the start, and
the host was killed (exit code 137) and the job ran again after the invisibility timeout (`StopTimeout` 5 seconds and
`SlidingInvisibilityTimeout` 30 seconds, set for the last two only). With a lifetime of one minute, set
for this check only, the job cancelled an unpaid order and gave its stock back. No container log held a password, a secret, a
token, an email, a street or a search text. Memory: host 144 MB of 512 MB. Karam's own containers and images were not changed.
Earlier: a stack trace, a wrong level, a token in the log and a missing correlation id were each caught by a test, and the
log file survived a new container (Milestone 10). Not proven there: the new log file at midnight or at 100 MB, and the
deletion after 31 files.
Earlier: in a real browser, Swagger signed in through Keycloak (Milestone 9).
A customer ordered and paid in Compose, and a second order got 429 (Milestone 8). A second run of the migrator
added nothing (Milestone 6). With a wrong connection string the migrator exited with 1 and the host did not start
(Milestone 5).

## Working notes

- An existing `.env` needs eight new lines (Milestone 15), or Compose stops with a message: `CONTAINER_LOG_MAX_SIZE`,
  `CONTAINER_LOG_MAX_FILE`, `KEYCLOAK_PUBLIC_URL`, `KEYCLOAK_CONTAINER_PORT`, `KEYCLOAK_MANAGEMENT_PORT`, `CLAMAV_PORT`,
  `FILES_ROOT_PATH` and `HOST_LOG_PATH`, with the values of `.env.example`. Karam's local `.env` does not have them yet.
- Disk C of Karam's machine was full on 2026-12-27. The build cache of Docker (24 GB) was deleted and its data file compacted, both with
  his approval: 24 GB are free now. The next `docker compose up --build` downloads the packages again. When the disk is full, Docker
  Desktop stops and the tests fail with a timeout. The data file does not shrink by itself: run `fstrim` in the Docker machine,
  stop Docker and WSL, then `compact vdisk` in `diskpart` as administrator.
- An existing `.env` needs `CLAMAV_IMAGE=clamav/clamav:1.5` and `CLAMAV_MEM_LIMIT=3g` (Milestone 13), or Compose stops with a
  message. Karam's local `.env` has them since 2026-12-27. The image is about 400 MB.
- The answer of the payment provider is the setting `Payments:SimulatedProvider:Outcome`: `Success`, `Failure` or `Timeout`. Compose does
  not set it, so its host has `Success`. A new start of the host is needed after a change.
- `dotnet run` of the host keeps the files in `src/OrderFlow.HttpApi.Host/data/files` and looks for ClamAV on
  `localhost:3310`. Compose does not publish that port, so an upload then answers 503.
- The EICAR test virus exists only in memory in the tests, in two parts in the source: Windows Defender removes a file with it.
- An existing `.env` needs `HANGFIRE_DASHBOARD_PORT=8082` and `STOP_GRACE_PERIOD=60s` (Milestone 11), or Compose stops with
  a message. Karam's local `.env` has them since 2026-12-27.
- `dotnet run` of the host listens on 5074 and on 8082 (dashboard). Port 8082 is taken while the Compose host runs.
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
  download the NuGet packages again. "Failed to download package" lines are retried. In Milestones 8 and 9
  the restore hung anyway: stop it and start again.
- The global `dotnet-ef` is 7.0.2, too old for this project. For a migration, install 10.0.16 in a temporary
  folder with `dotnet tool install dotnet-ef --version 10.0.16 --tool-path <folder>`.
- The login of Swagger opens a second window, which the browser pane of the Claude app does not do. Use a real browser.
- `gh` is not installed. Pull requests are opened and merged in the built-in browser, where Karam is signed in to
  GitHub, and only when Karam asks. The app cannot follow their CI: read the checks on the page.

## Log

Newest first, one line per event. Keep the last 15; older history is in Git.

- 2026-12-27: V1 to V15, C2 and C3 of the review fixed, with a migration and new tests, on the branch `phase-1-modular-monolith-review-fixes`.
- 2026-12-27: Karam decided that the violations of the review are fixed before Milestone 17.
- 2026-12-27: pull request 15 (Milestone 16) merged into `phase-1-modular-monolith`, both CI checks green.
- 2026-12-27: Milestone 16 branch pushed and pull request 15 opened to `phase-1-modular-monolith`.
- 2026-12-27: Milestone 16 part B: the suite green three times in a row, the review against the golden rules, and the commit.
- 2026-12-27: Milestone 16 part A built: table of the golden rules and their tests, the missing tests, the Guid measurement. Not committed.
- 2026-12-27: branch `phase-1-modular-monolith-Milestone16` created from `b9fb96a`.
- 2026-12-27: pull request 14 (Milestone 15) merged into `phase-1-modular-monolith`, both CI checks green.
- 2026-12-27: Milestone 15 branch pushed and pull request 14 opened to `phase-1-modular-monolith`.
- 2026-12-27: Milestone 15 part B: proof on a clean clone, the commands in the README draft, and the commit.
- 2026-12-27: Milestone 15 part A built: limit of the container logs, no fixed port or folder in Compose, tests of the Docker files.
- 2026-12-27: branch `phase-1-modular-monolith-Milestone15` created from `1fc655c`.
- 2026-12-27: pull request 13 (Milestone 14) merged into `phase-1-modular-monolith`, both CI checks green.
- 2026-12-27: Milestone 14 branch pushed and pull request 13 opened to `phase-1-modular-monolith`.
- 2026-12-27: the job checked on Docker Compose, after disk C got its space back, and committed.
